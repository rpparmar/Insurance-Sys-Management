using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InsuranceSys.Domain.Entities
{
    /// <summary>
    /// Agency-defined business role stored in the current tenant database.
    /// Distinct from the platform Roles enum used for login.
    /// </summary>
    public class AgencyRoleEntity
    {
        /// <summary>Identity key for this agency role.</summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int RoleId { get; set; }

        /// <summary>Display name of the agency role. Unique among roles that are not deleted.</summary>
        [Required]
        [MaxLength(100)]
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Optional description of the agency role.</summary>
        [MaxLength(500)]
        public string? Description { get; set; }

        /// <summary>Whether the role is active. Inactive roles remain visible on the listing.</summary>
        public bool IsActive { get; set; } = true;

        /// <summary>Soft-delete flag. Deleted roles are excluded from the listing.</summary>
        public bool IsDeleted { get; set; }

        /// <summary>Master AgencyUsers.UserId of the person who created the role.</summary>
        public int CreatedByUserId { get; set; }

        /// <summary>When the role was created.</summary>
        public DateTime CreatedOn { get; set; }

        /// <summary>Master AgencyUsers.UserId of the person who last modified the role.</summary>
        public int? ModifiedByUserId { get; set; }

        /// <summary>When the role was last modified.</summary>
        public DateTime? ModifiedOn { get; set; }

        /// <summary>SQL Server rowversion token for later optimistic concurrency.</summary>
        [Timestamp]
        public byte[] RowVersion { get; set; } = [];
    }
}
