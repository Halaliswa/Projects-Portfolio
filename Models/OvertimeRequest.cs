// Models/OvertimeRequest.cs
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScalaPharmacy.Models
{
    public enum OvertimeStatus
    {
        Pending,
        Approved,
        Rejected
    }

    public class OvertimeRequest
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int EmployeeId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime Date { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public DateTime StartTime { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public DateTime EndTime { get; set; }

        public decimal HoursRequested => (decimal)(EndTime - StartTime).TotalHours;

        [StringLength(500)]
        public string Reason { get; set; } = string.Empty;

        public OvertimeStatus Status { get; set; } = OvertimeStatus.Pending;

        public string RejectionReason { get; set; } = string.Empty;

        public DateTime RequestedAt { get; set; } = DateTime.Now;
        public DateTime? ReviewedAt { get; set; }
        public int? ReviewedBy { get; set; }
        public bool IsPaid { get; set; }

        // Navigation properties
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; } = null;
    }
}