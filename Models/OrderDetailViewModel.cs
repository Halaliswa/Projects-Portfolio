using ScalaPharmacy.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.ViewModels
{
    public class OrderDetailViewModel
    {
        public Order Order { get; set; }
        public List<OrderItem> OrderItems { get; set; }
        public List<OrderStatusHistory> StatusHistory { get; set; }
        public List<Prescription> Prescriptions { get; set; }
        public bool CanCancel { get; set; }
        public bool CanReorder { get; set; }
    }
}