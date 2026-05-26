// Controllers/OrderController.cs
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using ScalaPharmacy.Models;
using ScalaPharmacy.ViewModels;

namespace ScalaPharmacy.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OrderController()
        {
            _context = new ApplicationDbContext();
        }

        // GET: /Order/MyOrders
        public async Task<ActionResult> MyOrders()
        {
            var userId = User.Identity.GetUserId();

            var orders = await _context.Orders
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.OrderDate)
                .Select(o => new OrderSummaryViewModel
                {
                    Id = o.Id,
                    OrderNumber = o.OrderNumber,
                    OrderDate = o.OrderDate,
                    Status = o.Status.ToString(),
                    TotalAmount = o.TotalAmount,
                    FulfillmentType = o.FulfillmentType.ToString()
                })
                .ToListAsync();

            var viewModel = new OrderListViewModel
            {
                Orders = orders
            };

            return View(viewModel);
        }

        // GET: /Order/Details/5
        public async Task<ActionResult> Details(int id)
        {
            var userId = User.Identity.GetUserId();

            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                .Include(o => o.OrderItems.Select(oi => oi.Product))
                .Include(o => o.OrderItems.Select(oi => oi.InventoryBatch))
                .Include(o => o.OrderPrescriptions)
                .Include(o => o.OrderPrescriptions.Select(op => op.Prescription))
                .Include(o => o.StatusHistories)
                .Include(o => o.DeliveryAssignments)
                .Include(o => o.DeliveryAssignments.Select(d => d.Driver))
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return HttpNotFound();
            }

            var isStaff = User.IsInRole("Admin") || User.IsInRole("Manager") || User.IsInRole("Pharmacist");

            if (order.UserId != userId && !isStaff)
            {
                return new HttpUnauthorizedResult();
            }

            var viewModel = new OrderDetailViewModel
            {
                Order = order,
                OrderItems = order.OrderItems.ToList(),
                StatusHistory = order.StatusHistories.OrderByDescending(h => h.ChangedAt).ToList(),
                Prescriptions = order.OrderPrescriptions.Select(op => op.Prescription).ToList(),
                CanCancel = order.Status == OrderStatus.Pending || order.Status == OrderStatus.Confirmed,
                CanReorder = order.Status == OrderStatus.Delivered
            };

            return View(viewModel);
        }

        // POST: /Order/Cancel/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Cancel(int id)
        {
            var userId = User.Identity.GetUserId();

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return HttpNotFound();
            }

            var isAdmin = User.IsInRole("Admin") || User.IsInRole("Manager");

            if (order.UserId != userId && !isAdmin)
            {
                return new HttpUnauthorizedResult();
            }

            if (order.Status != OrderStatus.Pending && order.Status != OrderStatus.Confirmed)
            {
                TempData["Error"] = "This order cannot be cancelled.";
                return RedirectToAction("Details", new { id });
            }

            using (var dbTransaction = _context.Database.BeginTransaction())
            {
                try
                {
                    foreach (var item in order.OrderItems)
                    {
                        var batch = await _context.InventoryBatches.FindAsync(item.InventoryBatchId);

                        if (batch != null)
                        {
                            batch.ReservedQuantity -= item.Quantity;

                            if (batch.ReservedQuantity < 0)
                            {
                                batch.ReservedQuantity = 0;
                            }
                        }
                    }

                    order.Status = OrderStatus.Cancelled;

                    _context.OrderStatusHistories.Add(new OrderStatusHistory
                    {
                        OrderId = order.Id,
                        Status = OrderStatus.Cancelled,
                        Note = "Order cancelled by customer",
                        ChangedByUserId = userId,
                        ChangedAt = DateTime.Now
                    });

                    await _context.SaveChangesAsync();
                    dbTransaction.Commit();

                    TempData["Success"] = "Order cancelled successfully.";
                }
                catch (Exception ex)
                {
                    dbTransaction.Rollback();
                    TempData["Error"] = "An error occurred while cancelling the order: " + ex.Message;
                }
            }

            return RedirectToAction("Details", new { id });
        }

        // POST: /Order/Reorder/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Reorder(int id)
        {
            var userId = User.Identity.GetUserId();

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return HttpNotFound();
            }

            if (order.UserId != userId)
            {
                return new HttpUnauthorizedResult();
            }

            if (order.Status != OrderStatus.Delivered)
            {
                TempData["Error"] = "Only delivered orders can be reordered.";
                return RedirectToAction("Details", new { id });
            }

            var cart = Session["Cart"] as ShoppingCart;

            if (cart == null)
            {
                cart = new ShoppingCart();
                Session["Cart"] = cart;
            }

            foreach (var item in order.OrderItems)
            {
                var product = await _context.Products.FindAsync(item.ProductId);

                if (product == null || !product.IsActive)
                {
                    continue;
                }

                var availableBatch = await _context.InventoryBatches
                    .FirstOrDefaultAsync(b =>
                        b.ProductId == item.ProductId &&
                        (b.Quantity - b.ReservedQuantity) >= item.Quantity &&
                        b.ExpiryDate > DateTime.Now);

                if (availableBatch == null)
                {
                    continue;
                }

                var existingItem = cart.Items.FirstOrDefault(i =>
                    i.ProductId == item.ProductId &&
                    i.InventoryBatchId == availableBatch.Id);

                if (existingItem != null)
                {
                    existingItem.Quantity += item.Quantity;
                }
                else
                {
                    cart.Items.Add(new CartItem
                    {
                        ProductId = item.ProductId,
                        ProductName = product.Name,
                        UnitPrice = product.Price,
                        Quantity = item.Quantity,
                        InventoryBatchId = availableBatch.Id,
                        RequiresPrescription = product.RequiresPrescription
                    });
                }
            }

            Session["Cart"] = cart;
            TempData["Success"] = "Items added to cart. Please proceed to checkout.";

            return RedirectToAction("Index", "ShoppingCart");
        }

        // GET: /Order/Track/5
        public async Task<ActionResult> Track(int id)
        {
            var userId = User.Identity.GetUserId();

            var order = await _context.Orders
                .Include(o => o.StatusHistories)
                .Include(o => o.DeliveryAssignments)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return HttpNotFound();
            }

            var isStaff = User.IsInRole("Admin") || User.IsInRole("Manager") || User.IsInRole("Pharmacist");

            if (order.UserId != userId && !isStaff)
            {
                return new HttpUnauthorizedResult();
            }

            return View(order);
        }

        // GET: /Order/GetOrdersToFulfill
        public async Task<JsonResult> GetOrdersToFulfill()
        {
            var orders = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                .Where(o => o.Status == OrderStatus.Paid || o.Status == OrderStatus.Confirmed)
                .OrderByDescending(o => o.OrderDate)
                .Select(o => new
                {
                    OrderId = o.Id,
                    OrderNumber = o.OrderNumber,
                    CustomerName = o.User.FirstName + " " + o.User.LastName,
                    TotalAmount = o.TotalAmount,
                    Status = o.Status.ToString(),
                    ItemCount = o.OrderItems.Count
                })
                .ToListAsync();

            return Json(orders, JsonRequestBehavior.AllowGet);
        }

        // GET: /Order/AllOrders
        [Authorize(Roles = "Admin,Manager,Pharmacist")]
        public async Task<ActionResult> AllOrders(string status, DateTime? startDate, DateTime? endDate)
        {
            var query = _context.Orders
                .Include(o => o.User)
                .Include(o => o.DeliveryAssignments)
                .Include(o => o.DeliveryAssignments.Select(d => d.Driver))
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
            {
                OrderStatus orderStatus;

                if (Enum.TryParse(status, true, out orderStatus))
                {
                    query = query.Where(o => o.Status == orderStatus);
                }
            }

            if (startDate.HasValue)
            {
                query = query.Where(o => o.OrderDate >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                var endOfDay = endDate.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(o => o.OrderDate <= endOfDay);
            }

            var orders = await query
                .OrderByDescending(o => o.OrderDate)
                .Select(o => new OrderSummaryViewModel
                {
                    Id = o.Id,
                    OrderNumber = o.OrderNumber,
                    OrderDate = o.OrderDate,
                    Status = o.Status.ToString(),
                    TotalAmount = o.TotalAmount,
                    FulfillmentType = o.FulfillmentType.ToString(),
                    CustomerName = o.User.FirstName + " " + o.User.LastName,

                    DriverName = o.DeliveryAssignments
                        .OrderByDescending(d => d.AssignedAt)
                        .Select(d =>
                            d.Driver.Employee.FirstName + " " + d.Driver.Employee.LastName)
                        .FirstOrDefault(),

                    DeliveryStatus = o.DeliveryAssignments
                        .OrderByDescending(d => d.AssignedAt)
                        .Select(d => d.Status.ToString())
                        .FirstOrDefault()
                })
                .ToListAsync();

            ViewBag.StatusFilter = status;
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");

            return View(orders);
        }

        // POST: /Order/UpdateStatus
        [HttpPost]
        [Authorize(Roles = "Admin,Manager,Pharmacist")]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UpdateStatus(int id, OrderStatus newStatus, string note)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .Include(o => o.DeliveryAssignments)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return HttpNotFound();
            }

            var oldStatus = order.Status;

            if (oldStatus == newStatus)
            {
                TempData["Error"] = $"Order {order.OrderNumber} is already marked as {newStatus}.";
                return RedirectToAction("Details", new { id });
            }

            if (oldStatus == OrderStatus.Delivered ||
                oldStatus == OrderStatus.Cancelled ||
                oldStatus == OrderStatus.Refunded)
            {
                TempData["Error"] = $"Order is already {oldStatus}. Cannot change status further.";
                return RedirectToAction("Details", new { id });
            }

            var statusFlow = new Dictionary<OrderStatus, int>
            {
                { OrderStatus.Pending, 1 },
                { OrderStatus.Confirmed, 2 },
                { OrderStatus.Paid, 3 },
                { OrderStatus.Fulfilling, 4 },
                { OrderStatus.ReadyForPickup, 5 },
                { OrderStatus.Dispatched, 6 },
                { OrderStatus.Delivered, 7 },
                { OrderStatus.Cancelled, 8 },
                { OrderStatus.Refunded, 9 }
            };

            if (statusFlow.ContainsKey(oldStatus) && statusFlow.ContainsKey(newStatus))
            {
                if (statusFlow[newStatus] < statusFlow[oldStatus])
                {
                    TempData["Error"] = $"Cannot change status from {oldStatus} back to {newStatus}. Status can only move forward.";
                    return RedirectToAction("Details", new { id });
                }
            }

            using (var dbTransaction = _context.Database.BeginTransaction())
            {
                try
                {
                    order.Status = newStatus;

                    if ((newStatus == OrderStatus.Fulfilling ||
                         newStatus == OrderStatus.ReadyForPickup ||
                         newStatus == OrderStatus.Dispatched) &&
                        !order.FulfilledDate.HasValue)
                    {
                        order.FulfilledDate = DateTime.Now;
                    }

                    if (newStatus == OrderStatus.Delivered)
                    {
                        order.DeliveredDate = DateTime.Now;

                        if (!order.FulfilledDate.HasValue)
                        {
                            order.FulfilledDate = DateTime.Now;
                        }

                        var latestAssignment = order.DeliveryAssignments
                            .OrderByDescending(d => d.AssignedAt)
                            .FirstOrDefault();

                        if (latestAssignment != null && latestAssignment.Status != DeliveryStatus.Delivered)
                        {
                            latestAssignment.Status = DeliveryStatus.Delivered;
                            latestAssignment.DeliveredAt = DateTime.Now;
                            latestAssignment.UpdatedAt = DateTime.Now;
                        }
                    }

                    if ((newStatus == OrderStatus.Cancelled || newStatus == OrderStatus.Refunded) &&
                        oldStatus != OrderStatus.Cancelled &&
                        oldStatus != OrderStatus.Refunded)
                    {
                        foreach (var item in order.OrderItems)
                        {
                            var batch = await _context.InventoryBatches.FindAsync(item.InventoryBatchId);

                            if (batch != null)
                            {
                                batch.ReservedQuantity -= item.Quantity;

                                if (batch.ReservedQuantity < 0)
                                {
                                    batch.ReservedQuantity = 0;
                                }
                            }
                        }

                        var latestAssignment = order.DeliveryAssignments
                            .OrderByDescending(d => d.AssignedAt)
                            .FirstOrDefault();

                        if (latestAssignment != null)
                        {
                            latestAssignment.Status = newStatus == OrderStatus.Cancelled
                                ? DeliveryStatus.Cancelled
                                : latestAssignment.Status;

                            latestAssignment.UpdatedAt = DateTime.Now;
                        }
                    }

                    if (newStatus == OrderStatus.Paid && string.IsNullOrWhiteSpace(order.PaymentMethod))
                    {
                        order.PaymentMethod = "Manual Update";
                    }

                    _context.OrderStatusHistories.Add(new OrderStatusHistory
                    {
                        OrderId = order.Id,
                        Status = newStatus,
                        Note = string.IsNullOrWhiteSpace(note)
                            ? $"Status changed from {oldStatus} to {newStatus}"
                            : note,
                        ChangedByUserId = User.Identity.GetUserId(),
                        ChangedAt = DateTime.Now
                    });

                    await _context.SaveChangesAsync();
                    dbTransaction.Commit();

                    TempData["Success"] = $"Order {order.OrderNumber} status updated to {newStatus}.";
                }
                catch (Exception ex)
                {
                    dbTransaction.Rollback();
                    TempData["Error"] = "Failed to update order status: " + ex.Message;
                }
            }

            return RedirectToAction("Details", new { id });
        }

        // GET: /Order/GetOrderDetails/5
        public async Task<ActionResult> GetOrderDetails(int id)
        {
            var userId = User.Identity.GetUserId();

            var order = await _context.Orders
                .Include(o => o.OrderItems.Select(oi => oi.Product))
                .Include(o => o.DeliveryAssignments)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return Json(new { success = false, message = "Order not found." }, JsonRequestBehavior.AllowGet);
            }

            var isStaff = User.IsInRole("Admin") || User.IsInRole("Manager") || User.IsInRole("Pharmacist");

            if (order.UserId != userId && !isStaff)
            {
                return Json(new { success = false, message = "Unauthorized." }, JsonRequestBehavior.AllowGet);
            }

            var latestAssignment = order.DeliveryAssignments
                .OrderByDescending(d => d.AssignedAt)
                .FirstOrDefault();

            var result = new
            {
                success = true,
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                Status = order.Status.ToString(),
                FulfillmentType = order.FulfillmentType.ToString(),
                DeliveryAddress = order.DeliveryAddress,
                DeliveryCity = order.DeliveryCity,
                PickupTimeSlot = order.PickupTimeSlot,
                SubTotal = order.SubTotal,
                TaxAmount = order.TaxAmount,
                TotalAmount = order.TotalAmount,
                DeliveryCode = latestAssignment != null ? latestAssignment.DeliveryCode : null,
                DeliveryStatus = latestAssignment != null ? latestAssignment.Status.ToString() : null,
                Items = order.OrderItems.Select(oi => new
                {
                    ProductName = oi.Product != null ? oi.Product.Name : "Product",
                    Quantity = oi.Quantity,
                    UnitPrice = oi.UnitPrice,
                    TotalPrice = oi.TotalPrice
                }).ToList()
            };

            return Json(result, JsonRequestBehavior.AllowGet);
        }

        // POST: /Order/CancelOrder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> CancelOrder(int id)
        {
            var userId = User.Identity.GetUserId();

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .Include(o => o.DeliveryAssignments)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return Json(new { success = false, message = "Order not found." });
            }

            var isAdmin = User.IsInRole("Admin") || User.IsInRole("Manager");

            if (order.UserId != userId && !isAdmin)
            {
                return Json(new { success = false, message = "Unauthorized." });
            }

            if (order.Status != OrderStatus.Pending && order.Status != OrderStatus.Confirmed)
            {
                return Json(new { success = false, message = "This order cannot be cancelled." });
            }

            using (var dbTransaction = _context.Database.BeginTransaction())
            {
                try
                {
                    foreach (var item in order.OrderItems)
                    {
                        var batch = await _context.InventoryBatches.FindAsync(item.InventoryBatchId);

                        if (batch != null)
                        {
                            batch.ReservedQuantity -= item.Quantity;

                            if (batch.ReservedQuantity < 0)
                            {
                                batch.ReservedQuantity = 0;
                            }
                        }
                    }

                    order.Status = OrderStatus.Cancelled;

                    var latestAssignment = order.DeliveryAssignments
                        .OrderByDescending(d => d.AssignedAt)
                        .FirstOrDefault();

                    if (latestAssignment != null)
                    {
                        latestAssignment.Status = DeliveryStatus.Cancelled;
                        latestAssignment.UpdatedAt = DateTime.Now;
                    }

                    _context.OrderStatusHistories.Add(new OrderStatusHistory
                    {
                        OrderId = order.Id,
                        Status = OrderStatus.Cancelled,
                        Note = "Order cancelled by customer",
                        ChangedByUserId = userId,
                        ChangedAt = DateTime.Now
                    });

                    await _context.SaveChangesAsync();
                    dbTransaction.Commit();

                    return Json(new { success = true, message = "Order cancelled successfully." });
                }
                catch (Exception ex)
                {
                    dbTransaction.Rollback();
                    return Json(new { success = false, message = "An error occurred while cancelling the order: " + ex.Message });
                }
            }
        }

        // GET: /Order/GetAvailableDrivers
        [HttpGet]
        [Authorize(Roles = "Admin,Manager,Pharmacist")]
        public async Task<JsonResult> GetAvailableDrivers(int orderId)
        {
            try
            {
                var order = await _context.Orders.FindAsync(orderId);

                if (order == null)
                {
                    return Json(new { success = false, message = "Order not found." }, JsonRequestBehavior.AllowGet);
                }

                var drivers = await _context.Drivers
                    .Include(d => d.Employee)
                    .Where(d => d.IsActive && d.Status == DriverStatus.Available)
                    .Select(d => new
                    {
                        id = d.Id,
                        name = d.Employee.FirstName + " " + d.Employee.LastName,
                        phone = d.Employee.PhoneNumber,
                        vehicleNumber = d.VehicleNumber,
                        vehicleType = d.VehicleType,
                        baseDeliveryFee = d.BaseDeliveryFee,
                        perKmRate = d.PerKmRate,
                        status = d.Status.ToString()
                    })
                    .ToListAsync();

                return Json(new { success = true, drivers }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "An error occurred while loading drivers: " + ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }

        // POST: /Order/AssignDeliveryDriver
        [HttpPost]
        [Authorize(Roles = "Admin,Manager,Pharmacist")]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> AssignDeliveryDriver(int orderId, int driverId)
        {
            using (var dbTransaction = _context.Database.BeginTransaction())
            {
                try
                {
                    var order = await _context.Orders
                        .Include(o => o.DeliveryAssignments)
                        .FirstOrDefaultAsync(o => o.Id == orderId);

                    if (order == null)
                    {
                        return Json(new { success = false, message = "Order not found." });
                    }

                    if (order.Status == OrderStatus.Delivered ||
                        order.Status == OrderStatus.Cancelled ||
                        order.Status == OrderStatus.Refunded)
                    {
                        return Json(new
                        {
                            success = false,
                            message = $"This order is already {order.Status}. Driver cannot be assigned."
                        });
                    }

                    if (order.FulfillmentType != FulfillmentType.Delivery)
                    {
                        return Json(new
                        {
                            success = false,
                            message = "This order is not a delivery order."
                        });
                    }

                    var driver = await _context.Drivers
                        .Include(d => d.Employee)
                        .FirstOrDefaultAsync(d => d.Id == driverId);

                    if (driver == null)
                    {
                        return Json(new { success = false, message = "Driver not found." });
                    }

                    if (!driver.IsActive)
                    {
                        return Json(new { success = false, message = "This driver is not active." });
                    }

                    var existingAssignment = order.DeliveryAssignments
                        .OrderByDescending(d => d.AssignedAt)
                        .FirstOrDefault();

                    var distance = 5.0m;
                    var deliveryFee = driver.BaseDeliveryFee + (distance * driver.PerKmRate);

                    if (existingAssignment != null)
                    {
                        if (existingAssignment.Status == DeliveryStatus.PickedUp ||
                            existingAssignment.Status == DeliveryStatus.OutForDelivery ||
                            existingAssignment.Status == DeliveryStatus.Delivered)
                        {
                            return Json(new
                            {
                                success = false,
                                message = "Driver already accepted or completed this delivery. You cannot change the driver now."
                            });
                        }

                        existingAssignment.DriverId = driver.Id;
                        existingAssignment.AssignedAt = DateTime.Now;
                        existingAssignment.Status = DeliveryStatus.Assigned;
                        existingAssignment.DeliveryFee = deliveryFee;
                        existingAssignment.DistanceKm = distance;
                        existingAssignment.UpdatedAt = DateTime.Now;

                        if (string.IsNullOrWhiteSpace(existingAssignment.DeliveryCode))
                        {
                            existingAssignment.DeliveryCode = GenerateDeliveryCode();
                        }
                    }
                    else
                    {
                        var deliveryAssignment = new DeliveryAssignment
                        {
                            OrderId = order.Id,
                            DriverId = driver.Id,
                            AssignedAt = DateTime.Now,
                            Status = DeliveryStatus.Assigned,
                            DeliveryFee = deliveryFee,
                            DistanceKm = distance,
                            DeliveryCode = GenerateDeliveryCode(),
                            CreatedAt = DateTime.Now
                        };

                        _context.DeliveryAssignments.Add(deliveryAssignment);
                    }

                    order.Status = OrderStatus.Dispatched;
                    order.TrackingNumber = string.IsNullOrWhiteSpace(order.TrackingNumber)
                        ? GenerateTrackingNumber()
                        : order.TrackingNumber;

                    order.EstimatedDeliveryDate = DateTime.Now.AddHours(2);

                    _context.OrderStatusHistories.Add(new OrderStatusHistory
                    {
                        OrderId = order.Id,
                        Status = OrderStatus.Dispatched,
                        Note = $"Order dispatched to driver: {driver.Employee.FirstName} {driver.Employee.LastName}. Delivery code generated for customer.",
                        ChangedByUserId = User.Identity.GetUserId(),
                        ChangedAt = DateTime.Now
                    });

                    await _context.SaveChangesAsync();
                    dbTransaction.Commit();

                    return Json(new
                    {
                        success = true,
                        message = $"Driver {driver.Employee.FirstName} {driver.Employee.LastName} assigned successfully. Delivery code generated."
                    });
                }
                catch (Exception ex)
                {
                    dbTransaction.Rollback();

                    return Json(new
                    {
                        success = false,
                        message = "Failed to assign driver: " + ex.Message
                    });
                }
            }
        }

        private string GenerateTrackingNumber()
        {
            return $"TRK-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}";
        }

        private string GenerateDeliveryCode()
        {
            var random = new Random();
            return random.Next(100000, 999999).ToString();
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