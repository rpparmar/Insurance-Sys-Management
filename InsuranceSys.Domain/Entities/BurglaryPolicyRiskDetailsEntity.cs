using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InsuranceSys.Domain.Entities
{
    /// <summary>
    /// Burglary risk facts for one policy. Premises columns shared with Fire are stored on this row so a Burglary save does not write a Fire row.
    /// </summary>
    public class BurglaryPolicyRiskDetailsEntity
    {
        /// <summary>Identity key for this Burglary risk row.</summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int BurglaryPolicyRiskDetailsId { get; set; }

        /// <summary>Policy this risk row belongs to. Unique: one Burglary risk row per policy.</summary>
        public int PolicyId { get; set; }

        /// <summary>Exact physical risk location, often different from the customer billing address.</summary>
        public string PremisesAddress { get; set; } = string.Empty;

        /// <summary>City of the risk location, used for regional rating and reporting.</summary>
        public string PremisesCity { get; set; } = string.Empty;

        /// <summary>PIN code of the risk location, used to track exposure.</summary>
        public string PremisesPinCode { get; set; } = string.Empty;

        /// <summary>How the premises are used. Stored as an occupancy code.</summary>
        public string OccupancyType { get; set; } = string.Empty;

        /// <summary>Structural class of the premises. Stored as a construction code.</summary>
        public string ConstructionClass { get; set; } = string.Empty;

        /// <summary>Age of the building in years.</summary>
        public int? BuildingAgeYears { get; set; }

        /// <summary>Floor of the risk location.</summary>
        public string? FloorNumber { get; set; }

        /// <summary>Lender when the property or stock is financed.</summary>
        public string? HypothecationBank { get; set; }

        /// <summary>Whether the client had a fire or burglary claim in recent years.</summary>
        public bool PreviousLossHistory { get; set; }

        /// <summary>Claim amounts, dates, and corrective actions after a prior loss.</summary>
        public string? PreviousLossDetails { get; set; }

        /// <summary>Excess borne by the insured per claim.</summary>
        public decimal DeductibleAmount { get; set; }

        /// <summary>Full value or first loss. Stored as a coverage code.</summary>
        public string CoverageBasis { get; set; } = string.Empty;

        /// <summary>Percentage insured when coverage is first loss.</summary>
        public decimal? FirstLossPercentage { get; set; }

        /// <summary>Limit for stock stolen in a break-in.</summary>
        public decimal? StockInTradeSumInsured { get; set; }

        /// <summary>Sub-limit for cash locked in a safe.</summary>
        public decimal? CashInSafeSumInsured { get; set; }

        /// <summary>Cover for cash carried between the premises and the bank.</summary>
        public decimal? CashInTransitSumInsured { get; set; }

        /// <summary>Physical barriers required as policy warranties.</summary>
        public string PhysicalSecurityMeasures { get; set; } = string.Empty;

        /// <summary>Surveillance and alarm systems.</summary>
        public string? ElectronicSecuritySystems { get; set; }

        /// <summary>Whether a watchman is present around the clock.</summary>
        public bool Has24x7SecurityGuard { get; set; }

        /// <summary>Brand and model of the safe when cash in safe is insured.</summary>
        public string? SafeMakeAndModel { get; set; }

        /// <summary>Maximum consecutive days the premises may stay closed before cover suspends.</summary>
        public int MaxUnoccupancyDays { get; set; }

        /// <summary>Rider for theft without forcible entry.</summary>
        public bool IncludeTheftExtension { get; set; }

        /// <summary>Riot, strike, and malicious damage rider.</summary>
        public bool IncludeRSMD { get; set; }

        /// <summary>When this risk row was first saved.</summary>
        public DateTime? CreatedOn { get; set; }

        /// <summary>When this risk row was last saved.</summary>
        public DateTime? UpdatedOn { get; set; }
    }
}
