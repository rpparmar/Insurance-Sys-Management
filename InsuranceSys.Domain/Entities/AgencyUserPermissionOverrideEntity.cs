using System.ComponentModel.DataAnnotations;

namespace InsuranceSys.Domain.Entities
{
    /// <summary>
    /// One explicit Allow or Deny for an employee. A missing row means Inherit.
    /// </summary>
    public class AgencyUserPermissionOverrideEntity
    {
        /// <summary>Master AgencyUsers.UserId. Matches the current tenant assignment.</summary>
        public int UserId { get; set; }

        /// <summary>Canonical permission code from PermissionCatalog.</summary>
        [Required]
        [MaxLength(120)]
        public string PermissionCode { get; set; } = string.Empty;

        /// <summary>True for Allow. False for Deny.</summary>
        public bool IsAllowed { get; set; }

        /// <summary>Master AgencyUsers.UserId of the AgencyAdmin who created the override.</summary>
        public int CreatedByUserId { get; set; }

        /// <summary>When the override was first stored. Unchanged rows keep this original value.</summary>
        public DateTime CreatedOn { get; set; }

        /// <summary>Master AgencyUsers.UserId of the AgencyAdmin who last changed Allow to Deny or the reverse. Null until the first change.</summary>
        public int? ModifiedByUserId { get; set; }

        /// <summary>When the override was last changed. Null until the first change.</summary>
        public DateTime? ModifiedOn { get; set; }

        /// <summary>SQL Server rowversion token for the override row.</summary>
        [Timestamp]
        public byte[] RowVersion { get; set; } = [];

        /// <summary>Current assignment that owns this override. Used only inside the tenant context.</summary>
        public AgencyUserRoleEntity? Assignment { get; set; }
    }
}
