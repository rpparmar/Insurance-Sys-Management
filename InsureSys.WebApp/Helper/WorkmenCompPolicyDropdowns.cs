using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Insurancesys.web.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Insurancesys.web.Helper
{
    /// <summary>
    /// Select lists for Workmen's Compensation coded fields. Stored values are the enum names.
    /// </summary>
    public static class WorkmenCompPolicyDropdowns
    {
        /// <summary>Policy-basis options, with the posted code selected.</summary>
        public static List<SelectListItem> GetPolicyBasisSelectList(string? selected)
            => ToSelectListFromEnum<WorkmenCompPolicyBasisCode>(selected);

        /// <summary>True when the value is empty or a known policy-basis code.</summary>
        public static bool IsValidPolicyBasisCode(string? value)
            => IsValidEnumCode<WorkmenCompPolicyBasisCode>(value);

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
