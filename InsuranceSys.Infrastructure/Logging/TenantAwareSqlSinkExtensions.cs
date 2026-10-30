using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Serilog.Configuration;
using Serilog.Events;

namespace InsuranceSys.Infrastructure.Logging
{
    /// <summary>
    /// Fluent extension method for registering <see cref="TenantAwareSqlSink"/>
    /// in a Serilog <see cref="LoggerConfiguration"/>.
    /// </summary>
    public static class TenantAwareSqlSinkExtensions
    {
        /// <summary>
        /// Adds the <see cref="TenantAwareSqlSink"/> to the logger configuration.
        /// The sink writes log events to the active tenant's <c>AppLogs</c> table when
        /// an <c>AgencyId</c> HTTP claim is present, otherwise to the master database.
        /// </summary>
        /// <param name="loggerSinkConfiguration">The sink configuration to extend.</param>
        /// <param name="scopeFactory">
        ///     DI scope factory — available from <c>app.Services</c> after
        ///     <c>builder.Build()</c> is called (Phase 2 setup).
        /// </param>
        /// <param name="masterConnectionString">
        ///     Connection string pointing to the master database, used when no tenant
        ///     context is detected.
        /// </param>
        /// <param name="restrictedToMinimumLevel">
        ///     Minimum log level routed to this sink. Defaults to Information.
        /// </param>
        public static LoggerConfiguration TenantAwareMSSqlServer(
            this LoggerSinkConfiguration loggerSinkConfiguration,
            IServiceScopeFactory scopeFactory,
            string masterConnectionString,
            LogEventLevel restrictedToMinimumLevel = LogEventLevel.Information)
        {
            return loggerSinkConfiguration.Sink(
                new TenantAwareSqlSink(scopeFactory, masterConnectionString),
                restrictedToMinimumLevel);
        }
    }
}
