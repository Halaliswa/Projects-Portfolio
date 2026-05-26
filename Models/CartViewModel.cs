using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.ViewModels
{
    public class CartViewModel
    {
        public List<CartItemViewModel> Items { get; set; }
        public decimal SubTotal { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal Total { get; set; }
    }

    public class CartItemViewModel
    {
        public int ProductId { get; set; }

        public string ImageUrl { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string DosageForm { get; set; } = string.Empty;
        public string Strength { get; set; } = string.Empty;

        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public int InventoryBatchId { get; set; }

        public bool RequiresPrescription { get; set; }
        public int? PrescriptionId { get; set; }
        public bool AddedByPharmacist { get; set; }
        public string AddedByUserId { get; set; } = string.Empty;
        public DateTime? AddedAt { get; set; }
        public decimal TotalPrice { get; set; }
    }
}