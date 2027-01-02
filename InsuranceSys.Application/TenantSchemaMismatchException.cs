namespace InsuranceSys.Application;

/// <summary>
/// Raised when a tenant database stored procedure does not match the parameters required
/// by the application for permission-aware filtering or projection. Callers must fail closed
/// and never fall back to an unrestricted legacy query.
/// </summary>
public sealed class TenantSchemaMismatchException : InvalidOperationException
{
    public string ProcedureName { get; }

    public TenantSchemaMismatchException(string procedureName, Exception innerException)
        : base($"Tenant stored procedure '{procedureName}' is out of date.", innerException)
    {
        ProcedureName = procedureName;
    }
}
