// Models/Shift.cs
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScalaPharmacy.Models
{
    public enum ShiftType
    {
        Morning,    // 06:00 - 14:00
        Afternoon,  // 14:00 - 22:00
        Night       // 22:00 - 06:00
    }

    public enum ShiftStatus
    {
        Scheduled,
        Confirmed,
        InProgress,
        Completed,
        Cancelled
    }

    public class Shift
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int EmployeeId { get; set; }

        [Required]
        public ShiftType ShiftType { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime ShiftDate { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public DateTime StartTime { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public DateTime EndTime { get; set; }

        public ShiftStatus Status { get; set; } = ShiftStatus.Scheduled;

        public bool IsAccepted { get; set; }
        public DateTime? AcceptedAt { get; set; }

        public string Notes { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public int? CreatedBy { get; set; }

        // Navigation properties
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; } = null;

        public string QrCode { get; set; }  // Unique QR code for this shift
        public string AccessCode { get; set; }  // Numeric access code (6 digits)
        public bool QrCodeScanned { get; set; }  // Whether QR code has been scanned
        public bool AccessCodeUsed { get; set; }  // Whether access code has been used
        public DateTime? QrCodeGeneratedAt { get; set; }  // When QR was generated
        public DateTime? AccessCodeGeneratedAt { get; set; }  // When access code was generated
    }
}