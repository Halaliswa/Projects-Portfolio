using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.Models
{
    public class InventoryBatch
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string BatchNumber { get; set; } = string.Empty;
        public DateTime ExpiryDate { get; set; }= DateTime.Now.AddYears(1);
        public int Quantity { get; set; }
        public int ReservedQuantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public DateTime ReceivedDate { get; set; }

        // Navigation property
        public virtual Product Product { get; set; }
    }
}