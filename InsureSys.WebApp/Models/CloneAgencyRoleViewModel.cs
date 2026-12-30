using InsuranceSys.Domain;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Insurancesys.web.Models
{
    /// <summary>
    /// Clone Role page. Source role details are display-only. The new role name starts blank.
    /// </summary>
    public sealed class CloneAgencyRoleViewModel : IValidatableObject
    {
        /// <summary>Source role used as the one-time starting configuration.</summary>
        public int SourceRoleId { get; set; }

        /// <summary>Source role name shown as read-only text.</summary>
        public string SourceRoleName { get; set; } = string.Empty;

        /// <summary>Source role description shown as read-only text.</summary>
        public string? SourceRoleDescription { get; set; }

        /// <summary>True when the source role is currently active.</summary>
        public bool SourceRoleIsActive { get; set; }

        /// <summary>Original source role rowversion as Base64.</summary>
        public string SourceRoleRowVersion { get; set; } = string.Empty;

        /// <summary>Number of recognized catalogue permissions currently granted to the source role.</summary>
        public int SourcePermissionCount { get; set; }

        /// <summary>True when the source role still stores permission codes that the catalogue no longer registers.</summary>
        public bool HasObsoleteSourcePermissions { get; set; }

        /// <summary>Always zero so remote uniqueness treats Clone Role as a create.</summary>
        public int RoleId { get; set; }

        /// <summary>Name for the new role. Required after trim.</summary>
        [Required(ErrorMessage = Constants.AgencyRoles.RoleNameRequired)]
        [MaxLength(Constants.AgencyRoles.RoleNameMaxLength, ErrorMessage = Constants.AgencyRoles.RoleNameTooLong)]
        [RegularExpression(@".*\S.*", ErrorMessage = Constants.AgencyRoles.RoleNameRequired)]
        [Remote(action: "IsRoleNameAvailable", controller: "AgencyRole", AdditionalFields = nameof(RoleId))]
        public string NewRoleName { get; set; } = string.Empty;

        /// <summary>Optional description copied from the source role and editable before create.</summary>
        [MaxLength(Constants.AgencyRoles.DescriptionMaxLength, ErrorMessage = Constants.AgencyRoles.DescriptionTooLong)]
        public string? Description { get; set; }

        /// <summary>Catalogue fingerprint used to reject a stale clone page.</summary>
        public string CatalogVersion { get; set; } = string.Empty;

        /// <summary>Shared permission matrix preselected from the source role.</summary>
        public RolePermissionViewModel PermissionMatrix { get; set; } = new();

        /// <summary>
        /// Rejects a whitespace-only new role name. Leading and trailing spaces are otherwise allowed until save trim.
        /// </summary>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (string.IsNullOrWhiteSpace(NewRoleName))
                yield return new ValidationResult(Constants.AgencyRoles.RoleNameRequired, [nameof(NewRoleName)]);
        }
    }
}
