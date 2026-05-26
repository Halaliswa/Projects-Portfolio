using ScalaPharmacy.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.ViewModels
{
    public class CheckoutViewModel
    {
        public List<CartItemViewModel> Items { get; set; }
        public decimal SubTotal { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal Total { get; set; }

        [Required]
        [Display(Name = "Fulfillment Method")]
        public FulfillmentType FulfillmentType { get; set; }

        [Display(Name = "Delivery Address")]
        [StringLength(200)]
        public string DeliveryAddress { get; set; }

        [Display(Name = "City")]
        [StringLength(100)]
        public string DeliveryCity { get; set; }

        [Display(Name = "Postal Code")]
        [StringLength(10)]
        public string DeliveryPostalCode { get; set; }

        [Display(Name = "Pickup Time Slot")]
        public string PickupTimeSlot { get; set; }

        [Display(Name = "Discount Code")]
        [StringLength(50)]
        public string DiscountCode { get; set; }

        public List<Prescription> RequiredPrescriptions { get; set; }
        public List<int> SelectedPrescriptionIds { get; set; }
    }
}