using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Insurancesys.web.Models
{
    public sealed class SubUserViewModel : IValidatableObject
    {
        public int UserId { get; set; }

        [Required(ErrorMessage = "Enter username")]
        [MaxLength(100)]
        [RegularExpression(@"^[a-zA-Z0-9_@]+$", ErrorMessage = "Use only letters, numbers, underscore (_), and at-sign (@). No spaces.")]
        [Remote(action: "IsUserNameAvailable", controller: "SubUsers", AdditionalFields = nameof(UserId))]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Select role")]
        [Range(3, int.MaxValue, ErrorMessage = "Invalid role selection.")]
        public int Role { get; set; }

        [Required(ErrorMessage = "Enter first name")]
        [MaxLength(25)]
        public string FirstName { get; set; } = string.Empty;

        [MaxLength(25)]
        public string? MiddleName { get; set; }

        [Required(ErrorMessage = "Enter last name")]
        [MaxLength(25)]
        public string LastName { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Invalid email address")]
        [MaxLength(256)]
        public string? Email { get; set; }

        [MinLength(8, ErrorMessage = "Password must be at least 8 characters")]
        [DataType(DataType.Password)]
        public string? Password { get; set; }

        [Compare(nameof(Password), ErrorMessage = "Passwords do not match")]
        [DataType(DataType.Password)]
        public string? ConfirmPassword { get; set; }

        public bool IsActive { get; set; } = true;
        public bool IsEditMode { get; set; }

        /// <summary>Optional agency role selected on Add or Edit. Empty means Unassigned.</summary>
        public int? AssignedRoleId { get; set; }

        /// <summary>Display name of the current assignment. Not bound from the browser.</summary>
        [BindNever]
        public string? AssignedRoleName { get; set; }

        /// <summary>Whether the current assignment role is active. Not bound from the browser.</summary>
        [BindNever]
        public bool AssignedRoleIsActive { get; set; } = true;

        /// <summary>Original mapping token posted back for concurrency checks.</summary>
        public string? AssignmentRowVersion { get; set; }

        /// <summary>True when the form originally showed an assignment.</summary>
        public bool OriginallyAssigned { get; set; }

        /// <summary>Original assigned role id used to detect keep, replace, and remove.</summary>
        public int? OriginalAssignedRoleId { get; set; }

        /// <summary>Current override count shown during reassignment. Not trusted as proof of stored state.</summary>
        [BindNever]
        public int OverrideCount { get; set; }

        /// <summary>Original override collection revision posted back for concurrency checks.</summary>
        public long? OverrideRevision { get; set; }

        /// <summary>True when reassignment or removal should clear stored overrides.</summary>
        public bool ClearOverrides { get; set; } = true;

        /// <summary>Comma-separated retained override codes when ClearOverrides is false.</summary>
        public string? RetainedOverrideCodes { get; set; }

        /// <summary>Stored overrides available for a retention review. Not bound from the browser.</summary>
        [BindNever]
        public IReadOnlyList<string> StoredOverrideSummaries { get; set; } = [];

        /// <summary>True when the assignment lookup failed and the mapping must not be changed.</summary>
        [BindNever]
        public bool AssignmentLookupFailed { get; set; }

        /// <summary>Active roles available for a new assignment. Not bound from the browser.</summary>
        [BindNever]
        public List<SelectListItem> AvailableRoles { get; set; } = [];

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var passwordProvided = !string.IsNullOrWhiteSpace(Password);
            var confirmProvided = !string.IsNullOrWhiteSpace(ConfirmPassword);

            if (!IsEditMode)
            {
                if (!passwordProvided)
                {
                    yield return new ValidationResult("Enter password", new[] { nameof(Password) });
                    yield break;
                }
            }
            else
            {
                if (!passwordProvided && !confirmProvided)
                    yield break;
            }

            if (passwordProvided && Password!.Length < 8)
                yield return new ValidationResult("Password must be at least 8 characters", new[] { nameof(Password) });

            if (!string.Equals(Password, ConfirmPassword, StringComparison.Ordinal))
                yield return new ValidationResult("Passwords do not match", new[] { nameof(ConfirmPassword) });
        }
    }
}

