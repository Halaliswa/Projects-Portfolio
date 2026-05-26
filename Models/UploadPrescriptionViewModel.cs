using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.ViewModels
{
    public class UploadPrescriptionViewModel
    {
        [Required]
        [Display(Name = "Prescription File")]
        public HttpPostedFileBase PrescriptionFile { get; set; }

        [Display(Name = "Doctor's Name")]
        [StringLength(100)]
        public string DoctorName { get; set; }

        [Display(Name = "Practice Number")]
        [StringLength(50)]
        public string PracticeNumber { get; set; }

        [Display(Name = "Additional Notes")]
        [DataType(DataType.MultilineText)]
        public string Notes { get; set; }
    }
}