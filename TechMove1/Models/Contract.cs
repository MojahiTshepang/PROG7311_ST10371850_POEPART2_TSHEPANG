using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TechMove1.Models
{
    public enum ContractStatus
    {
        Draft,
        Active,
        Expired,
        OnHold
    }

    public enum ServiceLevel
    {
        Standard,
        Express,
        Premium,
        Intermodal
    }

    public class Contract
    {
        [Key]
        public int ContractId { get; set; }

        [Required]
        [StringLength(50)]
        public string ContractNumber { get; set; } = string.Empty;

        [Required]
        public int ClientId { get; set; }

        [ForeignKey("ClientId")]
        public virtual Client? Client { get; set; }

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        [Required]
        public ContractStatus Status { get; set; } = ContractStatus.Draft;

        [Required]
        public ServiceLevel ServiceLevel { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal BaseRate { get; set; }

        [StringLength(500)]
        public string TermsAndConditions { get; set; } = string.Empty;

        [StringLength(500)]
        public string SignedAgreementPath { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        // Navigation property
        public virtual ICollection<ServiceRequest>? ServiceRequests { get; set; }

        // Helper methods
        public bool IsActive()
        {
            return Status == ContractStatus.Active &&
                   StartDate <= DateTime.UtcNow &&
                   EndDate >= DateTime.UtcNow;
        }

        public bool CanAcceptServiceRequests()
        {
            return Status == ContractStatus.Active && EndDate > DateTime.UtcNow;
        }
    }
}