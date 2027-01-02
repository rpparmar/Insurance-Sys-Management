using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace Insurancesys.web.Models
{
    public class LeadStatusViewModel
    {
        public int LeadStatusID { get; set; }
        [Required(ErrorMessage = "Enter lead status")]
        [Remote(action: "IsLeadStatusExist", controller: "LeadStatus", AdditionalFields = nameof(LeadStatusID))]
        public string LeadStatus { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        [BindNever]
        public bool IsDeleted { get; set; }
        [BindNever]
        public DateTime CreatedOn { get; set; }
        [BindNever]
        public DateTime UpdatedOn { get; set; }
        public bool IsEditMode { get; set; }
    }
}
