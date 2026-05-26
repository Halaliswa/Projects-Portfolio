using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.ViewModels
{
    public class AdminDashboardViewModel
    {
        // Summary Statistics
        public int TotalCustomers { get; set; }
        public int TotalOrders { get; set; }
        public int PendingPrescriptions { get; set; }
        public int PendingTickets { get; set; }
        public int TotalPharmacists { get; set; }
        // Financial
        public decimal TodayRevenue { get; set; }
        public decimal WeekRevenue { get; set; }
        public decimal MonthRevenue { get; set; }

        // Alerts
        public List<InventoryBatchViewModel> LowStockAlerts { get; set; }
        public List<InventoryBatchViewModel> ExpiryAlerts { get; set; }

        // Recent Activities
        public List<RecentOrder> RecentOrders { get; set; }
        public List<RecentTicket> RecentTickets { get; set; }
    }

    public class RecentOrder
    {
        public int OrderId { get; set; }
        public string OrderNumber { get; set; }
        public string CustomerName { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; }
        public DateTime OrderDate { get; set; }
    }

    public class RecentTicket
    {
        public int TicketId { get; set; }
        public string TicketNumber { get; set; }
        public string CustomerName { get; set; }
        public string Subject { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}