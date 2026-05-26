using System;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using ScalaPharmacy.Models;

namespace ScalaPharmacy.Controllers
{
    [Authorize]
    public class RefillRequestController : Controller
    {
        private readonly ApplicationDbContext _context = new ApplicationDbContext();

        public async Task<ActionResult> Create(int? productId)
        {
            var userId = User.Identity.GetUserId();

            if (!productId.HasValue)
            {
                var products = await _context.Products
                    .Where(p => p.IsActive && p.RequiresPrescription)
                    .OrderBy(p => p.Name)
                    .ToListAsync();

                ViewBag.Products = products;
                return View("SelectProduct");
            }

            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == productId.Value && p.IsActive && p.RequiresPrescription);

            if (product == null)
            {
                TempData["Error"] = "Refill requests are only available for active prescription products.";
                return RedirectToAction("Index", "Product");
            }

            var approvedPrescriptions = await _context.Prescriptions
                .Where(p => p.UserId == userId && p.Status == PrescriptionStatus.Approved)
                .OrderByDescending(p => p.UploadedAt)
                .ToListAsync();

            if (!approvedPrescriptions.Any())
            {
                TempData["Error"] = "You do not have an approved prescription yet.";
                return RedirectToAction("Upload", "Prescription");
            }

            ViewBag.Product = product;
            ViewBag.Prescriptions = new SelectList(approvedPrescriptions, "Id", "PrescriptionNumber");

            return View(new RefillRequest
            {
                ProductId = product.Id,
                RequestedQuantity = 1,
                RequestedAt = DateTime.Now,
                Status = RefillRequestStatus.Pending
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create(RefillRequest model)
        {
            var userId = User.Identity.GetUserId();

            if (model.RequestedQuantity <= 0)
            {
                TempData["Error"] = "Quantity must be greater than 0.";
                return RedirectToAction("Create", new { productId = model.ProductId });
            }

            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == model.ProductId && p.IsActive && p.RequiresPrescription);

            if (product == null)
            {
                TempData["Error"] = "Invalid prescription product.";
                return RedirectToAction("Index", "Product");
            }

            var validPrescription = await _context.Prescriptions
                .AnyAsync(p =>
                    p.Id == model.PrescriptionId &&
                    p.UserId == userId &&
                    p.Status == PrescriptionStatus.Approved);

            if (!validPrescription)
            {
                TempData["Error"] = "Please select one of your approved prescriptions.";
                return RedirectToAction("Create", new { productId = model.ProductId });
            }

            var existingPendingRequest = await _context.RefillRequests
                .AnyAsync(r =>
                    r.UserId == userId &&
                    r.ProductId == model.ProductId &&
                    r.PrescriptionId == model.PrescriptionId &&
                    r.Status == RefillRequestStatus.Pending);

            if (existingPendingRequest)
            {
                TempData["Error"] = "You already have a pending refill request for this medication.";
                return RedirectToAction("MyRequests");
            }

            model.UserId = userId;
            model.RequestedAt = DateTime.Now;
            model.Status = RefillRequestStatus.Pending;
            model.StaffNote = null;
            model.ReviewedAt = null;
            model.ReviewedByUserId = null;

            _context.RefillRequests.Add(model);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Refill request submitted successfully.";
            return RedirectToAction("MyRequests");
        }

        public async Task<ActionResult> MyRequests()
        {
            var userId = User.Identity.GetUserId();

            var requests = await _context.RefillRequests
                .Include(r => r.Product)
                .Include(r => r.Prescription)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.RequestedAt)
                .ToListAsync();

            return View(requests);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Cancel(int id)
        {
            var userId = User.Identity.GetUserId();

            var request = await _context.RefillRequests
                .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);

            if (request == null)
            {
                return HttpNotFound();
            }

            if (request.Status != RefillRequestStatus.Pending)
            {
                TempData["Error"] = "Only pending refill requests can be cancelled.";
                return RedirectToAction("MyRequests");
            }

            request.Status = RefillRequestStatus.Cancelled;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Refill request cancelled.";
            return RedirectToAction("MyRequests");
        }

        [Authorize(Roles = "Pharmacist,Admin,Manager")]
        public async Task<ActionResult> Manage()
        {
            var requests = await _context.RefillRequests
                .Include(r => r.User)
                .Include(r => r.Product)
                .Include(r => r.Prescription)
                .OrderByDescending(r => r.RequestedAt)
                .ToListAsync();

            return View(requests);
        }

        [HttpPost]
        [Authorize(Roles = "Pharmacist,Admin,Manager")]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Review(int id, bool approve, string staffNote)
        {
            var request = await _context.RefillRequests.FindAsync(id);

            if (request == null)
            {
                return HttpNotFound();
            }

            if (request.Status != RefillRequestStatus.Pending)
            {
                TempData["Error"] = "Only pending refill requests can be reviewed.";
                return RedirectToAction("Manage");
            }

            request.Status = approve ? RefillRequestStatus.Approved : RefillRequestStatus.Rejected;
            request.StaffNote = staffNote;
            request.ReviewedAt = DateTime.Now;
            request.ReviewedByUserId = User.Identity.GetUserId();

            await _context.SaveChangesAsync();

            TempData["Success"] = approve ? "Refill request approved." : "Refill request rejected.";
            return RedirectToAction("Manage");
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