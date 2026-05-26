using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.Models
{
    public class OrderPrescription
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int PrescriptionId { get; set; }

        // Navigation properties
        public virtual Order Order { get; set; } 
        public virtual Prescription Prescription { get; set; }
    }
}