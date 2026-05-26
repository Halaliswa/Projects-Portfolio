using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.Models
{
    public class Product
    {
        public Product()
        {
            Batches = new HashSet<InventoryBatch>();
            OrderItems = new HashSet<OrderItem>();
            PrescriptionProducts = new HashSet<PrescriptionProduct>();
            RefillRequests = new HashSet<RefillRequest>();
        }

        public int Id { get; set; }

        public string Name { get; set; }

        public string GenericName { get; set; }

        public string Category { get; set; }

        public string Description { get; set; }

        public decimal Price { get; set; }

        public bool RequiresPrescription { get; set; }

        public string DosageForm { get; set; }

        public string Strength { get; set; }

        public bool IsActive { get; set; }

        public string ImageUrl { get; set; }

        public DateTime CreatedAt { get; set; }

        // Inventory
        public virtual ICollection<InventoryBatch> Batches { get; set; }

        // Orders
        public virtual ICollection<OrderItem> OrderItems { get; set; }

        // Prescription-linked products
        public virtual ICollection<PrescriptionProduct> PrescriptionProducts { get; set; }

        // Medication refill requests
        public virtual ICollection<RefillRequest> RefillRequests { get; set; }
    }
}