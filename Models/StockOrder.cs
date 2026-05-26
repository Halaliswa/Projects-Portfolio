using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScalaPharmacy.Models
{
    public enum StockOrderStatus
    {
        Pending,
        Approved,
        Ordered,
        PartiallyReceived,
        Received,
        Cancelled
    }

    public class StockOrder
    {
        public int Id { get; set; }

        [Required]
        public string StockOrderNumber { get; set; }

        [Required]
        public int SupplierId { get; set; }

        public DateTime OrderDate { get; set; }

        public DateTime? ExpectedDeliveryDate { get; set; }

        public DateTime? ReceivedDate { get; set; }

        public StockOrderStatus Status { get; set; }

        public decimal TotalEstimatedCost { get; set; }

        public string Notes { get; set; }

        public string CreatedByUserId { get; set; }

        [ForeignKey("SupplierId")]
        public virtual Supplier Supplier { get; set; }

        public virtual ICollection<StockOrderItem> Items { get; set; }
    }

    public class StockOrderItem
    {
        public int Id { get; set; }

        public int StockOrderId { get; set; }

        public int ProductId { get; set; }

        public int QuantityOrdered { get; set; }

        public int QuantityReceived { get; set; }

        public decimal EstimatedUnitCost { get; set; }

        public decimal ActualUnitCost { get; set; }

        public string BatchNumber { get; set; }

        public System.DateTime? ExpiryDate { get; set; }

        [ForeignKey("StockOrderId")]
        public virtual StockOrder StockOrder { get; set; }

        [ForeignKey("ProductId")]
        public virtual Product Product { get; set; }
    }
}