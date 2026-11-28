using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Insurancesys.web.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Insurancesys.web.Helper
{
    /// <summary>
    /// Select lists for Fire and Burglary coded fields. Stored values are the enum names.
    /// </summary>
    public static class FireBurglaryPolicyDropdowns
    {
        /// <summary>Occupancy options, with the posted code selected.</summary>
        public static List<SelectListItem> GetOccupancyTypeSelectList(string? selected)
            => ToSelectListFromEnum<FireBurglaryOccupancyTypeCode>(selected);

        /// <summary>Construction-class options, with the posted code selected.</summary>
        public static List<SelectListItem> GetConstructionClassSelectList(string? selected)
            => ToSelectListFromEnum<FireBurglaryConstructionClassCode>(selected);

        /// <summary>Fire valuation options, with the posted code selected.</summary>
        public static List<SelectListItem> GetBasisOfValuationSelectList(string? selected)
            => ToSelectListFromEnum<FireBasisOfValuationCode>(selected);

        /// <summary>Burglary coverage options, with the posted code selected.</summary>
        public static List<SelectListItem> GetCoverageBasisSelectList(string? selected)
            => ToSelectListFromEnum<BurglaryCoverageBasisCode>(selected);

        /// <summary>True when the value is empty or a known occupancy code.</summary>
        public static bool IsValidOccupancyTypeCode(string? value)
            => IsValidEnumCode<FireBurglaryOccupancyTypeCode>(value);

        /// <summary>True when the value is empty or a known construction-class code.</summary>
        public static bool IsValidConstructionClassCode(string? value)
            => IsValidEnumCode<FireBurglaryConstructionClassCode>(value);

        /// <summary>True when the value is empty or a known valuation code.</summary>
        public static bool IsValidBasisOfValuationCode(string? value)
            => IsValidEnumCode<FireBasisOfValuationCode>(value);

        /// <summary>True when the value is empty or a known coverage code.</summary>
        public static bool IsValidCoverageBasisCode(string? value)
            => IsValidEnumCode<BurglaryCoverageBasisCode>(value);

        private static bool IsValidEnumCode<TEnum>(string? value) where TEnum : struct, Enum
        {
            if (string.IsNullOrEmpty(value))
                return true;
            return Enum.TryParse(value, ignoreCase: true, out TEnum _);
        }

        private static List<SelectListItem> ToSelectListFromEnum<TEnum>(string? selected) where TEnum : struct, Enum
        {
            var selectedNorm = selected?.Trim();
            return Enum.GetValues<TEnum>()
                .Select(e =>
                {
                    var name = e.ToString();
                    return new SelectListItem
                    {
                        Value = name,
                        Text = GetDisplayName(e) ?? name,
                        Selected = !string.IsNullOrEmpty(selectedNorm) &&
                                   string.Equals(name, selectedNorm, StringComparison.OrdinalIgnoreCase)
                    };
                })
                .ToList();
        }

        private static string? GetDisplayName(Enum value)
        {
            var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
            return member?.GetCustomAttribute<DisplayAttribute>()?.Name;
        }
    }
}
