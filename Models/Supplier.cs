using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ScalaPharmacy.Models
{
    public class Supplier
    {
        public int Id { get; set; }

        [Required]
        [StringLength(150)]
        public string SupplierName { get; set; }

        [StringLength(100)]
        public string ContactPerson { get; set; }

        [StringLength(20)]
        public string PhoneNumber { get; set; }

        [StringLength(150)]
        public string EmailAddress { get; set; }

        [StringLength(250)]
        public string Address { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedAt { get; set; }

        public virtual ICollection<StockOrder> StockOrders { get; set; }
    }
}