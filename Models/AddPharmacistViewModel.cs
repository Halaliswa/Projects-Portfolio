// ViewModels/Manage/AddPharmacistViewModel.cs
using System;
using System.ComponentModel.DataAnnotations;

namespace ScalaPharmacy.ViewModels.Manage
{
    public class AddPharmacistViewModel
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
        [Display(Name = "Emergency Contact Name")]
        [StringLength(100)]
        public string EmergencyContactName { get; set; }

        [Required]
        [Display(Name = "Emergency Contact Number")]
        [Phone]
        [StringLength(20)]
        public string EmergencyContactNumber { get; set; }

        [Required]
        [Display(Name = "Bank Name")]
        [StringLength(100)]
        public string BankName { get; set; }

        [Required]
        [Display(Name = "Account Number")]
        [StringLength(30)]
        public string AccountNumber { get; set; }

        [Required]
        [Display(Name = "Branch Code")]
        [StringLength(20)]
        public string BranchCode { get; set; }

        [Display(Name = "Send Welcome Email")]
        public bool SendWelcomeEmail { get; set; } = true;
    }
}