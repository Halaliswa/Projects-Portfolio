using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.ViewModels
{
    public class OrderListViewModel
    {
        public List<OrderSummaryViewModel> Orders { get; set; }
    }

    public class OrderSummaryViewModel
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; }
        public DateTime OrderDate { get; set; }
        public string Status { get; set; }
        public decimal TotalAmount { get; set; }
        public string FulfillmentType { get; set; }
        public string CustomerName { get; set; }
        public string DriverName { get; set; }
        public int? DriverId { get; set; }
        public string DeliveryStatus { get; set; }
        public string TrackingNumber { get; set; }
    }
}