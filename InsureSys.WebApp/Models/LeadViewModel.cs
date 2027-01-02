using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace Insurancesys.web.Models
{
    public class LeadViewModel
    {
        public LeadViewModel()
        {
            lstCompanies = new();
            lstInsuranceType = new();
            lstLeadStatus = new();
        }
        public int LeadID { get; set; }
        public string? FormTicket { get; set; }
        #region Basic Info
        [Required(ErrorMessage = "Enter first name")]
        [StringLength(20)]
        public string FirstName { get; set; } = string.Empty;
        [StringLength(20)]
        public string? LastName { get; set; }
        [StringLength(100)]
        [EmailAddress(ErrorMessage = "Invalid email address")]
        public string? Email { get; set; }
        [Required(ErrorMessage = "Enter phone number")]
        [RegularExpression(@"^[6-9][0-9]{9}$", ErrorMessage = "Please enter a valid 10-digit mobile number")]
        [StringLength(10, MinimumLength = 10, ErrorMessage = "Mobile number must be exactly 10 digits")]
        public string PhoneNumber { get; set; } = string.Empty;
        [StringLength(500)]
        public string? Address { get; set; }
        #endregion
        public DateTime? NextFollowUpDate { get; set; }
        [StringLength(255)]
        public string? Notes { get; set; }
        public bool IsEditMode { get; set; }
        [StringLength(50)]
        public string? LeadSource { get; set; }        
        #region Dropdown
        public string? CompanyID { get; set; }
        public List<SelectListItem> lstCompanies { get; set; }

        /// <summary>
        /// Active sub users of the signed-in agency. Null hides the Assigned To dropdown.
        /// </summary>
        public List<SelectListItem>? SubUserSelectList { get; set; }
        [Required(ErrorMessage = "Select type of insurance")]
        public string PolicyTypeID { get; set; } = string.Empty;
        public List<SelectListItem> lstInsuranceType { get; set; }
        public string? LeadStatus { get; set; }
        public List<SelectListItem> lstLeadStatus{ get; set; }

        /// <summary>
        /// The assignee's AgencyUsers.UserId.
        /// </summary>
        public int? AssignedTo { get; set; }
        #endregion
    }
}
