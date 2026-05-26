// Controllers/PrescriptionController.cs
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using ScalaPharmacy.Models;
using ScalaPharmacy.ViewModels;

namespace ScalaPharmacy.Controllers
{
    [Authorize]
    public class PrescriptionController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PrescriptionController()
        {
            _context = new ApplicationDbContext();
        }

        // =========================
        // GET: /Prescription/Upload
        // =========================
        public ActionResult Upload()
        {
            return View();
        }

        // =========================
        // POST: /Prescription/Upload
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Upload(UploadPrescriptionViewModel model)
        {
            if (ModelState.IsValid)
            {
                var userId = User.Identity.GetUserId();

                if (model.PrescriptionFile != null && model.PrescriptionFile.ContentLength > 0)
                {
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".pdf" };
                    var fileExtension = Path.GetExtension(model.PrescriptionFile.FileName).ToLower();

                    if (!allowedExtensions.Contains(fileExtension))
                    {
                        ModelState.AddModelError("PrescriptionFile", "Invalid file type. Only JPG, PNG, and PDF files are allowed.");
                        return View(model);
                    }

                    if (model.PrescriptionFile.ContentLength > 5 * 1024 * 1024)
                    {
                        ModelState.AddModelError("PrescriptionFile", "File size must be less than 5MB.");
                        return View(model);
                    }

                    var uploadPath = Server.MapPath("~/Uploads/Prescriptions");
                    if (!Directory.Exists(uploadPath))
                    {
                        Directory.CreateDirectory(uploadPath);
                    }

                    var fileName = $"{Guid.NewGuid()}{fileExtension}";
                    var filePath = Path.Combine(uploadPath, fileName);

                    model.PrescriptionFile.SaveAs(filePath);

                    var prescription = new Prescription
                    {
                        UserId = userId,
                        PrescriptionNumber = GeneratePrescriptionNumber(),
                        FilePath = $"/Uploads/Prescriptions/{fileName}",
                        DoctorName = model.DoctorName,
                        PracticeNumber = model.PracticeNumber,
                        Notes = model.Notes,
                        Status = PrescriptionStatus.Pending,
                        UploadedAt = DateTime.Now
                    };

                    _context.Prescriptions.Add(prescription);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Prescription uploaded successfully. It will be reviewed by a pharmacist.";
                    return RedirectToAction("MyPrescriptions");
                }
            }

            return View(model);
        }

        // =========================
        // GET: /Prescription/MyPrescriptions
        // =========================
        public async Task<ActionResult> MyPrescriptions()
        {
            var userId = User.Identity.GetUserId();

            var prescriptions = await _context.Prescriptions
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.UploadedAt)
                .Select(p => new PrescriptionItem
                {
                    Id = p.Id,
                    PrescriptionNumber = p.PrescriptionNumber,
                    Status = p.Status.ToString(),
                    UploadedAt = p.UploadedAt,
                    FilePath = p.FilePath,
                    RejectionReason = p.RejectionReason
                })
                .ToListAsync();

            var viewModel = new MyPrescriptionsViewModel
            {
                Prescriptions = prescriptions
            };

            return View(viewModel);
        }

        // =========================
        // GET: /Prescription/Details/5
        // =========================
        public async Task<ActionResult> Details(int id)
        {
            var userId = User.Identity.GetUserId();
            var prescription = await _context.Prescriptions.FindAsync(id);

            if (prescription == null)
            {
                return HttpNotFound();
            }

            var isPharmacist = User.IsInRole("Pharmacist") || User.IsInRole("Admin") || User.IsInRole("Manager");
            if (prescription.UserId != userId && !isPharmacist)
            {
                return new HttpUnauthorizedResult();
            }

            return View(prescription);
        }

        // =========================
        // GET: /Prescription/Pending
        // =========================
        [Authorize(Roles = "Pharmacist,Admin,Manager")]
        public async Task<ActionResult> Pending()
        {
            var pendingPrescriptions = await _context.Prescriptions
                .Include(p => p.User)
                .Where(p => p.Status == PrescriptionStatus.Pending)
                .OrderBy(p => p.UploadedAt)
                .ToListAsync();

            return View(pendingPrescriptions);
        }

        // =========================
        // GET: /Prescription/Review/5
        // =========================
        [Authorize(Roles = "Pharmacist,Admin,Manager")]
        public async Task<ActionResult> Review(int id)
        {
            var prescription = await _context.Prescriptions
                .Include(p => p.User)
                .Include(p => p.User.Allergies)
                .Include(p => p.User.MedicalHistories)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (prescription == null)
            {
                return HttpNotFound();
            }

            var viewModel = new PrescriptionReviewViewModel
            {
                PrescriptionId = prescription.Id,
                PrescriptionNumber = prescription.PrescriptionNumber,
                FilePath = prescription.FilePath,
                PatientName = $"{prescription.User.FirstName} {prescription.User.LastName}",
                PatientEmail = prescription.User.Email,
                UploadedAt = prescription.UploadedAt,
                DoctorName = prescription.DoctorName,
                PracticeNumber = prescription.PracticeNumber,
                Notes = prescription.Notes,
                Allergies = prescription.User.Allergies.ToList(),
                MedicalHistories = prescription.User.MedicalHistories.ToList(),
                Approve = true
            };

            return View(viewModel);
        }

        // =========================
        // POST: /Prescription/Review/5
        // =========================
        [HttpPost]
        [Authorize(Roles = "Pharmacist,Admin,Manager")]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Review(PrescriptionReviewViewModel model)
        {
            var prescription = await _context.Prescriptions.FindAsync(model.PrescriptionId);

            if (prescription == null)
            {
                return HttpNotFound();
            }

            var pharmacistId = User.Identity.GetUserId();

            if (model.Approve)
            {
                prescription.Status = PrescriptionStatus.Approved;
                prescription.PharmacistId = pharmacistId;
                prescription.ReviewedAt = DateTime.Now;
                TempData["Success"] = "Prescription approved successfully.";
            }
            else
            {
                if (string.IsNullOrWhiteSpace(model.RejectionReason))
                {
                    ModelState.AddModelError("RejectionReason", "Rejection reason is required when rejecting a prescription.");

                    var prescriptionReloaded = await _context.Prescriptions
                        .Include(p => p.User)
                        .Include(p => p.User.Allergies)
                        .Include(p => p.User.MedicalHistories)
                        .FirstOrDefaultAsync(p => p.Id == model.PrescriptionId);

                    if (prescriptionReloaded != null)
                    {
                        model.PatientName = $"{prescriptionReloaded.User.FirstName} {prescriptionReloaded.User.LastName}";
                        model.PatientEmail = prescriptionReloaded.User.Email;
                        model.Allergies = prescriptionReloaded.User.Allergies.ToList();
                        model.MedicalHistories = prescriptionReloaded.User.MedicalHistories.ToList();
                    }

                    return View(model);
                }

                prescription.Status = PrescriptionStatus.Rejected;
                prescription.PharmacistId = pharmacistId;
                prescription.RejectionReason = model.RejectionReason;
                prescription.ReviewedAt = DateTime.Now;
                TempData["Success"] = "Prescription rejected.";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Pending");
        }

        // =========================
        // GET: /Prescription/AddPrescriptionProduct
        // GET: /Prescription/AddPrescriptionProduct
        [Authorize(Roles = "Pharmacist,Admin,Manager")]
        public async Task<ActionResult> AddPrescriptionProduct(int? prescriptionId)
        {
            // Get approved prescriptions for dropdown
            var approvedPrescriptions = await _context.Prescriptions
                .Include(p => p.User)
                .Where(p => p.Status == PrescriptionStatus.Approved)
                .OrderByDescending(p => p.UploadedAt)
                .Select(p => new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = p.PrescriptionNumber + " - " + p.User.FirstName + " " + p.User.LastName
                })
                .ToListAsync();

            ViewBag.Prescriptions = approvedPrescriptions;

            // Get prescription-only products with stock information
            var products = await _context.Products
                .Include(p => p.Batches)
                .Where(p => p.IsActive && p.RequiresPrescription)
                .Select(p => new PrescriptionProductSelectionItem
                {
                    ProductId = p.Id,
                    ProductName = p.Name ?? string.Empty,
                    GenericName = p.GenericName ?? string.Empty,
                    ImageUrl = p.ImageUrl ?? "/Content/images/default-product.png",
                    DosageForm = p.DosageForm ?? string.Empty,
                    Strength = p.Strength ?? string.Empty,
                    UnitPrice = p.Price,
                    AvailableStock = p.Batches.Where(b => b.ExpiryDate > DateTime.Now).Sum(b => (int?)b.Quantity - b.ReservedQuantity) ?? 0,
                    Selected = false,
                    Quantity = 1
                })
                .OrderBy(p => p.ProductName)
                .ToListAsync();

            var model = new AddPrescriptionProductViewModel
            {
                PrescriptionId = prescriptionId,
                Products = products,
                Quantity = 1
            };

            if (prescriptionId.HasValue)
            {
                var selectedPrescription = await _context.Prescriptions
                    .Include(p => p.User)
                    .FirstOrDefaultAsync(p => p.Id == prescriptionId.Value && p.Status == PrescriptionStatus.Approved);

                if (selectedPrescription != null)
                {
                    model.CustomerId = selectedPrescription.UserId;
                    model.PatientName = $"{selectedPrescription.User.FirstName} {selectedPrescription.User.LastName}";
                    model.PrescriptionNumber = selectedPrescription.PrescriptionNumber;
                }
            }

            return View(model);
        }

        // GET: /Prescription/GetApprovedPrescriptionDetails
        [HttpGet]
        [Authorize(Roles = "Pharmacist,Admin,Manager")]
        public async Task<JsonResult> GetApprovedPrescriptionDetails(int id)
        {
            var prescription = await _context.Prescriptions
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.Id == id && p.Status == PrescriptionStatus.Approved);

            if (prescription == null)
            {
                return Json(new { success = false, message = "Prescription not found" }, JsonRequestBehavior.AllowGet);
            }

            return Json(new
            {
                success = true,
                customerId = prescription.UserId,
                patientName = $"{prescription.User.FirstName} {prescription.User.LastName}",
                prescriptionNumber = prescription.PrescriptionNumber
            }, JsonRequestBehavior.AllowGet);
        }


        [HttpGet]
        [Authorize(Roles = "Pharmacist,Admin,Manager")]
        public async Task<JsonResult> GetAllApprovedPrescriptions()
        {
            var prescriptions = await _context.Prescriptions
                .Include(p => p.User)
                .Where(p => p.Status == PrescriptionStatus.Approved)
                .OrderByDescending(p => p.UploadedAt)
                .Select(p => new
                {
                    Id = p.Id,
                    PrescriptionNumber = p.PrescriptionNumber,
                    UserId = p.UserId,
                    PatientName = p.User.FirstName + " " + p.User.LastName
                })
                .ToListAsync();

            return Json(prescriptions, JsonRequestBehavior.AllowGet);
        }
        // =========================
        // POST: /Prescription/AddPrescriptionProduct
        // =========================
        [HttpPost]
        [Authorize(Roles = "Pharmacist,Admin,Manager")]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> AddPrescriptionProduct(AddPrescriptionProductViewModel model)
        {
            await PopulateAddPrescriptionProductModel(model);

            if (!model.PrescriptionId.HasValue || string.IsNullOrWhiteSpace(model.CustomerId))
            {
                ModelState.AddModelError("", "Please select an approved prescription.");
                return View(model);
            }

            var selectedProducts = model.Products
                .Where(p => p.Selected && p.Quantity > 0)
                .ToList();

            if (!selectedProducts.Any())
            {
                ModelState.AddModelError("", "Please select at least one product.");
                return View(model);
            }

            var prescription = await _context.Prescriptions
                .Include(p => p.User)
                .FirstOrDefaultAsync(p =>
                    p.Id == model.PrescriptionId &&
                    p.UserId == model.CustomerId &&
                    p.Status == PrescriptionStatus.Approved);

            if (prescription == null)
            {
                ModelState.AddModelError("", "Approved prescription not found for the selected customer.");
                return View(model);
            }

            var cart = GetCustomerScopedCart(model.CustomerId);
            var pharmacistId = User.Identity.GetUserId();

            foreach (var selected in selectedProducts)
            {
                var product = await _context.Products
                    .Include(p => p.Batches)
                    .FirstOrDefaultAsync(p => p.Id == selected.ProductId && p.IsActive);

                if (product == null || !product.RequiresPrescription)
                    continue;

                var availableBatch = product.Batches
                    .Where(b => b.ExpiryDate > DateTime.Now)
                    .OrderBy(b => b.ExpiryDate)
                    .FirstOrDefault(b => (b.Quantity - b.ReservedQuantity) >= selected.Quantity);

                if (availableBatch == null)
                {
                    ModelState.AddModelError("", $"Not enough stock for {selected.ProductName}.");
                    return View(model);
                }

                var existingItem = cart.Items.FirstOrDefault(i =>
                    i.ProductId == product.Id &&
                    i.InventoryBatchId == availableBatch.Id &&
                    i.PrescriptionId == prescription.Id &&
                    i.UserId == model.CustomerId);

                if (existingItem != null)
                {
                    var newQty = existingItem.Quantity + selected.Quantity;

                    if ((availableBatch.Quantity - availableBatch.ReservedQuantity) < newQty)
                    {
                        ModelState.AddModelError("", $"Insufficient stock for {selected.ProductName}.");
                        return View(model);
                    }

                    existingItem.Quantity = newQty;
                    existingItem.AddedByPharmacist = true;
                    existingItem.AddedByUserId = pharmacistId;
                    existingItem.AddedAt = DateTime.Now;
                }
                else
                {
                    cart.AddItem(new CartItem
                    {
                        Id = 0,
                        ProductId = product.Id,
                        ProductName = product.Name,
                        ImageUrl = product.ImageUrl ?? string.Empty,
                        DosageForm = product.DosageForm ?? string.Empty,
                        Strength = product.Strength ?? string.Empty,
                        UnitPrice = product.Price,
                        Quantity = selected.Quantity,
                        InventoryBatchId = availableBatch.Id,
                        RequiresPrescription = true,
                        PrescriptionId = prescription.Id,
                        UserId = model.CustomerId,
                        AddedByPharmacist = true,
                        AddedByUserId = pharmacistId,
                        CreatedAt = DateTime.Now,
                        AddedAt = DateTime.Now,
                        IsCheckedOut = false
                    });
                }
            }

            SaveCustomerScopedCart(model.CustomerId, cart);

            TempData["Success"] = "Selected prescription products were added to the customer cart successfully.";
            return RedirectToAction("Pending");
        }

        // =========================
        // GET: /Prescription/Download/5
        // =========================
        [Authorize]
        public async Task<ActionResult> Download(int id)
        {
            var userId = User.Identity.GetUserId();
            var prescription = await _context.Prescriptions.FindAsync(id);

            if (prescription == null)
            {
                return HttpNotFound();
            }

            var isPharmacist = User.IsInRole("Pharmacist") || User.IsInRole("Admin") || User.IsInRole("Manager");
            if (prescription.UserId != userId && !isPharmacist)
            {
                return new HttpUnauthorizedResult();
            }

            var filePath = Server.MapPath(prescription.FilePath);
            if (!System.IO.File.Exists(filePath))
            {
                return HttpNotFound();
            }

            var fileBytes = System.IO.File.ReadAllBytes(filePath);
            var fileName = Path.GetFileName(prescription.FilePath);

            return File(fileBytes, "application/octet-stream", $"Prescription_{prescription.PrescriptionNumber}{Path.GetExtension(fileName)}");
        }

        // =========================
        // GET: /Prescription/GetPendingPrescriptions
        // =========================
        [Authorize(Roles = "Pharmacist,Admin,Manager")]
        public async Task<JsonResult> GetPendingPrescriptions()
        {
            var prescriptions = await _context.Prescriptions
                .Include(p => p.User)
                .Where(p => p.Status == PrescriptionStatus.Pending)
                .OrderByDescending(p => p.UploadedAt)
                .Select(p => new
                {
                    Id = p.Id,
                    PrescriptionNumber = p.PrescriptionNumber,
                    PatientName = p.User.FirstName + " " + p.User.LastName,
                    UploadedAt = p.UploadedAt
                })
                .ToListAsync();

            return Json(prescriptions, JsonRequestBehavior.AllowGet);
        }

        // =========================
        // HELPERS
        // =========================
        private async Task PopulateAddPrescriptionProductDropdowns(AddPrescriptionProductViewModel model)
        {
            ViewBag.Prescriptions = await _context.Prescriptions
                .Include(p => p.User)
                .Where(p => p.Status == PrescriptionStatus.Approved)
                .OrderByDescending(p => p.UploadedAt)
                .Select(p => new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = p.PrescriptionNumber + " - " + p.User.FirstName + " " + p.User.LastName
                })
                .ToListAsync();

            var products = await _context.Products
                .Include(p => p.Batches)
                .Where(p => p.IsActive && p.RequiresPrescription)
                .OrderBy(p => p.Name)
                .ToListAsync();

            ViewBag.Products = products
                .Select(p => new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = p.Name + " (" + p.Batches
                        .Where(b => b.ExpiryDate > DateTime.Now)
                        .Sum(b => (int?)b.Quantity - b.ReservedQuantity).GetValueOrDefault() + " in stock)"
                })
                .ToList();

            if (!string.IsNullOrWhiteSpace(model.CustomerId))
            {
                var customer = await _context.Users.FirstOrDefaultAsync(u => u.Id == model.CustomerId);
                if (customer != null)
                {
                    model.PatientName = $"{customer.FirstName} {customer.LastName}";
                }
            }

            if (model.PrescriptionId.HasValue)
            {
                var prescription = await _context.Prescriptions
                    .FirstOrDefaultAsync(p => p.Id == model.PrescriptionId.Value);

                if (prescription != null)
                {
                    model.PrescriptionNumber = prescription.PrescriptionNumber;
                }
            }
        }

        private ShoppingCart GetCustomerScopedCart(string customerId)
        {
            var key = $"Cart_{customerId}";
            var cart = Session[key] as ShoppingCart;

            if (cart == null)
            {
                cart = new ShoppingCart();
                Session[key] = cart;
            }

            return cart;
        }

        private void SaveCustomerScopedCart(string customerId, ShoppingCart cart)
        {
            Session[$"Cart_{customerId}"] = cart;
        }

        private string GeneratePrescriptionNumber()
        {
            return $"RX-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}";
        }

        private async Task PopulateAddPrescriptionProductModel(AddPrescriptionProductViewModel model)
        {
            ViewBag.Prescriptions = await _context.Prescriptions
                .Include(p => p.User)
                .Where(p => p.Status == PrescriptionStatus.Approved)
                .OrderByDescending(p => p.UploadedAt)
                .Select(p => new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = p.PrescriptionNumber + " - " + p.User.FirstName + " " + p.User.LastName
                })
                .ToListAsync();

            var products = await _context.Products
                .Include(p => p.Batches)
                .Where(p => p.IsActive && p.RequiresPrescription)
                .OrderBy(p => p.Name)
                .ToListAsync();

            var existingSelections = (model.Products ?? new List<PrescriptionProductSelectionItem>())
                .ToDictionary(
                    p => p.ProductId,
                    p => p,
                    comparer: EqualityComparer<int>.Default
                );

            model.Products = products.Select(p =>
            {
                var stock = p.Batches
                    .Where(b => b.ExpiryDate > DateTime.Now)
                    .Sum(b => (int?)b.Quantity - b.ReservedQuantity) ?? 0;

                PrescriptionProductSelectionItem existing;
                var hasExisting = existingSelections.TryGetValue(p.Id, out existing);

                return new PrescriptionProductSelectionItem
                {
                    ProductId = p.Id,
                    ProductName = p.Name ?? string.Empty,
                    GenericName = p.GenericName ?? string.Empty,
                    ImageUrl = p.ImageUrl ?? string.Empty,
                    DosageForm = p.DosageForm ?? string.Empty,
                    Strength = p.Strength ?? string.Empty,
                    UnitPrice = p.Price,
                    AvailableStock = stock,
                    Selected = hasExisting && existing.Selected,
                    Quantity = hasExisting ? Math.Max(1, existing.Quantity) : 1
                };
            }).ToList();

            if (model.PrescriptionId.HasValue)
            {
                var prescription = await _context.Prescriptions
                    .Include(p => p.User)
                    .FirstOrDefaultAsync(p => p.Id == model.PrescriptionId.Value && p.Status == PrescriptionStatus.Approved);

                if (prescription != null)
                {
                    model.CustomerId = prescription.UserId;
                    model.PrescriptionNumber = prescription.PrescriptionNumber;
                    model.PatientName = $"{prescription.User.FirstName} {prescription.User.LastName}";
                }
            }
            else
            {
                model.CustomerId = model.CustomerId ?? string.Empty;
                model.PatientName = model.PatientName ?? string.Empty;
                model.PrescriptionNumber = model.PrescriptionNumber ?? string.Empty;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _context.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}