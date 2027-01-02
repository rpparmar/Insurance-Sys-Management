namespace InsuranceSys.Application.DTO;

/// <summary>Outcome of the tenant conversion transaction.</summary>
public enum LeadConversionOutcome
{
    LeadNotFound,
    AlreadyConverted,
    Converted
}

/// <summary>Returns an optional customer reference only for an authorized destination.</summary>
public sealed record LeadConversionResult(LeadConversionOutcome Outcome, string? CustomerToken = null);
