using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.ViewModels
{
    public class MyPrescriptionsViewModel
    {
        public List<PrescriptionItem> Prescriptions { get; set; }
    }

    public class PrescriptionItem
    {
        public int Id { get; set; }
        public string PrescriptionNumber { get; set; }
        public string Status { get; set; }
        public DateTime UploadedAt { get; set; }
        public string FilePath { get; set; }
        public string RejectionReason { get; set; }
    }
}