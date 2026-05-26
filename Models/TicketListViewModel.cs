using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.ViewModels
{
    public class TicketListViewModel
    {
        public List<TicketViewModel> Tickets { get; set; }
    }

    public class TicketViewModel
    {
        public int Id { get; set; }
        public string CustomerName { get; set; }
        public string TicketNumber { get; set; }
        public string Subject { get; set; }
        public string Message { get; set; }
        public string Type { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public int ResponseCount { get; set; }
    }
}