using System.Collections.Generic;
using System;

namespace ScalaPharmacy.ViewModels
{
    public class StockOrderViewModel
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; }
        public string SupplierName { get; set; }
        public string SupplierContact { get; set; }
        public DateTime OrderDate { get; set; }
        public string Status { get; set; }
        public List<StockOrderItemViewModel> Items { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class StockOrderItemViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Total { get; set; }
    }

    public class CreateStockOrderViewModel
    {
        public string SupplierName { get; set; }
        public string SupplierContact { get; set; }
        public List<StockOrderItemCreateViewModel> Items { get; set; }
    }

    public class StockOrderItemCreateViewModel
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }
}