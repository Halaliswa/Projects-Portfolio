// ViewModels/Manage/AddStaffViewModel.cs
using System;
using System.ComponentModel.DataAnnotations;
using ScalaPharmacy.Models;

namespace ScalaPharmacy.ViewModels.Manage
{
    public class AddStaffViewModel
    {
        [Required]
        [EmailAddress]
        [Display(Name = "Email Address")]
        public string Email { get; set; }

        [Required]
        [Display(Name = "First Name")]
        [StringLength(50)]
        public string FirstName { get; set; }

        [Required]
        [Display(Name = "Last Name")]
        [StringLength(50)]
        public string LastName { get; set; }

        [Required]
        [Display(Name = "South African ID")]
        [RegularExpression(@"^\d{13}$", ErrorMessage = "South African ID must be 13 digits")]
        public string SouthAfricanID { get; set; }

        [Required]
        [Display(Name = "Phone Number")]
        [Phone]
        [StringLength(20)]
        public string PhoneNumber { get; set; }

        [Required]
        [Display(Name = "Date of Birth")]
        [DataType(DataType.Date)]
        public DateTime DateOfBirth { get; set; }

        [Required]
        [Display(Name = "Role")]
        public string Role { get; set; }

        [Required]
        [Display(Name = "Employment Type")]
        public EmploymentType EmploymentType { get; set; }

        [Required]
        [Display(Name = "Hire Date")]
        [DataType(DataType.Date)]
        public DateTime HireDate { get; set; } = DateTime.Now;

        [Display(Name = "Hourly Rate (R)")]
        [DataType(DataType.Currency)]
        public decimal HourlyRate { get; set; }

        [Display(Name = "Monthly Salary (R)")]
        [DataType(DataType.Currency)]
        public decimal MonthlySalary { get; set; }

        [Display(Name = "Emergency Contact Name")]
        [StringLength(100)]
        public string EmergencyContactName { get; set; }

        [Display(Name = "Emergency Contact Number")]
        [Phone]
        public string EmergencyContactNumber { get; set; }

        [Display(Name = "Bank Name")]
        [StringLength(50)]
        public string BankName { get; set; }

        [Display(Name = "Account Number")]
        [StringLength(50)]
        public string AccountNumber { get; set; }

        [Display(Name = "Branch Code")]
        [StringLength(20)]
        public string BranchCode { get; set; }

        [Display(Name = "Send Welcome Email")]
        public bool SendWelcomeEmail { get; set; } = true;
    }
}