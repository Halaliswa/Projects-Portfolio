using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ScalaPharmacy.ViewModels
{
    public class AddPrescriptionProductViewModel
    {
        [Required]
        public string CustomerId { get; set; }

        [Required]
        public int? PrescriptionId { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Range(1, 1000)]
        public int Quantity { get; set; } = 1;

        public string PatientName { get; set; }
        public string PrescriptionNumber { get; set; }

        public List<PrescriptionProductSelectionItem> Products { get; set; } = new List<PrescriptionProductSelectionItem>();

    }

    public class PrescriptionProductSelectionItem
    {
        public int ProductId { get; set; }

        public string ProductName { get; set; } = string.Empty;
        public string GenericName { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public string DosageForm { get; set; } = string.Empty;
        public string Strength { get; set; } = string.Empty;

        public decimal UnitPrice { get; set; }
        public int AvailableStock { get; set; }

        public bool Selected { get; set; }

        [Range(1, 1000)]
        public int Quantity { get; set; } = 1;
    }
}