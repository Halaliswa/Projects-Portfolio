// Models/ShiftSwapRequest.cs
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScalaPharmacy.Models
{
    public enum SwapStatus
    {
        Pending,
        Approved,
        Rejected
    }

    public class ShiftSwapRequest
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int RequestingEmployeeId { get; set; }

        [Required]
        public int TargetEmployeeId { get; set; }

        [Required]
        public int RequestingShiftId { get; set; }

        [Required]
        public int TargetShiftId { get; set; }

        [StringLength(500)]
        public string Reason { get; set; } = string.Empty;

        public SwapStatus Status { get; set; } = SwapStatus.Pending;

        public string RejectionReason { get; set; } = string.Empty;

        public DateTime RequestedAt { get; set; } = DateTime.Now;
        public DateTime? ReviewedAt { get; set; }
        public int? ReviewedBy { get; set; }

        // Navigation properties - with NO ACTION on delete
        [ForeignKey("RequestingEmployeeId")]
        public virtual Employee RequestingEmployee { get; set; } = null;

        [ForeignKey("TargetEmployeeId")]
        public virtual Employee TargetEmployee { get; set; } = null;

        [ForeignKey("RequestingShiftId")]
        public virtual Shift RequestingShift { get; set; } = null;

        [ForeignKey("TargetShiftId")]
        public virtual Shift TargetShift { get; set; } = null;
    }
}