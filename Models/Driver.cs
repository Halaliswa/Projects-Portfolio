// Models/Driver.cs
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScalaPharmacy.Models
{
    public enum DriverStatus
    {
        Available,
        OnDelivery,
        Break,
        Offline
    }

    public class Driver
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int EmployeeId { get; set; }

        [Required]
        [StringLength(50)]
        public string LicenseNumber { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string VehicleNumber { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string VehicleType { get; set; } = string.Empty; // Car, Motorcycle, Van

        public DriverStatus Status { get; set; } = DriverStatus.Available;

        public bool IsActive { get; set; } = true;

        public decimal BaseDeliveryFee { get; set; } = 50;

        public decimal PerKmRate { get; set; } = 5;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation properties
        [ForeignKey("EmployeeId")]
        public virtual Employee Employee { get; set; } = null;

        public virtual ICollection<DeliveryAssignment> Deliveries { get; set; } = new List<DeliveryAssignment>();

        public double? CurrentLatitude { get; set; }
        public double? CurrentLongitude { get; set; }
        public DateTime? LastLocationUpdatedAt { get; set; }
        public bool IsOnline { get; set; }
    }
}