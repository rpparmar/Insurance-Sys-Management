using System.Globalization;
using InsuranceSys.Application;
using InsuranceSys.Domain.Enums;
using InsuranceSys.Infrastructure.Database;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InsuranceSys.Infrastructure.Messaging;

/// <summary>
/// Sends due reminders once a day when both the host flag and the agency switch are on.
/// </summary>
public sealed class ReminderAutoSendHostedService : BackgroundService
{
    private const string LockResource = "InsureSys.ReminderAutoSend";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<MessagingOptions> _options;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ReminderAutoSendHostedService> _logger;

    /// <summary>Creates the hosted service.</summary>
    public ReminderAutoSendHostedService(
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        IConfiguration configuration,
        ILogger<ReminderAutoSendHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _configuration = configuration;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = DelayUntilNextRun();
            try
            {
                await Task.Delay(delay, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }

            if (!_options.Value.AutoSend.Enabled)
                continue;

            try
            {
                await RunOnceAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Automatic reminder run failed.");
            }
        }
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        if (!IsInsideSendWindow())
            return;

        var masterConnection = _configuration.GetConnectionString("MasterConnection");
        if (string.IsNullOrWhiteSpace(masterConnection))
            return;

        await using var lockConnection = new SqlConnection(masterConnection);
        await lockConnection.OpenAsync(stoppingToken).ConfigureAwait(false);
        if (!await TryAcquireLockAsync(lockConnection, stoppingToken).ConfigureAwait(false))
            return;

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var masterDb = scope.ServiceProvider.GetRequiredService<MasterDbContext>();
            var agencies = await masterDb.AgencyDetails.AsNoTracking()
                .Where(agency => agency.IsActive && !agency.IsDeleted && agency.DatabaseName != "")
                .Select(agency => agency.AgencyId)
                .ToListAsync(stoppingToken)
                .ConfigureAwait(false);

            var parallel = Math.Max(1, _options.Value.AutoSend.MaxParallelAgencies);
            using var gate = new SemaphoreSlim(parallel, parallel);
            var tasks = agencies.Select(agencyId => ProcessAgencyAsync(agencyId, gate, stoppingToken));
            await Task.WhenAll(tasks).ConfigureAwait(false);
        }
        finally
        {
            await ReleaseLockAsync(lockConnection, stoppingToken).ConfigureAwait(false);
        }
    }

    private async Task ProcessAgencyAsync(int agencyId, SemaphoreSlim gate, CancellationToken stoppingToken)
    {
        await gate.WaitAsync(stoppingToken).ConfigureAwait(false);
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var factory = scope.ServiceProvider.GetRequiredService<TenantEfdbContextFactory>();
            var query = scope.ServiceProvider.GetRequiredService<ReminderCandidateQuery>();
            var delivery = scope.ServiceProvider.GetRequiredService<ReminderDeliveryService>();
            var options = scope.ServiceProvider.GetRequiredService<IOptions<MessagingOptions>>().Value;

            await using var context = await factory.CreateAsync(agencyId, stoppingToken).ConfigureAwait(false);
            var settings = await context.EFAgencyCommunicationSettings.AsNoTracking()
                .FirstOrDefaultAsync(stoppingToken)
                .ConfigureAwait(false);
            if (settings == null || !settings.AutoSendEnabled)
                return;
            if (!settings.SmsEnabled && !settings.WhatsAppEnabled)
            {
                var emailConfigured = !string.IsNullOrWhiteSpace(settings.SmtpHost);
                if (!emailConfigured)
                    return;
            }

            var today = KolkataReminderCalendar.Today(DateTime.UtcNow);
            var candidates = await query.LoadAsync(context, today, stoppingToken).ConfigureAwait(false);
            var sent = 0;
            var failed = 0;
            var skipped = 0;
            var processed = 0;

            foreach (var candidate in candidates)
            {
                stoppingToken.ThrowIfCancellationRequested();
                if (!IsInsideSendWindow())
                    break;
                if (processed >= options.AutoSend.MaxMessagesPerAgencyPerRun)
                    break;

                var outcome = await delivery.SendAsync(
                    context,
                    candidate.CustomerId,
                    candidate.Occasion,
                    candidate.PolicyId,
                    today,
                    automaticRetry: true,
                    options.AutoSend.MaxAttempts,
                    stoppingToken).ConfigureAwait(false);

                processed++;
                if (outcome.Success)
                    sent++;
                else if (outcome.AlreadySent)
                    skipped++;
                else
                    failed++;

                if (options.AutoSend.DelayBetweenMessagesMs > 0)
                    await Task.Delay(options.AutoSend.DelayBetweenMessagesMs, stoppingToken).ConfigureAwait(false);
            }

            _logger.LogInformation(
                "Automatic reminders agency {AgencyId}: sent {Sent}, failed {Failed}, skipped {Skipped}.",
                agencyId,
                sent,
                failed,
                skipped);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(
                "Automatic reminders skipped agency {AgencyId}. {ExceptionType}",
                agencyId,
                ex.GetType().Name);
        }
        finally
        {
            gate.Release();
        }
    }

    private TimeSpan DelayUntilNextRun()
    {
        var nowUtc = DateTime.UtcNow;
        var today = KolkataReminderCalendar.Today(nowUtc);
        if (!TimeOnly.TryParseExact(_options.Value.AutoSend.RunAtLocalTime, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var runAt))
            runAt = new TimeOnly(9, 30);

        var localRun = today.ToDateTime(runAt);
        var runUtc = KolkataReminderCalendar.ToUtc(localRun);
        if (runUtc <= nowUtc)
            runUtc = runUtc.AddDays(1);

        var delay = runUtc - nowUtc;
        return delay < TimeSpan.FromSeconds(1) ? TimeSpan.FromSeconds(1) : delay;
    }

    private bool IsInsideSendWindow()
    {
        var local = KolkataReminderCalendar.ToLocal(DateTime.UtcNow);
        var now = TimeOnly.FromDateTime(local);
        if (!TimeOnly.TryParseExact(_options.Value.AutoSend.SendWindowStart, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
            start = new TimeOnly(9, 0);
        if (!TimeOnly.TryParseExact(_options.Value.AutoSend.SendWindowEnd, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var end))
            end = new TimeOnly(20, 0);
        return now >= start && now <= end;
    }

    private static async Task<bool> TryAcquireLockAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "DECLARE @result int; EXEC @result = sp_getapplock @Resource = @resource, @LockMode = 'Exclusive', @LockOwner = 'Session', @LockTimeout = 0; SELECT @result;";
        command.Parameters.Add(new SqlParameter("@resource", LockResource));
        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return result is int code && code >= 0;
    }

    private static async Task ReleaseLockAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "EXEC sp_releaseapplock @Resource = @resource, @LockOwner = 'Session';";
        command.Parameters.Add(new SqlParameter("@resource", LockResource));
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
