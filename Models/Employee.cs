// Models/Employee.cs
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScalaPharmacy.Models
{
    public enum EmploymentType
    {
        FullTime,
        PartTime,
        Contract,
        Casual
    }

    public enum EmployeeRole
    {
        Pharmacist,
        PharmacistAssistant,
        Cashier,
        Driver,
        Admin,
        Manager
    }

    public enum EmploymentStatus
    {
        Active,
        OnLeave,
        Suspended,
        Terminated
    }

    public class Employee
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [Phone]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required]
        [StringLength(13)]
        public string SouthAfricanID { get; set; } = string.Empty;

        public DateTime DateOfBirth { get; set; }

        [Required]
        public EmployeeRole Role { get; set; }

        [Required]
        public EmploymentType EmploymentType { get; set; }

        public EmploymentStatus Status { get; set; } = EmploymentStatus.Active;

        [DataType(DataType.Date)]
        public DateTime HireDate { get; set; } = DateTime.Now;

        [DataType(DataType.Currency)]
        public decimal HourlyRate { get; set; }

        [DataType(DataType.Currency)]
        public decimal MonthlySalary { get; set; }

        // Emergency Contact
        [StringLength(100)]
        public string EmergencyContactName { get; set; } = string.Empty;

        [Phone]
        public string EmergencyContactNumber { get; set; } = string.Empty;

        // Banking Details
        [StringLength(50)]
        public string BankName { get; set; } = string.Empty;

        [StringLength(50)]
        public string AccountNumber { get; set; } = string.Empty;

        [StringLength(20)]
        public string BranchCode { get; set; } = string.Empty;

        // Leave Balances
        public decimal AnnualLeaveDays { get; set; } = 21;
        public decimal SickLeaveDays { get; set; } = 30;
        public decimal FamilyResponsibilityDays { get; set; } = 3;

        public string UserId { get; set; } 
        public virtual ApplicationUser User { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }

        // Navigation properties
        public virtual ICollection<Shift> Shifts { get; set; } = new List<Shift>();
        public virtual ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
        public virtual ICollection<LeaveRequest> LeaveRequests { get; set; } = new List<LeaveRequest>();
        public virtual ICollection<IncidentReport> IncidentReports { get; set; } = new List<IncidentReport>();
        public virtual ICollection<Payroll> Payrolls { get; set; } = new List<Payroll>();
        public virtual ICollection<OvertimeRequest> OvertimeRequests { get; set; } = new List<OvertimeRequest>();
        public virtual ICollection<ShiftSwapRequest> ShiftSwapRequests { get; set; } = new List<ShiftSwapRequest>();
    }
}