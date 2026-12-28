using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InsuranceSys.Domain.Entities
{
    /// <summary>
    /// Workmen's Compensation facts for one policy. Product fields live on this row so a WC save does not write a Fire or Burglary row.
    /// </summary>
    public class PolicyWorkmenCompDetailsEntity
    {
        /// <summary>Identity key for this Workmen's Compensation row.</summary>
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int PolicyWorkmenCompDetailsId { get; set; }

        /// <summary>Policy this row belongs to. Unique: one Workmen's Compensation row per policy.</summary>
        public int PolicyId { get; set; }

        /// <summary>Nature of the insured business. Free text, not a coded list.</summary>
        public string BusinessNature { get; set; } = string.Empty;

        /// <summary>Address of the work site covered by the policy.</summary>
        public string WorkSiteAddress { get; set; } = string.Empty;

        /// <summary>Named Basis or Unnamed Basis. Stored as the enum name.</summary>
        public string PolicyBasis { get; set; } = string.Empty;

        /// <summary>Number of skilled workers covered.</summary>
        public int SkilledWorkerCount { get; set; }

        /// <summary>Annual wages paid to skilled workers.</summary>
        public decimal SkilledAnnualWages { get; set; }

        /// <summary>Number of unskilled workers covered.</summary>
        public int UnskilledWorkerCount { get; set; }

        /// <summary>Annual wages paid to unskilled workers.</summary>
        public decimal UnskilledAnnualWages { get; set; }

        /// <summary>Number of clerical staff covered. Optional.</summary>
        public int? ClericalStaffCount { get; set; }

        /// <summary>Annual wages paid to clerical staff. Optional.</summary>
        public decimal? ClericalAnnualWages { get; set; }

        /// <summary>Whether contract workers are included in the cover.</summary>
        public bool IncludesContractWorkers { get; set; }

        /// <summary>Contractor name. Stored only when contract workers are included.</summary>
        public string? ContractorName { get; set; }

        /// <summary>Medical extension limit. Optional.</summary>
        public decimal? MedicalExtensionLimit { get; set; }

        /// <summary>Whether occupational disease cover is included.</summary>
        public bool IncludeOccupationalDisease { get; set; }

        /// <summary>Whether compressed-air and terrorism cover is included.</summary>
        public bool IncludeCompressedAirTerrorism { get; set; }

        /// <summary>When this row was first saved.</summary>
        public DateTime? CreatedOn { get; set; }

        /// <summary>When this row was last saved.</summary>
        public DateTime? UpdatedOn { get; set; }
    }
}
