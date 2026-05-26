using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.Models
{
    public class Prescription
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string PrescriptionNumber { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public string DoctorName { get; set; }
        public string PracticeNumber { get; set; }
        public string Notes { get; set; }
        public PrescriptionStatus Status { get; set; } = PrescriptionStatus.Pending;
        public string PharmacistId { get; set; }
        public string RejectionReason { get; set; }
        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ReviewedAt { get; set; }

        // Navigation properties
        public virtual ApplicationUser User { get; set; }
        public virtual ApplicationUser Pharmacist { get; set; }
        public virtual ICollection<OrderPrescription> OrderPrescriptions { get; set; } = new List<OrderPrescription>();
        public virtual ICollection<PrescriptionProduct> PrescriptionProducts { get; set; } = new List<PrescriptionProduct>();
    }

    public enum PrescriptionStatus
    {
        Pending,
        Approved,
        Rejected,
        Expired,
        Fulfilled
    }
}
