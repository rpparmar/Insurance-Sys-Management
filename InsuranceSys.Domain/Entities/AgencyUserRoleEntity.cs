using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InsuranceSys.Domain.Entities
{
    /// <summary>
    /// Current agency role assignment for one Master employee. A missing row means the employee is unassigned.
    /// </summary>
    public class AgencyUserRoleEntity
    {
        /// <summary>Master AgencyUsers.UserId. This value is never generated in the tenant database.</summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int UserId { get; set; }

        /// <summary>Assigned agency role in the current tenant.</summary>
        public int RoleId { get; set; }

        /// <summary>Master AgencyUsers.UserId of the AgencyAdmin who created the assignment.</summary>
        public int AssignedByUserId { get; set; }

        /// <summary>When the current assignment was first created. Reassignment keeps this original value.</summary>
        public DateTime AssignedOn { get; set; }

        /// <summary>Master AgencyUsers.UserId of the AgencyAdmin who last replaced the role. Null until the first replacement.</summary>
        public int? ModifiedByUserId { get; set; }

        /// <summary>When the assignment was last replaced. Null until the first replacement.</summary>
        public DateTime? ModifiedOn { get; set; }

        /// <summary>Collection revision for the employee's override set. Advanced once per actual override change.</summary>
        public long OverrideRevision { get; set; }

        /// <summary>SQL Server rowversion token for optimistic concurrency.</summary>
        [Timestamp]
        public byte[] RowVersion { get; set; } = [];

        /// <summary>Assigned agency role. Used only inside the tenant context.</summary>
        public AgencyRoleEntity? Role { get; set; }
    }
}
