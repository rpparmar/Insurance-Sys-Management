using System.ComponentModel.DataAnnotations;

namespace InsuranceSys.Domain.Entities
{
    /// <summary>
    /// Append-only permission change history. Role-level grants leave TargetUserId null.
    /// </summary>
    public class AgencyPermissionAuditLogEntity
    {
        /// <summary>Identity key for this audit row.</summary>
        public long AuditId { get; set; }

        /// <summary>Groups every grant and revoke written by one successful save.</summary>
        public Guid ChangeSetId { get; set; }

        /// <summary>Affected agency role. Null only when a later phase records a user-level change without a role.</summary>
        public int? RoleId { get; set; }

        /// <summary>Affected employee. Null for role-level permission changes.</summary>
        public int? TargetUserId { get; set; }

        /// <summary>Canonical permission code that was granted or revoked.</summary>
        [MaxLength(120)]
        public string? PermissionCode { get; set; }

        /// <summary>PermissionGranted, PermissionRevoked, or RoleCloned.</summary>
        [Required]
        [MaxLength(50)]
        public string ActionType { get; set; } = string.Empty;

        /// <summary>State before the change, such as NotGranted or Granted.</summary>
        [MaxLength(500)]
        public string? PreviousValue { get; set; }

        /// <summary>State after the change, such as Granted or NotGranted.</summary>
        [MaxLength(500)]
        public string? NewValue { get; set; }

        /// <summary>Master AgencyUsers.UserId of the AgencyAdmin who saved the change.</summary>
        public int ChangedByUserId { get; set; }

        /// <summary>When the change was recorded.</summary>
        public DateTime ChangedOn { get; set; }
    }
}
