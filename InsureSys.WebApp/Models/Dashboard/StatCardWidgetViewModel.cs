namespace Insurancesys.web.Models.Dashboard;

/// <summary>
/// One reusable executive-dashboard stat tile.
/// </summary>
public sealed class StatCardWidgetViewModel
{
    /// <summary>
    /// Metric label shown under the value.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Preformatted display value, for example "1,248".
    /// </summary>
    public required string Value { get; init; }

    /// <summary>
    /// Supporting line such as a percentage change or a short status note.
    /// </summary>
    public string Subtext { get; init; } = string.Empty;

    /// <summary>
    /// Color accent applied to the card, icon, and subtext.
    /// </summary>
    public StatCardTheme Theme { get; init; }

    /// <summary>
    /// Icon selected by the stat card partial.
    /// </summary>
    public StatCardIcon Icon { get; init; }

    /// <summary>
    /// Metronic color token used to build bg-light-*, svg-icon-*, and text-* classes.
    /// </summary>
    public string ThemeToken => Theme switch
    {
        StatCardTheme.Primary => "primary",
        StatCardTheme.Success => "success",
        StatCardTheme.Danger => "danger",
        StatCardTheme.Warning => "warning",
        _ => "primary"
    };
}
