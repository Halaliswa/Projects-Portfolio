using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.ViewModels
{
    public class InventoryListViewModel
    {
        public List<InventoryBatchViewModel> Batches { get; set; }
        public LowStockAlertViewModel LowStockAlerts { get; set; }
        public ExpiryAlertViewModel ExpiryAlerts { get; set; }
    }

    public class InventoryBatchViewModel
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string BatchNumber { get; set; }
        public DateTime ExpiryDate { get; set; }
        public int Quantity { get; set; }
        public int ReservedQuantity { get; set; }
        public int AvailableQuantity { get; set; }
        public int DaysToExpiry { get; set; }
        public bool IsExpired { get; set; }
        public bool IsLowStock { get; set; }
    }

    public class LowStockAlertViewModel
    {
        public List<InventoryBatchViewModel> LowStockItems { get; set; }
        public int TotalLowStockCount { get; set; }
    }

    public class ExpiryAlertViewModel
    {
        public List<InventoryBatchViewModel> ExpiringIn90Days { get; set; }
        public List<InventoryBatchViewModel> ExpiringIn60Days { get; set; }
        public List<InventoryBatchViewModel> ExpiringIn30Days { get; set; }
    }
}