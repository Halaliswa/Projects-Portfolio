using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.Models
{
    public class CustomerMedicalHistory
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string Condition { get; set; } = string.Empty;
        public DateTime? DiagnosedDate { get; set; }
        public string Notes { get; set; }

        public virtual ApplicationUser User { get; set; } 
    }
}