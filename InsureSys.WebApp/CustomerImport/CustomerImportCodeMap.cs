using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Insurancesys.web.Models.Enums;

using static InsuranceSys.Domain.Constants.CustomerImport;

namespace Insurancesys.web.CustomerImport;

/// <summary>
/// Maps a sheet label or a stored enum name onto the code the policy screens already save.
/// </summary>
internal static class CustomerImportCodeMap
{
    /// <summary>Resolves fuel. Electric and Hybrid are kept as typed because the vehicle list has no code for them.</summary>
    public static bool TryMapFuel(string raw, out string stored)
    {
        if (string.Equals(raw.Trim(), FuelCngAlias, StringComparison.OrdinalIgnoreCase))
        {
            stored = nameof(PolicyVehicleFuelCode.PT_CNG);
            return true;
        }

        if (IsPassThroughFuel(raw))
        {
            stored = raw.Trim();
            return true;
        }

        return TryMap<PolicyVehicleFuelCode>(raw, out stored);
    }

    /// <summary>Resolves plan type. OD is the sheet label for the stored own-damage code.</summary>
    public static bool TryMapPlanType(string raw, out string stored)
    {
        if (string.Equals(raw.Trim(), PlanOwnDamageAlias, StringComparison.OrdinalIgnoreCase))
        {
            stored = nameof(PolicyVehiclePlanTypeCode.OF);
            return true;
        }

        return TryMap<PolicyVehiclePlanTypeCode>(raw, out stored);
    }

    /// <summary>True when the cell is Electric or Hybrid.</summary>
    public static bool IsPassThroughFuel(string? raw)
    {
        var text = raw?.Trim();
        return string.Equals(text, FuelElectric, StringComparison.OrdinalIgnoreCase)
            || string.Equals(text, FuelHybrid, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Matches the enum name or its display label, ignoring case.</summary>
    public static bool TryMap<TEnum>(string raw, out string stored) where TEnum : struct, Enum
    {
        stored = string.Empty;
        var text = raw.Trim();
        foreach (var value in Enum.GetValues<TEnum>())
        {
            var name = value.ToString();
            if (string.Equals(name, text, StringComparison.OrdinalIgnoreCase))
            {
                stored = name ?? string.Empty;
                return stored.Length > 0;
            }

            var display = typeof(TEnum).GetField(name ?? string.Empty)?.GetCustomAttribute<DisplayAttribute>()?.GetName();
            if (!string.IsNullOrWhiteSpace(display)
                && string.Equals(display, text, StringComparison.OrdinalIgnoreCase))
            {
                stored = name ?? string.Empty;
                return stored.Length > 0;
            }
        }

        return false;
    }
}
