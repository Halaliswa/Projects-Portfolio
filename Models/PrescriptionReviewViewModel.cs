using ScalaPharmacy.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.ViewModels
{
    public class PrescriptionReviewViewModel
    {
        public int PrescriptionId { get; set; }
        public string PrescriptionNumber { get; set; }
        public string FilePath { get; set; }
        public string PatientName { get; set; }
        public string PatientEmail { get; set; }
        public DateTime UploadedAt { get; set; }
        public string DoctorName { get; set; }
        public string PracticeNumber { get; set; }
        public string Notes { get; set; }
        public List<CustomerAllergy> Allergies { get; set; }
        public List<CustomerMedicalHistory> MedicalHistories { get; set; }

        [Display(Name = "Approve Prescription")]
        public bool Approve { get; set; }

        [Display(Name = "Rejection Reason")]
        [DataType(DataType.MultilineText)]
        public string RejectionReason { get; set; }
    }
}