using System;
using System.ComponentModel.DataAnnotations;

namespace ScalaPharmacy.ViewModels
{
    public class AddStockViewModel
    {
        [Required]
        public int ProductId { get; set; }

        [Display(Name = "Product Name")]
        public string ProductName { get; set; }

        [Required]
        [Display(Name = "Batch Number")]
        [StringLength(100)]
        public string BatchNumber { get; set; }

        [Required]
        [Display(Name = "Expiry Date")]
        [DataType(DataType.Date)]
        public DateTime ExpiryDate { get; set; }

        [Required]
        [Display(Name = "Quantity")]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than 0")]
        public int Quantity { get; set; }

        [Required]
        [Display(Name = "Purchase Price")]
        [DataType(DataType.Currency)]
        [Range(0.01, double.MaxValue, ErrorMessage = "Purchase price must be greater than 0")]
        public decimal PurchasePrice { get; set; }

        [Display(Name = "Received Date")]
        [DataType(DataType.Date)]
        public DateTime? ReceivedDate { get; set; }
    }
}