using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScalaPharmacy.Models
{
    public enum RefillRequestStatus
    {
        Pending,
        Approved,
        Rejected,
        AddedToCart,
        Completed,
        Cancelled
    }

    public class RefillRequest
    {
        public int Id { get; set; }

        public string UserId { get; set; }

        public int ProductId { get; set; }

        public int? PrescriptionId { get; set; }

        public int RequestedQuantity { get; set; }

        public DateTime RequestedAt { get; set; }

        public RefillRequestStatus Status { get; set; }

        public string CustomerNote { get; set; }

        public string StaffNote { get; set; }

        public DateTime? ReviewedAt { get; set; }

        public string ReviewedByUserId { get; set; }

        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; }

        [ForeignKey("ProductId")]
        public virtual Product Product { get; set; }

        [ForeignKey("PrescriptionId")]
        public virtual Prescription Prescription { get; set; }
    }
}