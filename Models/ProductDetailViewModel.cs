using ScalaPharmacy.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.ViewModels
{
    public class ProductDetailViewModel
    {
        public Product Product { get; set; }
        public List<InventoryBatch> AvailableBatches { get; set; }
        public int TotalAvailableQuantity { get; set; }
        public bool CustomerHasRequiredPrescription { get; set; }
        public List<int> CustomerApprovedPrescriptionIds { get; set; }
    }
}