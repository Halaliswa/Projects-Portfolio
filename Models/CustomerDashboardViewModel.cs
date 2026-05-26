using ScalaPharmacy.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.ViewModels
{
    public class CustomerDashboardViewModel
    {
        public ApplicationUser User { get; set; }
        public List<Prescription> RecentPrescriptions { get; set; }
        public List<Order> RecentOrders { get; set; }
        public List<SupportTicket> RecentTickets { get; set; }
        public int ActivePrescriptionsCount { get; set; }
        public int PendingOrdersCount { get; set; }
        public int OpenTicketsCount { get; set; }
        public int RefillRequestsCount { get; set; }
        public List<RefillRequest> RecentRefillRequests { get; set; }
    }
}