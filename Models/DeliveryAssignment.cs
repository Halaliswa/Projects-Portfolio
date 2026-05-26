using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScalaPharmacy.Models
{
    public enum DeliveryStatus
    {
        Pending,
        Assigned,
        PickedUp,
        OutForDelivery,
        Delivered,
        Failed,
        Cancelled
    }

    public class DeliveryAssignment
    {
        [Key]
        public int Id { get; set; }

        [Required]
       
        public int OrderId { get; set; }

        [Required]
        public int DriverId { get; set; }

        public DateTime AssignedAt { get; set; }

        public DateTime? PickedUpAt { get; set; }

        public DateTime? OutForDeliveryAt { get; set; }

        public DateTime? DeliveredAt { get; set; }

        public DeliveryStatus Status { get; set; }

        [StringLength(500)]
        public string DeliveryNotes { get; set; }

        [StringLength(500)]
        public string FailureReason { get; set; }

        public decimal DeliveryFee { get; set; }

        public decimal DistanceKm { get; set; }

        public string SignatureUrl { get; set; }

        public string ProofOfDeliveryImage { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        [ForeignKey("OrderId")]
        public virtual Order Order { get; set; }

        [ForeignKey("DriverId")]
        public virtual Driver Driver { get; set; }

        public double? PickupLatitude { get; set; }
        public double? PickupLongitude { get; set; }

        public double? DeliveryLatitude { get; set; }
        public double? DeliveryLongitude { get; set; }

        public string ReceiverName { get; set; }
        public string ReceiverSignature { get; set; }

        [StringLength(20)]
        public string DeliveryCode { get; set; }
    }
}