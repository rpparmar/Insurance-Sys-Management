namespace Insurancesys.web.CustomerImport;

/// <summary>Active master rows used to fill the import template dropdowns.</summary>
internal sealed class CustomerImportLookups
{
    public required IReadOnlyList<string> CompanyNames { get; init; }

    public required IReadOnlyList<CustomerImportCountryOption> Countries { get; init; }

    public required IReadOnlyList<CustomerImportStateOption> States { get; init; }
}

/// <summary>One active country shown in the template.</summary>
internal sealed class CustomerImportCountryOption
{
    public required int CountryId { get; init; }

    public required string Code { get; init; }

    public required string Name { get; init; }
}

/// <summary>One active state shown in the template.</summary>
internal sealed class CustomerImportStateOption
{
    public required int CountryId { get; init; }

    public required string Code { get; init; }

    public required string Name { get; init; }
}
