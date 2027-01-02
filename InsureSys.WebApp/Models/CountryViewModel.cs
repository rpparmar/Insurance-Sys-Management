using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace Insurancesys.web.Models
{
    public class CountryViewModel
    {
        public int CountryID { get; set; }

        [Required(ErrorMessage = "Country name is required")]
        [MaxLength(100)]
        [Remote(action: "IsCountryNameExist", controller: "Country", AdditionalFields = nameof(CountryID))]
        public string CountryName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Country code is required")]
        [MaxLength(5)]
        [Remote(action: "IsCountryCodeExist", controller: "Country", AdditionalFields = nameof(CountryID))]
        public string CountryCode { get; set; } = string.Empty;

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
