using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace Insurancesys.web.Models
{
    public class StateViewModel
    {
        public int StateID { get; set; }

        [Required(ErrorMessage = "Country is required")]
        public int CountryID { get; set; }

        [Required(ErrorMessage = "State name is required")]
        [MaxLength(100)]
        [Remote(action: "IsStateNameExist", controller: "State", AdditionalFields = nameof(CountryID) + "," + nameof(StateID))]
        public string StateName { get; set; } = string.Empty;

        [Required(ErrorMessage = "State code is required")]
        [MaxLength(5)]
        [Remote(action: "IsStateCodeExist", controller: "State", AdditionalFields = nameof(CountryID) + "," + nameof(StateID))]
        public string StateCode { get; set; } = string.Empty;

        public bool IsActive { get; set; }
        [BindNever]
        public bool IsDeleted { get; set; }
        [BindNever]
        public DateTime CreatedOn { get; set; }
        [BindNever]
        public DateTime UpdatedOn { get; set; }
        public bool IsEditMode { get; set; }
        [BindNever]
        public List<SelectListItem> CountrySelectList { get; set; } = new();
    }
}
