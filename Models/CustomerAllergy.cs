using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.Models
{
    public class CustomerAllergy
    {
        public int Id { get; set; }
        public string UserId { get; set; } 
        public string AllergyName { get; set; } 
        public string Severity { get; set; } // Mild, Moderate, Severe
        public string Reaction { get; set; }
        public DateTime RecordedDate { get; set; } = DateTime.UtcNow;

        // Navigation property
        public virtual ApplicationUser User { get; set; }
    }
}