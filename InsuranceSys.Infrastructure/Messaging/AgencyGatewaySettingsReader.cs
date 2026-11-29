using InsuranceSys.Infrastructure.Database;
using InsuranceSys.Infrastructure.Database.Interface;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace InsuranceSys.Infrastructure.Messaging;

/// <summary>
/// Reads the agency communication settings row. Ciphertext stays encrypted until a sender uses it.
/// Column names match the tenant settings store: SmtpHost, SmtpPort, UserName, SmtpPassword,
/// ConnectionTimeoutSeconds, Domain, UseSsl, SendAsAddress, SmsEnabled, SmsGatewayUrl, SmsSenderId, SmsApiKeyProtected.
/// </summary>
internal sealed class AgencyGatewaySettingsReader
{
    private const string Sql = """
        SELECT TOP (1)
            SmtpHost,
            SmtpPort,
            UserName,
            SmtpPassword,
            ConnectionTimeoutSeconds,
            Domain,
            UseSsl,
            SendAsAddress,
            SmsEnabled,
            SmsGatewayUrl,
            SmsSenderId,
            SmsApiKeyProtected
        FROM dbo.AgencyCommunicationSettings
        """;

    private readonly IEFdbContextProvider _contextProvider;

    /// <summary>Creates a reader that uses the signed-in agency connection.</summary>
    public AgencyGatewaySettingsReader(IEFdbContextProvider contextProvider)
    {
        _contextProvider = contextProvider;
    }

    /// <summary>Returns the settings row, or null when the table or columns are not available.</summary>
    public async Task<AgencyGatewaySnapshot?> ReadAsync(CancellationToken cancellationToken)
    {
        var context = await _contextProvider.GetContextAsync();
        await context.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await using var command = context.Database.GetDbConnection().CreateCommand();
            command.CommandText = Sql;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
                return null;

            return new AgencyGatewaySnapshot(
                Text(reader, 0),
                Integer(reader, 1),
                Text(reader, 2),
                Text(reader, 3),
                Integer(reader, 4),
                Text(reader, 5),
                reader.IsDBNull(6) ? false : reader.GetBoolean(6),
                Text(reader, 7),
                !reader.IsDBNull(8) && reader.GetBoolean(8),
                Text(reader, 9),
                Text(reader, 10),
                Text(reader, 11));
        }
        catch (SqlException ex) when (ex.Number is 207 or 208)
        {
            return null;
        }
        finally
        {
            await context.Database.CloseConnectionAsync();
        }
    }

    private static string? Text(System.Data.Common.DbDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    private static int? Integer(System.Data.Common.DbDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? null : reader.GetInt32(ordinal);
}

/// <summary>Ciphertext and gateway fields for one agency. Callers must not log this value.</summary>
internal sealed record AgencyGatewaySnapshot(
    string? SmtpHost,
    int? SmtpPort,
    string? UserName,
    string? SmtpPassword,
    int? ConnectionTimeoutSeconds,
    string? Domain,
    bool UseSsl,
    string? SendAsAddress,
    bool SmsEnabled,
    string? SmsGatewayUrl,
    string? SmsSenderId,
    string? SmsApiKeyProtected);
