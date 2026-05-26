using System;
using System.Collections.Generic;

namespace ScalaPharmacy.Models
{
    public class Order
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; }
        public string UserId { get; set; }
        public DateTime OrderDate { get; set; }
        public OrderStatus Status { get; set; }
        public decimal SubTotal { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public string DiscountCode { get; set; }
        public decimal DiscountAmount { get; set; }
        public string PaymentMethod { get; set; }
        public string PaymentTransactionId { get; set; }
        public FulfillmentType FulfillmentType { get; set; }
        public string DeliveryAddress { get; set; }
        public string DeliveryCity { get; set; }
        public string DeliveryPostalCode { get; set; }
        public string PickupTimeSlot { get; set; }
        public DateTime? FulfilledDate { get; set; }
        public DateTime? DeliveredDate { get; set; }

        public string TrackingNumber { get; set; }
        public DateTime? EstimatedDeliveryDate { get; set; }
        public DateTime? ActualDeliveryDate { get; set; }

        public virtual ApplicationUser User { get; set; }

        public virtual ICollection<DeliveryAssignment> DeliveryAssignments { get; set; }
        public virtual ICollection<OrderItem> OrderItems { get; set; }
        public virtual ICollection<OrderPrescription> OrderPrescriptions { get; set; }
        public virtual ICollection<OrderStatusHistory> StatusHistories { get; set; }
    }

    public enum OrderStatus
    {
        Pending,
        Confirmed,
        Paid,
        Fulfilling,
        ReadyForPickup,
        Dispatched,
        Delivered,
        Cancelled,
        Refunded
    }

    public enum FulfillmentType
    {
        Pickup,
        Delivery
    }
}