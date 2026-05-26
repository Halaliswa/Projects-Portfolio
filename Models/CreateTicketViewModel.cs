using ScalaPharmacy.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.ViewModels
{
    public class CreateTicketViewModel
    {
        [Required]
        [Display(Name = "Subject")]
        [StringLength(200)]
        public string Subject { get; set; }

        [Required]
        [Display(Name = "Message")]
        [DataType(DataType.MultilineText)]
        public string Message { get; set; }

        [Required]
        [Display(Name = "Ticket Type")]
        public TicketType Type { get; set; }
    }
}