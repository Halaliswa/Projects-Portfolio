using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.Models
{
    public class ShoppingCart
    {
        public List<CartItem> Items { get; set; } = new List<CartItem>();

        // =========================
        // CALCULATIONS
        // =========================
        public decimal SubTotal => Items.Sum(i => i.TotalPrice);

        public decimal TaxAmount => SubTotal * 0.15m; // VAT (South Africa)

        public decimal Total => SubTotal + TaxAmount;

        // =========================
        // HELPERS
        // =========================

        public int TotalItemsCount => Items.Sum(i => i.Quantity);

        public bool HasPrescriptionItems => Items.Any(i => i.RequiresPrescription);

        public bool HasInvalidPrescriptionItems =>
            Items.Any(i =>
                i.RequiresPrescription &&
                (!i.AddedByPharmacist || !i.PrescriptionId.HasValue));

        // =========================
        // ADD ITEM
        // =========================
        public void AddItem(CartItem item)
        {
            var existing = Items.FirstOrDefault(i =>
                i.ProductId == item.ProductId &&
                i.InventoryBatchId == item.InventoryBatchId &&
                i.PrescriptionId == item.PrescriptionId);

            if (existing != null)
            {
                existing.Quantity += item.Quantity;
            }
            else
            {
                Items.Add(item);
            }
        }

        // =========================
        // REMOVE ITEM
        // =========================
        public void RemoveItem(int productId, int batchId, int? prescriptionId = null)
        {
            var item = Items.FirstOrDefault(i =>
                i.ProductId == productId &&
                i.InventoryBatchId == batchId &&
                i.PrescriptionId == prescriptionId);

            if (item != null)
            {
                Items.Remove(item);
            }
        }

        // =========================
        // UPDATE ITEM
        // =========================
        public void UpdateQuantity(int productId, int batchId, int quantity, int? prescriptionId = null)
        {
            var item = Items.FirstOrDefault(i =>
                i.ProductId == productId &&
                i.InventoryBatchId == batchId &&
                i.PrescriptionId == prescriptionId);

            if (item != null)
            {
                if (quantity <= 0)
                    Items.Remove(item);
                else
                    item.Quantity = quantity;
            }
        }

        // =========================
        // CLEAR CART
        // =========================
        public void Clear()
        {
            Items.Clear();
        }
    }
    public class CartItem
    {
        public int Id { get; set; }

        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public string DosageForm { get; set; } = string.Empty;
        public string Strength { get; set; } = string.Empty;

        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public int InventoryBatchId { get; set; }

        public bool RequiresPrescription { get; set; }
        public int? PrescriptionId { get; set; }

        public string UserId { get; set; } = string.Empty;

        public bool AddedByPharmacist { get; set; }
        public string AddedByUserId { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? AddedAt { get; set; }

        public bool IsCheckedOut { get; set; }

        public decimal TotalPrice => UnitPrice * Quantity;

        public virtual Product Product { get; set; }
        public virtual ApplicationUser User { get; set; }
        public virtual Prescription Prescription { get; set; }
    }
}