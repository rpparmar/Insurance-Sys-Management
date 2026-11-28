using System.ComponentModel.DataAnnotations;

namespace Insurancesys.web.Models.Enums
{
    /// <summary>Stored occupancy codes for Fire and Burglary premises. Labels are the workbook wording.</summary>
    public enum FireBurglaryOccupancyTypeCode
    {
        /// <summary>Office occupancy.</summary>
        [Display(Name = "Office")]
        Office,

        /// <summary>Retail shop occupancy.</summary>
        [Display(Name = "Retail Shop")]
        RetailShop,

        /// <summary>Warehouse or godown occupancy.</summary>
        [Display(Name = "Warehouse/Godown")]
        WarehouseGodown,

        /// <summary>Factory occupancy.</summary>
        [Display(Name = "Factory")]
        Factory
    }

    /// <summary>Stored construction-class codes for Fire and Burglary premises. Labels are the workbook wording.</summary>
    public enum FireBurglaryConstructionClassCode
    {
        /// <summary>RCC or brick construction.</summary>
        [Display(Name = "Class A: RCC/Brick")]
        ClassA,

        /// <summary>Metal or asbestos construction.</summary>
        [Display(Name = "Class B: Metal/Asbestos")]
        ClassB,

        /// <summary>Kutcha or temporary construction.</summary>
        [Display(Name = "Kutcha/Temporary")]
        Kutcha
    }

    /// <summary>Stored fire valuation codes. Labels are the workbook wording.</summary>
    public enum FireBasisOfValuationCode
    {
        /// <summary>Claims settle at market value, after depreciation.</summary>
        [Display(Name = "Market Value")]
        MarketValue,

        /// <summary>Claims settle at reinstatement value.</summary>
        [Display(Name = "Reinstatement Value (RIV)")]
        ReinstatementValue
    }

    /// <summary>Stored burglary coverage codes. Labels are the workbook wording.</summary>
    public enum BurglaryCoverageBasisCode
    {
        /// <summary>Cover for the full stock value.</summary>
        [Display(Name = "Full Value")]
        FullValue,

        /// <summary>Cover for a fixed percentage of stock value.</summary>
        [Display(Name = "First Loss")]
        FirstLoss
    }
}
