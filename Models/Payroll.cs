// Models/Payroll.cs
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScalaPharmacy.Models
{
    public enum PayrollStatus
    {
        Draft,
        PendingApproval,
        Approved,
        Processed,
        Paid
    }

    public class Payroll
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int EmployeeId { get; set; }

        [Required]
        public int Year { get; set; }

        [Required]
        public int Month { get; set; }

        // Earnings
        public decimal BasicSalary { get; set; }
        public decimal OvertimePay { get; set; }
        public decimal HolidayPay { get; set; }
        public decimal Allowances { get; set; }
        public decimal Bonus { get; set; }

        public decimal GrossPay => BasicSalary + OvertimePay + HolidayPay + Allowances + Bonus;

        // Deductions
        public decimal Tax { get; set; }
        public decimal UIF { get; set; }
        public decimal Pension { get; set; }
        public decimal MedicalAid { get; set; }
        public decimal OtherDeductions { get; set; }

        public decimal TotalDeductions => Tax + UIF + Pension + MedicalAid + OtherDeductions;

        public decimal NetPay => GrossPay - TotalDeductions;

        // Payment Details
        public PayrollStatus Status { get; set; } = PayrollStatus.Draft;
        public string PaymentReference { get; set; } = string.Empty;
        public string BankReference { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? ProcessedAt { get; set; }
        public DateTime? PaidAt { get; set; }
        public int? ProcessedBy { get; set; }

        // Navigation properties
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; } = null;
    }
}