using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.Models
{
    public class TicketResponse
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int TicketId { get; set; }

        [Required]
        public string ResponderUserId { get; set; } = string.Empty;

        [Required]
        public string Message { get; set; } = string.Empty;

        public DateTime RespondedAt { get; set; } = DateTime.Now;

        [ForeignKey("TicketId")]
        public virtual SupportTicket Ticket { get; set; } 

        [ForeignKey("ResponderUserId")]
        public virtual ApplicationUser ResponderUser { get; set; }
    }
}