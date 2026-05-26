using System;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using ScalaPharmacy.Models;
using ScalaPharmacy.ViewModels;


namespace ScalaPharmacy.Controllers
{
   
    public class InventoryController : Controller
    {
        private readonly ApplicationDbContext _context;

        public InventoryController()
        {
            _context = new ApplicationDbContext();
        }

        // GET: /Inventory/Index
        public async Task<ActionResult> Index(string searchTerm, int page = 1)
        {
            int pageSize = 20;

            var query = _context.InventoryBatches
                .Include(b => b.Product)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(b => b.Product.Name.Contains(searchTerm) ||
                                        b.Product.GenericName.Contains(searchTerm) ||
                                        b.BatchNumber.Contains(searchTerm));
            }

            var totalBatches = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalBatches / pageSize);

            // Fix: Execute query first, then calculate in memory to avoid EF translation issues
            var batchesRaw = await query
                .OrderByDescending(b => b.ExpiryDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var batches = batchesRaw.Select(b => new InventoryBatchViewModel
            {
                Id = b.Id,
                ProductId = b.ProductId,
                ProductName = b.Product.Name,
                BatchNumber = b.BatchNumber,
                ExpiryDate = b.ExpiryDate,
                Quantity = b.Quantity,
                ReservedQuantity = b.ReservedQuantity,
                AvailableQuantity = b.Quantity - b.ReservedQuantity,
                DaysToExpiry = (int)(b.ExpiryDate - DateTime.Now).TotalDays,
                IsExpired = b.ExpiryDate < DateTime.Now,
                IsLowStock = (b.Quantity - b.ReservedQuantity) < 10
            }).ToList();

            // Get alerts with safe calculations
            var lowStockAlertsRaw = await _context.InventoryBatches
                .Include(b => b.Product)
                .ToListAsync();

            var lowStockAlerts = lowStockAlertsRaw
                .Where(b => (b.Quantity - b.ReservedQuantity) < 10 && b.ExpiryDate > DateTime.Now)
                .Select(b => new InventoryBatchViewModel
                {
                    Id = b.Id,
                    ProductId = b.ProductId,
                    ProductName = b.Product.Name,
                    BatchNumber = b.BatchNumber,
                    ExpiryDate = b.ExpiryDate,
                    Quantity = b.Quantity,
                    ReservedQuantity = b.ReservedQuantity,
                    AvailableQuantity = b.Quantity - b.ReservedQuantity,
                    DaysToExpiry = (int)(b.ExpiryDate - DateTime.Now).TotalDays,
                    IsExpired = b.ExpiryDate < DateTime.Now,
                    IsLowStock = (b.Quantity - b.ReservedQuantity) < 10
                })
                .Take(5)
                .ToList();

            var expiringIn30DaysRaw = await _context.InventoryBatches
                .Include(b => b.Product)
                .ToListAsync();

            var expiringIn30Days = expiringIn30DaysRaw
                .Where(b => b.ExpiryDate > DateTime.Now && b.ExpiryDate <= DateTime.Now.AddDays(30))
                .Select(b => new InventoryBatchViewModel
                {
                    Id = b.Id,
                    ProductId = b.ProductId,
                    ProductName = b.Product.Name,
                    BatchNumber = b.BatchNumber,
                    ExpiryDate = b.ExpiryDate,
                    Quantity = b.Quantity,
                    ReservedQuantity = b.ReservedQuantity,
                    AvailableQuantity = b.Quantity - b.ReservedQuantity,
                    DaysToExpiry = (int)(b.ExpiryDate - DateTime.Now).TotalDays,
                    IsExpired = false,
                    IsLowStock = false
                })
                .Take(5)
                .ToList();

            var viewModel = new InventoryListViewModel
            {
                Batches = batches,
                LowStockAlerts = new LowStockAlertViewModel
                {
                    LowStockItems = lowStockAlerts,
                    TotalLowStockCount = lowStockAlertsRaw.Count(b => (b.Quantity - b.ReservedQuantity) < 10 && b.ExpiryDate > DateTime.Now)
                },
                ExpiryAlerts = new ExpiryAlertViewModel
                {
                    ExpiringIn30Days = expiringIn30Days,
                    ExpiringIn60Days = new System.Collections.Generic.List<InventoryBatchViewModel>(),
                    ExpiringIn90Days = new System.Collections.Generic.List<InventoryBatchViewModel>()
                }
            };

            ViewBag.SearchTerm = searchTerm;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;

            return View(viewModel);
        }



        // GET: /Inventory/AddStock
        public async Task<ActionResult> AddStock(int? productId)
        {
            var viewModel = new AddStockViewModel();

            if (productId.HasValue)
            {
                var product = await _context.Products.FindAsync(productId.Value);
                if (product != null)
                {
                    viewModel.ProductId = product.Id;
                    viewModel.ProductName = product.Name;
                }
            }

            // Get products for dropdown
            ViewBag.Products = new SelectList(_context.Products.Where(p => p.IsActive), "Id", "Name", productId);

            return View(viewModel);
        }

        // POST: /Inventory/AddStock
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> AddStock(AddStockViewModel model)
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors);
            if (!ModelState.IsValid)
            {
                ViewBag.Products = new SelectList(
                    _context.Products.Where(p => p.IsActive),
                    "Id",
                    "Name",
                    model.ProductId
                );

                return View(model);
            }

            var receivedDate = model.ReceivedDate ?? DateTime.Now;

            var existingBatch = await _context.InventoryBatches
                .FirstOrDefaultAsync(b => b.ProductId == model.ProductId && b.BatchNumber == model.BatchNumber);

            if (existingBatch != null)
            {
                existingBatch.Quantity += model.Quantity;
                existingBatch.PurchasePrice = model.PurchasePrice;
                existingBatch.ExpiryDate = model.ExpiryDate;
                existingBatch.ReceivedDate = receivedDate;

                TempData["Success"] = $"Added {model.Quantity} units to existing batch {model.BatchNumber}.";
            }
            else
            {
                var batch = new InventoryBatch
                {
                    ProductId = model.ProductId,
                    BatchNumber = model.BatchNumber,
                    ExpiryDate = model.ExpiryDate,
                    Quantity = model.Quantity,
                    ReservedQuantity = 0,
                    PurchasePrice = model.PurchasePrice,
                    ReceivedDate = receivedDate
                };

                _context.InventoryBatches.Add(batch);
                TempData["Success"] = $"New batch {model.BatchNumber} added successfully.";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        // GET: /Inventory/AdjustStock/5
        public async Task<ActionResult> AdjustStock(int id)
        {
            var batch = await _context.InventoryBatches
                .Include(b => b.Product)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (batch == null)
            {
                return HttpNotFound();
            }

            return View(batch);
        }

        // POST: /Inventory/AdjustStock/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> AdjustStock(int id, int quantityAdjustment, string reason)
        {
            var batch = await _context.InventoryBatches.FindAsync(id);

            if (batch == null)
            {
                return HttpNotFound();
            }

            if (quantityAdjustment < 0 && Math.Abs(quantityAdjustment) > batch.Quantity)
            {
                TempData["Error"] = "Cannot remove more stock than available.";
                return RedirectToAction("AdjustStock", new { id = id });
            }

            batch.Quantity += quantityAdjustment;

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Stock adjusted by {quantityAdjustment}. Reason: {reason}";

            return RedirectToAction("Index");
        }

        // GET: /Inventory/Alerts
        public async Task<ActionResult> Alerts()
        {
            var allBatches = await _context.InventoryBatches
                .Include(b => b.Product)
                .ToListAsync();

            var lowStockAlerts = allBatches
                .Where(b => (b.Quantity - b.ReservedQuantity) < 10 && b.ExpiryDate > DateTime.Now)
                .Select(b => new InventoryBatchViewModel
                {
                    Id = b.Id,
                    ProductId = b.ProductId,
                    ProductName = b.Product.Name,
                    BatchNumber = b.BatchNumber,
                    ExpiryDate = b.ExpiryDate,
                    Quantity = b.Quantity,
                    ReservedQuantity = b.ReservedQuantity,
                    AvailableQuantity = b.Quantity - b.ReservedQuantity,
                    DaysToExpiry = (int)(b.ExpiryDate - DateTime.Now).TotalDays,
                    IsExpired = false,
                    IsLowStock = true
                })
                .ToList();

            var expiringIn30Days = allBatches
                .Where(b => b.ExpiryDate > DateTime.Now && b.ExpiryDate <= DateTime.Now.AddDays(30))
                .Select(b => new InventoryBatchViewModel
                {
                    Id = b.Id,
                    ProductId = b.ProductId,
                    ProductName = b.Product.Name,
                    BatchNumber = b.BatchNumber,
                    ExpiryDate = b.ExpiryDate,
                    Quantity = b.Quantity,
                    ReservedQuantity = b.ReservedQuantity,
                    AvailableQuantity = b.Quantity - b.ReservedQuantity,
                    DaysToExpiry = (int)(b.ExpiryDate - DateTime.Now).TotalDays,
                    IsExpired = false,
                    IsLowStock = false
                })
                .ToList();

            var expiringIn60Days = allBatches
                .Where(b => b.ExpiryDate > DateTime.Now.AddDays(30) && b.ExpiryDate <= DateTime.Now.AddDays(60))
                .Select(b => new InventoryBatchViewModel
                {
                    Id = b.Id,
                    ProductId = b.ProductId,
                    ProductName = b.Product.Name,
                    BatchNumber = b.BatchNumber,
                    ExpiryDate = b.ExpiryDate,
                    Quantity = b.Quantity,
                    ReservedQuantity = b.ReservedQuantity,
                    AvailableQuantity = b.Quantity - b.ReservedQuantity,
                    DaysToExpiry = (int)(b.ExpiryDate - DateTime.Now).TotalDays,
                    IsExpired = false,
                    IsLowStock = false
                })
                .ToList();

            var expiringIn90Days = allBatches
                .Where(b => b.ExpiryDate > DateTime.Now.AddDays(60) && b.ExpiryDate <= DateTime.Now.AddDays(90))
                .Select(b => new InventoryBatchViewModel
                {
                    Id = b.Id,
                    ProductId = b.ProductId,
                    ProductName = b.Product.Name,
                    BatchNumber = b.BatchNumber,
                    ExpiryDate = b.ExpiryDate,
                    Quantity = b.Quantity,
                    ReservedQuantity = b.ReservedQuantity,
                    AvailableQuantity = b.Quantity - b.ReservedQuantity,
                    DaysToExpiry = (int)(b.ExpiryDate - DateTime.Now).TotalDays,
                    IsExpired = false,
                    IsLowStock = false
                })
                .ToList();

            var viewModel = new InventoryListViewModel
            {
                LowStockAlerts = new LowStockAlertViewModel
                {
                    LowStockItems = lowStockAlerts,
                    TotalLowStockCount = lowStockAlerts.Count
                },
                ExpiryAlerts = new ExpiryAlertViewModel
                {
                    ExpiringIn30Days = expiringIn30Days,
                    ExpiringIn60Days = expiringIn60Days,
                    ExpiringIn90Days = expiringIn90Days
                }
            };

            return View(viewModel);
        }

        // GET: /Inventory/Expired
        public async Task<ActionResult> Expired()
        {
            var allBatches = await _context.InventoryBatches
                .Include(b => b.Product)
                .ToListAsync();

            var expiredBatches = allBatches
                .Where(b => b.ExpiryDate < DateTime.Now)
                .Select(b => new InventoryBatchViewModel
                {
                    Id = b.Id,
                    ProductId = b.ProductId,
                    ProductName = b.Product.Name,
                    BatchNumber = b.BatchNumber,
                    ExpiryDate = b.ExpiryDate,
                    Quantity = b.Quantity,
                    ReservedQuantity = b.ReservedQuantity,
                    AvailableQuantity = b.Quantity - b.ReservedQuantity,
                    DaysToExpiry = (int)(b.ExpiryDate - DateTime.Now).TotalDays,
                    IsExpired = true,
                    IsLowStock = false
                })
                .ToList();

            return View(expiredBatches);
        }

        // POST: /Inventory/DisposeExpired/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DisposeExpired(int id)
        {
            var batch = await _context.InventoryBatches.FindAsync(id);

            if (batch == null)
            {
                return HttpNotFound();
            }

            if (batch.ExpiryDate >= DateTime.Now)
            {
                TempData["Error"] = "Cannot dispose non-expired stock.";
                return RedirectToAction("Expired");
            }

            _context.InventoryBatches.Remove(batch);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Expired batch {batch.BatchNumber} disposed successfully.";

            return RedirectToAction("Expired");
        }

        // GET: /Inventory/GetLowStockAlerts (AJAX)
        public async Task<JsonResult> GetLowStockAlerts()
        {
            var allBatches = await _context.InventoryBatches
                .Include(b => b.Product)
                .ToListAsync();

            var lowStock = allBatches
                .Where(b => (b.Quantity - b.ReservedQuantity) < 10 && b.ExpiryDate > DateTime.Now)
                .Select(b => new
                {
                    ProductName = b.Product.Name,
                    BatchNumber = b.BatchNumber,
                    AvailableQuantity = b.Quantity - b.ReservedQuantity,
                    ExpiryDate = b.ExpiryDate
                })
                .Take(10)
                .ToList();

            return Json(lowStock, JsonRequestBehavior.AllowGet);
        }

        // GET: /Inventory/GetExpiryAlerts (AJAX)
        public async Task<JsonResult> GetExpiryAlerts()
        {
            var allBatches = await _context.InventoryBatches
                .Include(b => b.Product)
                .ToListAsync();

            var expiring = allBatches
                .Where(b => b.ExpiryDate > DateTime.Now && b.ExpiryDate <= DateTime.Now.AddDays(30))
                .Select(b => new
                {
                    ProductName = b.Product.Name,
                    BatchNumber = b.BatchNumber,
                    DaysToExpiry = (int)(b.ExpiryDate - DateTime.Now).TotalDays,
                    ExpiryDate = b.ExpiryDate
                })
                .OrderBy(b => b.DaysToExpiry)
                .Take(10)
                .ToList();

            return Json(expiring, JsonRequestBehavior.AllowGet);
        }

        // GET: /Inventory/PlaceStockOrder
        public ActionResult PlaceStockOrder()
        {
            ViewBag.Products = new SelectList(
                _context.Products
                    .Where(p => p.IsActive),
                "Id",
                "Name"
            );

            ViewBag.Suppliers = new SelectList(
                _context.Suppliers
                    .Where(s => s.IsActive),
                "Id",
                "SupplierName"
            );

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> PlaceStockOrder(
    int supplierId,
    int productId,
    int quantity,
    decimal estimatedCost,
    DateTime? expectedDeliveryDate,
    string notes)
        {
            if (quantity <= 0)
            {
                TempData["Error"] = "Quantity must be greater than zero.";
                return RedirectToAction("PlaceStockOrder");
            }

            var product = await _context.Products.FindAsync(productId);

            if (product == null)
            {
                TempData["Error"] = "Product not found.";
                return RedirectToAction("PlaceStockOrder");
            }

            var stockOrder = new StockOrder
            {
                SupplierId = supplierId,
                StockOrderNumber = "SO-" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                OrderDate = DateTime.Now,
                ExpectedDeliveryDate = expectedDeliveryDate,
                Status = StockOrderStatus.Pending,
                TotalEstimatedCost = estimatedCost * quantity,
                Notes = notes,
                CreatedByUserId = User.Identity.GetUserId()
            };

            _context.StockOrders.Add(stockOrder);

            await _context.SaveChangesAsync();

            var item = new StockOrderItem
            {
                StockOrderId = stockOrder.Id,
                ProductId = productId,
                QuantityOrdered = quantity,
                QuantityReceived = 0,
                EstimatedUnitCost = estimatedCost
            };

            _context.StockOrderItems.Add(item);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Stock order placed successfully.";

            return RedirectToAction("StockOrders");
        }

        // GET: /Inventory/StockOrders
        public async Task<ActionResult> StockOrders()
        {
            var orders = await _context.StockOrders
                .Include(s => s.Supplier)
                .Include(s => s.Items.Select(i => i.Product))
                .OrderByDescending(s => s.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        // GET: /Inventory/ReceiveStock/5
        public async Task<ActionResult> ReceiveStock(int id)
        {
            var order = await _context.StockOrders
                .Include(s => s.Supplier)
                .Include(s => s.Items.Select(i => i.Product))
                .FirstOrDefaultAsync(s => s.Id == id);

            if (order == null)
                return HttpNotFound();

            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ReceiveStock(
    int stockOrderId,
    int stockOrderItemId,
    string batchNumber,
    DateTime expiryDate,
    int quantityReceived,
    decimal purchasePrice)
        {
            var item = await _context.StockOrderItems
                .Include(i => i.Product)
                .Include(i => i.StockOrder)
                .FirstOrDefaultAsync(i => i.Id == stockOrderItemId);

            if (item == null)
                return HttpNotFound();

            var existingBatch = await _context.InventoryBatches
                .FirstOrDefaultAsync(b =>
                    b.ProductId == item.ProductId &&
                    b.BatchNumber == batchNumber);

            if (existingBatch != null)
            {
                existingBatch.Quantity += quantityReceived;
                existingBatch.PurchasePrice = purchasePrice;
                existingBatch.ExpiryDate = expiryDate;
                existingBatch.ReceivedDate = DateTime.Now;
            }
            else
            {
                var batch = new InventoryBatch
                {
                    ProductId = item.ProductId,
                    BatchNumber = batchNumber,
                    Quantity = quantityReceived,
                    ReservedQuantity = 0,
                    PurchasePrice = purchasePrice,
                    ExpiryDate = expiryDate,
                    ReceivedDate = DateTime.Now
                };

                _context.InventoryBatches.Add(batch);
            }

            item.QuantityReceived += quantityReceived;

            item.ActualUnitCost = purchasePrice;

            item.BatchNumber = batchNumber;

            item.ExpiryDate = expiryDate;

            var stockOrder = item.StockOrder;

            bool allReceived = await _context.StockOrderItems
                .Where(i => i.StockOrderId == stockOrder.Id)
                .AllAsync(i => i.QuantityReceived >= i.QuantityOrdered);

            stockOrder.Status = allReceived
                ? StockOrderStatus.Received
                : StockOrderStatus.PartiallyReceived;

            stockOrder.ReceivedDate = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Stock received and added to inventory.";

            return RedirectToAction("StockOrders");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> RequestRefill(
    int productId,
    int requestedQuantity,
    string customerNote)
        {
            var userId = User.Identity.GetUserId();

            var refill = new RefillRequest
            {
                UserId = userId,
                ProductId = productId,
                RequestedQuantity = requestedQuantity,
                RequestedAt = DateTime.Now,
                Status = RefillRequestStatus.Pending,
                CustomerNote = customerNote
            };

            _context.RefillRequests.Add(refill);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Refill request submitted successfully.";

            return RedirectToAction("MyRefillRequests");
        }

        [Authorize]
        public async Task<ActionResult> MyRefillRequests()
        {
            var userId = User.Identity.GetUserId();

            var requests = await _context.RefillRequests
                .Include(r => r.Product)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.RequestedAt)
                .ToListAsync();

            return View("~/Views/Inventory/MyRefillRequests.cshtml", requests);
        }

        public async Task<ActionResult> RefillRequests()
        {
            var requests = await _context.RefillRequests
                .Include(r => r.Product)
                .Include(r => r.User)
                .OrderByDescending(r => r.RequestedAt)
                .ToListAsync();

            return View(requests);
        }

        [HttpPost]
        public async Task<ActionResult> ApproveRefill(int id)
        {
            var refill = await _context.RefillRequests.FindAsync(id);

            if (refill == null)
                return HttpNotFound();

            refill.Status = RefillRequestStatus.Approved;

            refill.ReviewedAt = DateTime.Now;

            refill.ReviewedByUserId = User.Identity.GetUserId();

            await _context.SaveChangesAsync();

            TempData["Success"] = "Refill approved.";

            return RedirectToAction("RefillRequests");
        }

        [HttpPost]
        public async Task<ActionResult> RejectRefill(int id, string reason)
        {
            var refill = await _context.RefillRequests.FindAsync(id);

            if (refill == null)
                return HttpNotFound();

            refill.Status = RefillRequestStatus.Rejected;

            refill.StaffNote = reason;

            refill.ReviewedAt = DateTime.Now;

            refill.ReviewedByUserId = User.Identity.GetUserId();

            await _context.SaveChangesAsync();

            TempData["Success"] = "Refill rejected.";

            return RedirectToAction("RefillRequests");
        }

        // GET: /Inventory/AddSupplier
      

        // GET: /Inventory/Suppliers
        public async Task<ActionResult> Suppliers()
        {
            var suppliers = await _context.Suppliers
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            return View(suppliers);
        }

        // GET: /Inventory/AddSupplier
        public ActionResult AddSupplier()
        {
            return View(new Supplier
            {
                IsActive = true,
                CreatedAt = DateTime.Now
            });
        }

        // POST: /Inventory/AddSupplier
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> AddSupplier(Supplier supplier)
        {
            ModelState.Remove("StockOrders");

            if (!ModelState.IsValid)
            {
                return View(supplier);
            }

            supplier.IsActive = true;
            supplier.CreatedAt = DateTime.Now;

            _context.Suppliers.Add(supplier);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Supplier added successfully.";
            return RedirectToAction("Suppliers");
        }

        // GET: /Inventory/EditSupplier/5
        public async Task<ActionResult> EditSupplier(int id)
        {
            var supplier = await _context.Suppliers.FindAsync(id);

            if (supplier == null)
                return HttpNotFound();

            return View(supplier);
        }

        // POST: /Inventory/EditSupplier/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> EditSupplier(Supplier supplier)
        {
            ModelState.Remove("StockOrders");

            if (!ModelState.IsValid)
            {
                return View(supplier);
            }

            var existingSupplier = await _context.Suppliers.FindAsync(supplier.Id);

            if (existingSupplier == null)
                return HttpNotFound();

            existingSupplier.SupplierName = supplier.SupplierName;
            existingSupplier.ContactPerson = supplier.ContactPerson;
            existingSupplier.PhoneNumber = supplier.PhoneNumber;
            existingSupplier.EmailAddress = supplier.EmailAddress;
            existingSupplier.Address = supplier.Address;
            existingSupplier.IsActive = supplier.IsActive;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Supplier updated successfully.";
            return RedirectToAction("Suppliers");
        }

        // POST: /Inventory/ToggleSupplierStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ToggleSupplierStatus(int id)
        {
            var supplier = await _context.Suppliers.FindAsync(id);

            if (supplier == null)
                return HttpNotFound();

            supplier.IsActive = !supplier.IsActive;

            await _context.SaveChangesAsync();

            TempData["Success"] = supplier.IsActive
                ? "Supplier activated successfully."
                : "Supplier deactivated successfully.";

            return RedirectToAction("Suppliers");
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