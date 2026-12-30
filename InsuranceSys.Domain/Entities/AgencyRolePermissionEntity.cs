using System.ComponentModel.DataAnnotations;

namespace InsuranceSys.Domain.Entities
{
    /// <summary>
    /// One granted permission for an agency role. A missing row means the role does not have that permission.
    /// </summary>
    public class AgencyRolePermissionEntity
    {
        /// <summary>Agency role that received the grant.</summary>
        public int RoleId { get; set; }

        /// <summary>Canonical permission code from PermissionCatalog.</summary>
        [Required]
        [MaxLength(120)]
        public string PermissionCode { get; set; } = string.Empty;

        /// <summary>Master AgencyUsers.UserId of the AgencyAdmin who granted the permission.</summary>
        public int GrantedByUserId { get; set; }

        /// <summary>When the permission was granted. Unchanged grants keep this original value.</summary>
        public DateTime GrantedOn { get; set; }
    }
}
