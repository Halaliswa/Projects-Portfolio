using ScalaPharmacy.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.ViewModels
{
    public class TicketDetailViewModel
    {
        public SupportTicket Ticket { get; set; }
        public List<TicketResponse> Responses { get; set; }

        [Display(Name = "Your Response")]
        [DataType(DataType.MultilineText)]
        public string NewResponse { get; set; }

        public bool CanRespond { get; set; }
        public bool CanClose { get; set; }
    }
}