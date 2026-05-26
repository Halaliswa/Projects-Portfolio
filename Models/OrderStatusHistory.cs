using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.Models
{
    public class OrderStatusHistory
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int OrderId { get; set; }

        [Required]
        public OrderStatus Status { get; set; }

        public string Note { get; set; }

        public string ChangedByUserId { get; set; }

        public DateTime ChangedAt { get; set; } = DateTime.Now;

        [ForeignKey("OrderId")]
        public virtual Order Order { get; set; } 

        [ForeignKey("ChangedByUserId")]
        public virtual ApplicationUser ChangedByUser { get; set; }
    }
}