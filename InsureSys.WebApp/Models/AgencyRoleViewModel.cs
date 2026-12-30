using InsuranceSys.Domain;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Insurancesys.web.Models
{
    /// <summary>
    /// Add and edit form for an agency-defined role. Status and audit fields are not posted.
    /// </summary>
    public sealed class AgencyRoleViewModel : IValidatableObject
    {
        /// <summary>Existing role key. Zero on create.</summary>
        public int RoleId { get; set; }

        /// <summary>Role display name. Required after trim.</summary>
        [Required(ErrorMessage = Constants.AgencyRoles.RoleNameRequired)]
        [MaxLength(Constants.AgencyRoles.RoleNameMaxLength, ErrorMessage = Constants.AgencyRoles.RoleNameTooLong)]
        [RegularExpression(@".*\S.*", ErrorMessage = Constants.AgencyRoles.RoleNameRequired)]
        [Remote(action: "IsRoleNameAvailable", controller: "AgencyRole", AdditionalFields = nameof(RoleId))]
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Optional role description.</summary>
        [MaxLength(Constants.AgencyRoles.DescriptionMaxLength, ErrorMessage = Constants.AgencyRoles.DescriptionTooLong)]
        public string? Description { get; set; }

        /// <summary>Original SQL Server rowversion. Required on edit.</summary>
        public byte[]? RowVersion { get; set; }

        /// <summary>True when the form is editing an existing role.</summary>
        public bool IsEditMode { get; set; }

        /// <summary>
        /// Rejects a whitespace-only role name. Leading and trailing spaces are otherwise allowed until save trim.
        /// </summary>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (string.IsNullOrWhiteSpace(RoleName))
                yield return new ValidationResult(Constants.AgencyRoles.RoleNameRequired, [nameof(RoleName)]);
        }
    }
}
