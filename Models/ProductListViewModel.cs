using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace ScalaPharmacy.ViewModels
{
    public class ProductListViewModel
    {
        public List<ProductItem> Products { get; set; }
        public string SearchTerm { get; set; }
        public string Category { get; set; }
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
    }

    public class ProductItem
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string GenericName { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public bool RequiresPrescription { get; set; }
        public string DosageForm { get; set; }
        public string Strength { get; set; }
        public string ImageUrl { get; set; }
        public int AvailableQuantity { get; set; }
    }
}