using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.ViewModels
{
    public class InventoryReportViewModel
    {
        public int TotalProducts { get; set; }
        public int TotalStockUnits { get; set; }
        public decimal TotalInventoryValue { get; set; }
        public int LowStockCount { get; set; }
        public int ExpiringWithin30Days { get; set; }
        public int ExpiredCount { get; set; }
        public List<InventoryItemReport> InventoryItems { get; set; }
    }

    public class InventoryItemReport
    {
        public string ProductName { get; set; }
        public string BatchNumber { get; set; }
        public int Quantity { get; set; }
        public DateTime ExpiryDate { get; set; }
        public int DaysToExpiry { get; set; }
        public decimal PurchasePrice { get; set; }
        public decimal TotalValue { get; set; }
    }
}