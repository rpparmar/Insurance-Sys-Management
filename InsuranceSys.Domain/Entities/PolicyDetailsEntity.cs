using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static InsuranceSys.Domain.Constants;

namespace InsuranceSys.Domain.Entities
{
    public class PolicyDetailsEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("PolicyID")]
        public int PolicyId { get; set; }
        public int CustomerID { get; set; }
        public int InsuranceTypeID { get; set; }
        public string PolicyNumber { get; set; } = string.Empty;        
        public DateTime? PolicyStartDate { get; set; }        
        public DateTime? PolicyDueDate { get; set; }

        /// <summary>Policy term in whole years. A new row starts at 1.</summary>
        public int? PolicyTermYears { get; set; }

        /// <summary>Insurer key. Matches <c>CompanyMaster.CompanyID</c>. Null when no insurer is stored.</summary>
        public int? Company { get; set; }               
        public decimal? GrosssPremium { get; set; }        
        public decimal? NetPremium { get; set; }        
        public decimal? ODPremium { get; set; }        
        public decimal? NCB { get; set; }
        public string? Dealer { get; set; }
        public string? SM { get; set; }

        /// <summary>
        /// When false, a renewal SMS is not sent for this policy. Birthday and anniversary ignore this switch.
        /// </summary>
        public bool RenewalSmsEnabled { get; set; } = true;

        /// <summary>
        /// When false, a renewal email is not sent for this policy. Birthday and anniversary ignore this switch.
        /// </summary>
        public bool RenewalEmailEnabled { get; set; } = true;

        /// <summary>
        /// When false, a renewal WhatsApp message is not sent for this policy.
        /// The customer WhatsApp switch still gates the send. Birthday and anniversary ignore this switch.
        /// </summary>
        public bool RenewalWhatsAppEnabled { get; set; } = true;

        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? CreatedOn { get; set; }
        public DateTime? UpdatedOn { get; set; }

        /// <summary>
        /// The signed-in AgencyId claim. Set on insert and preserved on update.
        /// </summary>
        public int? AgencyID { get; set; }
    }
}
