// Models/Attendance.cs
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScalaPharmacy.Models
{
    public enum AttendanceStatus
    {
        Present,
        Absent,
        Late,
        EarlyLeave,
        Holiday,
        Leave
    }

    public class Attendance
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int EmployeeId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime Date { get; set; }

        [DataType(DataType.Time)]
        public DateTime? ClockInTime { get; set; }

        [DataType(DataType.Time)]
        public DateTime? ClockOutTime { get; set; }

        public decimal HoursWorked { get; set; }

        public decimal OvertimeHours { get; set; }

        public AttendanceStatus Status { get; set; }

        public string Notes { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }



        // Navigation properties
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; } = null;
    }
}