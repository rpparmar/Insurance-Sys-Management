using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InsuranceSys.Domain.Entities
{
    public class CustomerEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int CustomerID { get; set; }
        /// <summary>
        /// URL-safe token from <c>Cryptography.EncryptUtf16UrlSafe</c>, produced when the customer is inserted.
        /// Query-string links reuse this stored value.
        /// </summary>
        public string? EncryptedCustomerId { get; set; }
        public int? LeadID { get; set; }

        #region Customer Details        
        public string FirstName { get; set; } = string.Empty;
        public string? LastName { get; set; }
        public DateTime? DOB { get; set; }
        public DateTime? AnniversaryDate { get; set; }
        public string? Gender { get; set; }
        public string Phone { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? AddressLine1 { get; set; }
        public string? AddressLine2 { get; set; }
        public string? Country { get; set; }
        public string? State { get; set; }
        public string? City { get; set; }
        public string? ZipCode { get; set; }
        #endregion
       
        

        public DateTime CreatedOn { get; set; }
        public DateTime UpdatedOn { get; set; }
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public bool SmsReminderEnabled { get; set; } = true;
        public bool EmailReminderEnabled { get; set; } = true;

        /// <summary>WhatsApp is opt-in only. New customers start with this off.</summary>
        public bool WhatsAppReminderEnabled { get; set; }

        /// <summary>
        /// The assignee's AgencyUsers.UserId.
        /// </summary>
        public int? AssignedTo { get; set; }

        /// <summary>
        /// The value is the inserter's AgencyUsers.UserId.
        /// </summary>
        public int? CreatedByUserId { get; set; }

        /// <summary>
        /// The signed-in AgencyId claim. Set on insert and preserved on update.
        /// </summary>
        public int? AgencyID { get; set; }
    }
}
