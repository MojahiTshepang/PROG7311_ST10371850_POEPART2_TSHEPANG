using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TechMove1.Models
{
    public enum RequestStatus
    {
        Pending,
        Approved,
        InProgress,
        Completed,
        Rejected,
        Cancelled
    }

    public class ServiceRequest
    {
        [Key]
        public int ServiceRequestId { get; set; }

        [Required]
        [StringLength(50)]
        public string RequestNumber { get; set; } = string.Empty;

        [Required]
        public int ContractId { get; set; }

        [ForeignKey("ContractId")]
        public virtual Contract? Contract { get; set; }

        [Required]
        [StringLength(200)]
        public string Description { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal AmountUSD { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal AmountZAR { get; set; }

        [Column(TypeName = "decimal(18,4)")]
        public decimal ExchangeRateUsed { get; set; }

        [Required]
        public RequestStatus Status { get; set; } = RequestStatus.Pending;

        [StringLength(500)]
        public string Notes { get; set; } = string.Empty;

        public DateTime RequestDate { get; set; } = DateTime.UtcNow;
        public DateTime? CompletedDate { get; set; }

        // Tracking
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Helper method
        public bool IsEditable()
        {
            return Status == RequestStatus.Pending || Status == RequestStatus.Rejected;
        }
    }
}