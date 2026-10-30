namespace InsuranceSys.Domain.Entities
{
    /// <summary>
    /// Represents a Serilog log entry stored in the AppLogs table.
    /// This entity mirrors the default column schema produced by Serilog.Sinks.MSSqlServer
    /// so that both the master sink and the tenant-aware sink write identical row shapes.
    /// </summary>
    public class AppLogEntity
    {
        public long Id { get; set; }
        public string? Message { get; set; }
        public string? MessageTemplate { get; set; }
        public string? Level { get; set; }
        public DateTime TimeStamp { get; set; }
        public string? Exception { get; set; }
        public string? Properties { get; set; }
    }
}
