using System.Data.Entity;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using ScalaPharmacy.Models;
using ScalaPharmacy.ViewModels;
using System.Web;

namespace ScalaPharmacy.Controllers
{
    public class ProductController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProductController()
        {
            _context = new ApplicationDbContext();
        }

        // =======================
        // PRODUCT LIST
        // =======================
        public ActionResult Index(string searchTerm, string category, int page = 1)
        {
            int pageSize = 12;

            var query = _context.Products
                .Include(p => p.Batches)
                .Where(p => p.IsActive);

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(p =>
                    p.Name.Contains(searchTerm) ||
                    p.GenericName.Contains(searchTerm) ||
                    p.Category.Contains(searchTerm));
            }

            if (!string.IsNullOrEmpty(category))
            {
                query = query.Where(p => p.Category == category);
            }

            var totalProducts = query.Count();
            var totalPages = (int)Math.Ceiling((double)totalProducts / pageSize);

            var products = query
                .OrderBy(p => p.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new ProductItem
                {
                    Id = p.Id,
                    Name = p.Name,
                    GenericName = p.GenericName,
                    Category = p.Category,
                    Description = p.Description,
                    Price = p.Price,
                    RequiresPrescription = p.RequiresPrescription,
                    DosageForm = p.DosageForm,
                    Strength = p.Strength,
                    ImageUrl = p.ImageUrl,

                    // ✅ NULL SAFE
                    AvailableQuantity = p.Batches
                        .Where(b => b.ExpiryDate > DateTime.Now)
                        .Select(b => (int?)b.Quantity - (int?)b.ReservedQuantity)
                        .DefaultIfEmpty(0)
                        .Sum() ?? 0
                })
                .ToList();

            ViewBag.Categories = _context.Products
                .Where(p => p.IsActive)
                .Select(p => p.Category)
                .Distinct()
                .ToList();

            ViewBag.CurrentCategory = category;
            ViewBag.SearchTerm = searchTerm;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;

            return View(products);
        }

        // =======================
        // PRODUCT DETAILS
        // =======================
        public ActionResult Details(int id)
        {
            var product = _context.Products
                .Include(p => p.Batches)
                .FirstOrDefault(p => p.Id == id);

            if (product == null)
                return HttpNotFound();

            var viewModel = new ProductDetailViewModel
            {
                Product = product,
                AvailableBatches = product.Batches
                    .Where(b => (b.Quantity - b.ReservedQuantity) > 0 && b.ExpiryDate > DateTime.Now)
                    .ToList(),

                TotalAvailableQuantity = product.Batches
                    .Where(b => b.ExpiryDate > DateTime.Now)
                    .Select(b => (int?)b.Quantity - (int?)b.ReservedQuantity)
                    .DefaultIfEmpty(0)
                    .Sum() ?? 0
            };

            if (User.Identity.IsAuthenticated && product.RequiresPrescription)
            {
                var userId = User.Identity.GetUserId();

                viewModel.CustomerHasRequiredPrescription = _context.Prescriptions
                    .Any(p => p.UserId == userId && p.Status == PrescriptionStatus.Approved);

                viewModel.CustomerApprovedPrescriptionIds = _context.Prescriptions
                    .Where(p => p.UserId == userId && p.Status == PrescriptionStatus.Approved)
                    .Select(p => p.Id)
                    .ToList();
            }

            return View(viewModel);
        }

        public ActionResult ByCategory(string category)
        {
            return RedirectToAction("Index", new { category });
        }

        // =======================
        // ADD PRODUCT
        // =======================
        [Authorize(Roles = "Pharmacist,Admin,Manager")]
        public ActionResult AddProduct()
        {
            return View(new Product());
        }

        [HttpPost]
        [Authorize(Roles = "Pharmacist,Admin,Manager")]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> AddProduct(Product product, HttpPostedFileBase ImageFile)
        {
            if (!ModelState.IsValid)
                return View(product);

            try
            {
                // IMAGE UPLOAD
                if (ImageFile != null && ImageFile.ContentLength > 0)
                {
                    var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                    var ext = System.IO.Path.GetExtension(ImageFile.FileName).ToLower();

                    if (!allowed.Contains(ext))
                    {
                        ModelState.AddModelError("", "Invalid image type");
                        return View(product);
                    }

                    var path = Server.MapPath("~/Uploads/Products");
                    if (!System.IO.Directory.Exists(path))
                        System.IO.Directory.CreateDirectory(path);

                    var fileName = Guid.NewGuid() + ext;
                    var filePath = System.IO.Path.Combine(path, fileName);

                    ImageFile.SaveAs(filePath);
                    product.ImageUrl = "/Uploads/Products/" + fileName;
                }
                else
                {
                    product.ImageUrl = "/Content/images/default-product.png";
                }

                product.CreatedAt = DateTime.Now;

                _context.Products.Add(product);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Product added. Now add stock.";

                // ✅ REDIRECT TO INVENTORY
                return RedirectToAction("AddBatch", new { productId = product.Id });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(product);
            }
        }

        // =======================
        // ADD INVENTORY (FIXED)
        // =======================
        [Authorize(Roles = "Pharmacist,Admin,Manager")]
        public ActionResult AddBatch(int? productId)
        {
            if (productId == null)
                return RedirectToAction("Index");

            var product = _context.Products.Find(productId);
            if (product == null)
                return HttpNotFound();

            ViewBag.ProductName = product.Name;

            return View(new InventoryBatch
            {
                ProductId = product.Id,
                ReceivedDate = DateTime.Now,   // ✅ FIX
                ExpiryDate = DateTime.Now.AddYears(1) // optional default
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddBatch(InventoryBatch batch)
        {
            // 🔥 FORCE SAFE DATES (CRITICAL)
            if (batch.ReceivedDate == DateTime.MinValue)
                batch.ReceivedDate = DateTime.Now;

            if (batch.ExpiryDate == DateTime.MinValue)
                batch.ExpiryDate = DateTime.Now.AddYears(1);

            if (ModelState.IsValid)
            {
                _context.InventoryBatches.Add(batch);
                _context.SaveChanges();

                TempData["Success"] = "Stock added successfully!";
                return RedirectToAction("Index");
            }

            var product = _context.Products.Find(batch.ProductId);
            ViewBag.ProductName = product?.Name;

            return View(batch);
        }

        // Add to ProductController.cs

        // GET: /Product/GetProducts
        public async Task<JsonResult> GetProducts()
        {
            var products = await _context.Products
                .Include(p => p.Batches)
                .Where(p => p.IsActive)
                .Select(p => new
                {
                    Id = p.Id,
                    Name = p.Name,
                    GenericName = p.GenericName,
                    Category = p.Category,
                    Price = p.Price,
                    Description = p.Description,
                    RequiresPrescription = p.RequiresPrescription,
                    DosageForm = p.DosageForm,
                    Strength = p.Strength,
                    ImageUrl = p.ImageUrl,
                    IsActive = p.IsActive,
                    Stock = p.Batches.Where(b => b.ExpiryDate > DateTime.Now).Sum(b => (int?)b.Quantity - b.ReservedQuantity) ?? 0
                })
                .OrderBy(p => p.Name)
                .ToListAsync();

            return Json(products, JsonRequestBehavior.AllowGet);
        }

        // =======================
        // EDIT PRODUCT
        // =======================
        [Authorize(Roles = "Pharmacist,Admin,Manager")]
        public async Task<ActionResult> EditProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return HttpNotFound();

            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> EditProduct(Product product)
        {
            var existing = await _context.Products.FindAsync(product.Id);
            if (existing == null) return HttpNotFound();

            existing.Name = product.Name;
            existing.Price = product.Price;
            existing.Category = product.Category;
            existing.Description = product.Description;
            existing.IsActive = product.IsActive;

            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        // =======================
        // DELETE
        // =======================
        [Authorize(Roles = "Pharmacist,Admin,Manager")]
        public async Task<ActionResult> DeleteProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return HttpNotFound();

            return View(product);
        }

        [HttpPost, ActionName("DeleteProduct")]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteProductConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return HttpNotFound();

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _context.Dispose();

            base.Dispose(disposing);
        }
    }
}