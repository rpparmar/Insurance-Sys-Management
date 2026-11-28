using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InsuranceSys.Domain.Entities
{
    /// <summary>
    /// Fire risk facts for one policy. Premises columns shared with Burglary are stored on this row so a Fire save does not write a Burglary row.
    /// </summary>
    public class FirePolicyRiskDetailsEntity
    {
        /// <summary>Identity key for this Fire risk row.</summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int FirePolicyRiskDetailsId { get; set; }

        /// <summary>Policy this risk row belongs to. Unique: one Fire risk row per policy.</summary>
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

        /// <summary>How fire claims are settled. Stored as a valuation code.</summary>
        public string BasisOfValuation { get; set; } = string.Empty;

        /// <summary>Sum insured for the structure, plinth, and foundation.</summary>
        public decimal? BuildingSumInsured { get; set; }

        /// <summary>Sum insured for fixed machinery and electrical plant.</summary>
        public decimal? PlantMachinerySumInsured { get; set; }

        /// <summary>Sum insured for stock held on the premises.</summary>
        public decimal? StockSumInsured { get; set; }

        /// <summary>Sum insured for fit-outs, workstations, and office equipment.</summary>
        public decimal? FurnitureFixturesSumInsured { get; set; }

        /// <summary>Whether flammable or explosive goods are stored.</summary>
        public bool HasHazardousGoods { get; set; }

        /// <summary>Chemicals and quantities stored when hazardous goods are present.</summary>
        public string? HazardousGoodsDescription { get; set; }

        /// <summary>Active fire safety installations on the premises.</summary>
        public string? FireProtectionMeasures { get; set; }

        /// <summary>Whether a valid fire NOC is held.</summary>
        public bool HasValidFireNOC { get; set; }

        /// <summary>Distance to the nearest fire station, in kilometres.</summary>
        public decimal? DistanceToFireStationKm { get; set; }

        /// <summary>Whether stock cover floats across locations under one sum insured.</summary>
        public bool IsFloaterPolicy { get; set; }

        /// <summary>Storm, tempest, flood, and inundation rider.</summary>
        public bool IncludeSTFI { get; set; }

        /// <summary>Earthquake rider.</summary>
        public bool IncludeEarthquake { get; set; }

        /// <summary>Terrorism rider.</summary>
        public bool IncludeTerrorism { get; set; }

        /// <summary>When this risk row was first saved.</summary>
        public DateTime? CreatedOn { get; set; }

        /// <summary>When this risk row was last saved.</summary>
        public DateTime? UpdatedOn { get; set; }
    }
}
