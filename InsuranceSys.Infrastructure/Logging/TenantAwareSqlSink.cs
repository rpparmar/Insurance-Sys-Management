using InsuranceSys.Application.Interface;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;
using Serilog.Events;

namespace InsuranceSys.Infrastructure.Logging
{
    /// <summary>
    /// Custom Serilog <see cref="ILogEventSink"/> that routes log entries to the
    /// active tenant's database when an <c>AgencyId</c> claim is present on the
    /// current HTTP request, and falls back to the master database otherwise.
    ///
    /// The sink resolves the connection string lazily at write-time via DI so that
    /// the Serilog pipeline (bootstrapped before DI) can still reach per-request
    /// tenant context at runtime.
    ///
    /// All writes are fire-and-forget (<see cref="Task.Run"/>) so logging never
    /// blocks or throws into the HTTP pipeline.
    /// </summary>
    public sealed class TenantAwareSqlSink : ILogEventSink, IDisposable
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly string _masterConnectionString;        

        /// <summary>
        /// Initializes a new instance of <see cref="TenantAwareSqlSink"/>.
        /// </summary>
        /// <param name="scopeFactory">
        ///     The DI scope factory — used to create a short-lived scope per write
        ///     so that scoped services (IHttpContextAccessor, ITenantConnectionResolver)
        ///     can be resolved safely from this singleton.
        /// </param>
        /// <param name="masterConnectionString">
        ///     Fall-back connection string used when no tenant context is present
        ///     (master-level operations, unauthenticated requests).
        /// </param>
        public TenantAwareSqlSink(IServiceScopeFactory scopeFactory, string masterConnectionString)
        {
            _scopeFactory = scopeFactory;
            _masterConnectionString = masterConnectionString;
        }

        /// <inheritdoc />
        /// <remarks>
        /// Serilog calls Emit synchronously. We offload the async SQL write to a
        /// background task so the call returns immediately and the request pipeline
        /// is never blocked by log I/O.
        /// </remarks>
        public void Emit(LogEvent logEvent)
        {
            // Capture structured data synchronously before the log event is recycled.
            var message         = logEvent.RenderMessage();
            var messageTemplate = logEvent.MessageTemplate.Text;
            var level           = logEvent.Level.ToString();
            var timestamp       = logEvent.Timestamp.UtcDateTime;
            var exception       = logEvent.Exception?.ToString();
            var properties      = FormatProperties(logEvent);

            _ = Task.Run(async () =>
            {
                try
                {
                    var connectionString = await ResolveConnectionStringAsync();
                    await WriteAsync(connectionString, message, messageTemplate, level, timestamp, exception, properties);
                }
                catch
                {
                    // Intentionally swallowed — logging must never crash the application.
                }
            });
        }

        /// <summary>
        /// Resolves the target connection string for this log event.
        /// Returns the tenant connection string when an AgencyId claim is found on the
        /// current HTTP request; otherwise returns the master connection string.
        /// </summary>
        private async Task<string> ResolveConnectionStringAsync()
        {
            using var scope = _scopeFactory.CreateScope();

            var httpContextAccessor = scope.ServiceProvider
                .GetRequiredService<IHttpContextAccessor>();

            var tenantIdClaim = httpContextAccessor.HttpContext?.User
                ?.FindFirst("AgencyId")?.Value;

            if (!string.IsNullOrEmpty(tenantIdClaim) &&
                int.TryParse(tenantIdClaim, out var tenantId))
            {
                var resolver = scope.ServiceProvider
                    .GetRequiredService<ITenantConnectionResolver>();
                try
                {
                    return await resolver.GetConnectionStringAsync(tenantId);
                }
                catch
                {
                    // Tenant lookup failed (e.g. agency deactivated mid-request).
                    // Fall through to master.
                }
            }

            return _masterConnectionString;
        }

        /// <summary>
        /// Writes a single log row to the <c>AppLogs</c> table in the given database.
        /// Auto-creates the table if it does not yet exist (handles freshly provisioned
        /// tenant databases).
        /// </summary>
        private static async Task WriteAsync(
            string connectionString,
            string? message,
            string? messageTemplate,
            string level,
            DateTime timestamp,
            string? exception,
            string? properties)
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            // Idempotent DDL — runs on every write but is a no-op when table exists.
            // This ensures freshly provisioned tenant DBs get the AppLogs table on
            // the very first log entry without requiring a separate migration step.
            await EnsureTableExistsAsync(connection);

            const string sql = """
                INSERT INTO [AppLogs]
                    ([Message], [MessageTemplate], [Level], [TimeStamp], [Exception], [Properties])
                VALUES
                    (@Message, @MessageTemplate, @Level, @TimeStamp, @Exception, @Properties)
                """;

            await using var cmd = new SqlCommand(sql, connection);
            cmd.Parameters.Add("@Message",         System.Data.SqlDbType.NVarChar, -1).Value
                = (object?)message         ?? DBNull.Value;
            cmd.Parameters.Add("@MessageTemplate", System.Data.SqlDbType.NVarChar, -1).Value
                = (object?)messageTemplate ?? DBNull.Value;
            cmd.Parameters.Add("@Level",           System.Data.SqlDbType.NVarChar, 16).Value
                = level;
            cmd.Parameters.Add("@TimeStamp",       System.Data.SqlDbType.DateTime2).Value
                = timestamp;
            cmd.Parameters.Add("@Exception",       System.Data.SqlDbType.NVarChar, -1).Value
                = (object?)exception       ?? DBNull.Value;
            cmd.Parameters.Add("@Properties",      System.Data.SqlDbType.NVarChar, -1).Value
                = (object?)properties      ?? DBNull.Value;

            await cmd.ExecuteNonQueryAsync();
        }

        /// <summary>
        /// Idempotently creates the <c>AppLogs</c> table if it does not exist.
        /// Column definitions mirror those produced by Serilog.Sinks.MSSqlServer
        /// AutoCreateSqlTable so both sinks produce identical schemas.
        /// </summary>
        private static async Task EnsureTableExistsAsync(SqlConnection connection)
        {
            const string ddl = """
                IF NOT EXISTS (
                    SELECT 1 FROM sys.tables
                    WHERE name = 'AppLogs' AND type = 'U')
                CREATE TABLE [AppLogs] (
                    [Id]              BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AppLogs PRIMARY KEY,
                    [Message]         NVARCHAR(MAX)        NULL,
                    [MessageTemplate] NVARCHAR(MAX)        NULL,
                    [Level]           NVARCHAR(16)         NULL,
                    [TimeStamp]       DATETIME2            NOT NULL CONSTRAINT DF_AppLogs_TimeStamp DEFAULT SYSUTCDATETIME(),
                    [Exception]       NVARCHAR(MAX)        NULL,
                    [Properties]      NVARCHAR(MAX)        NULL
                );
                """;

            await using var cmd = new SqlCommand(ddl, connection);
            await cmd.ExecuteNonQueryAsync();
        }

        /// <summary>
        /// Renders log event properties as a flat key=value string.
        /// </summary>
        private static string? FormatProperties(LogEvent logEvent)
        {
            if (logEvent.Properties.Count == 0)
                return null;

            using var sw = new StringWriter();
            foreach (var kv in logEvent.Properties)
                sw.Write($"{kv.Key}={kv.Value} ");

            return sw.ToString().TrimEnd();
        }

        /// <inheritdoc />
        public void Dispose() { }
    }
}
