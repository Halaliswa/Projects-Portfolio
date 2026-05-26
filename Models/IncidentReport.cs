// Models/IncidentReport.cs
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScalaPharmacy.Models
{
    public enum IncidentType
    {
        Accident,
        Theft,
        SafetyHazard,
        CustomerComplaint,
        EquipmentDamage,
        MedicationError,
        Other
    }

    public enum IncidentStatus
    {
        Reported,
        UnderReview,
        Resolved,
        Closed
    }



    public class IncidentReport
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ReportedBy { get; set; }

        [Required]
        public IncidentType IncidentType { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        public DateTime IncidentDateTime { get; set; }

        [Required]
        [StringLength(200)]
        public string Location { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        public string PeopleInvolved { get; set; } = string.Empty;
        public string Witnesses { get; set; } = string.Empty;

        public IncidentStatus Status { get; set; } = IncidentStatus.Reported;

        public string Resolution { get; set; } = string.Empty;
        public DateTime? ResolvedAt { get; set; }
        public int? ResolvedBy { get; set; }

        public string Attachments { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        
        // Navigation properties
        [ForeignKey("ReportedBy")]
        public virtual Employee Reporter { get; set; } = null;
    }
 
}