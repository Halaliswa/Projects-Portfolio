// Controllers/ShoppingCartController.cs
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using Stripe;
using ScalaPharmacy.Models;
using ScalaPharmacy.ViewModels;

namespace ScalaPharmacy.Controllers
{
    public class ShoppingCartController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ShoppingCartController()
        {
            _context = new ApplicationDbContext();
        }

        // =========================
        // SESSION CART HELPERS
        // =========================
        private string GetCartSessionKey()
        {
            if (User.Identity.IsAuthenticated)
            {
                return $"Cart_{User.Identity.GetUserId()}";
            }

            return "Cart_Anonymous";
        }

        private ShoppingCart GetCart()
        {
            var key = GetCartSessionKey();
            var cart = Session[key] as ShoppingCart;

            if (cart == null)
            {
                cart = new ShoppingCart();
                Session[key] = cart;
            }

            return cart;
        }

        private void SaveCart(ShoppingCart cart)
        {
            Session[GetCartSessionKey()] = cart;
        }

        // ==========================================
        // NOTE:
        // This helper only works inside the same server session.
        // For true pharmacist -> customer cart assignment across
        // different users/devices, move cart storage to the DB.
        // ==========================================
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

        // =========================
        // GET: /ShoppingCart/Index
        // =========================
        // Controllers/ShoppingCartController.cs - Update Index method

        // GET: /ShoppingCart/Index
        public ActionResult Index()
        {
            var cart = GetCart();
            var viewModel = new CartViewModel
            {
                Items = cart.Items.Select(i => new CartItemViewModel
                {
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    ImageUrl = i.ImageUrl,
                    DosageForm = i.DosageForm,
                    Strength = i.Strength,
                    UnitPrice = i.UnitPrice,
                    Quantity = i.Quantity,
                    InventoryBatchId = i.InventoryBatchId,
                    RequiresPrescription = i.RequiresPrescription,
                    AddedByPharmacist = i.AddedByPharmacist,
                    AddedByUserId = i.AddedByUserId,
                    AddedAt = i.AddedAt,
                    TotalPrice = i.TotalPrice
                }).ToList(),
                SubTotal = cart.SubTotal,
                TaxAmount = cart.TaxAmount,
                Total = cart.Total
            };

            return View(viewModel);
        }
        // =========================
        // POST: /ShoppingCart/AddToCart
        // Customer can only add NON-prescription products
        // =========================
        // Controllers/ShoppingCartController.cs - Update AddToCart method

        [HttpPost]
        public async Task<JsonResult> AddToCart(int productId, int quantity = 1)
        {
            if (quantity <= 0)
            {
                return Json(new { success = false, message = "Quantity must be greater than 0" });
            }

            var product = await _context.Products
                .Include(p => p.Batches)
                .FirstOrDefaultAsync(p => p.Id == productId);

            if (product == null)
            {
                return Json(new { success = false, message = "Product not found" });
            }

            // Find available batch with sufficient quantity
            var availableBatch = product.Batches
                .FirstOrDefault(b => (b.Quantity - b.ReservedQuantity) >= quantity && b.ExpiryDate > DateTime.Now);

            if (availableBatch == null)
            {
                return Json(new { success = false, message = "Product is out of stock or insufficient quantity" });
            }

            var cart = GetCart();
            var existingItem = cart.Items.FirstOrDefault(i => i.ProductId == productId && i.InventoryBatchId == availableBatch.Id);

            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                cart.Items.Add(new CartItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    ImageUrl = product.ImageUrl ?? "/Content/images/default-product.png",
                    DosageForm = product.DosageForm ?? string.Empty,
                    Strength = product.Strength ?? string.Empty,
                    UnitPrice = product.Price,
                    Quantity = quantity,
                    InventoryBatchId = availableBatch.Id,
                    RequiresPrescription = product.RequiresPrescription,
                    AddedByPharmacist = false,  // Customer added
                    AddedAt = DateTime.Now,
                    CreatedAt = DateTime.Now,
                    IsCheckedOut = false
                });
            }

            Session["Cart"] = cart;

            return Json(new
            {
                success = true,
                message = "Product added to cart",
                cartCount = cart.Items.Sum(i => i.Quantity),
                cartTotal = cart.Total.ToString("C")
            });
        }
        // =========================
        // POST: /ShoppingCart/AddPrescriptionToCustomerCart
        // Pharmacist adds prescription items
        // =========================
        [HttpPost]
        [Authorize(Roles = "Pharmacist,Admin,Manager")]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> AddPrescriptionToCustomerCart(string customerId, int productId, int prescriptionId, int quantity = 1)
        {
            if (string.IsNullOrWhiteSpace(customerId))
            {
                return Json(new { success = false, message = "Customer is required." });
            }

            if (quantity <= 0)
            {
                return Json(new { success = false, message = "Quantity must be greater than 0." });
            }

            var customer = await _context.Users.FirstOrDefaultAsync(u => u.Id == customerId);
            if (customer == null)
            {
                return Json(new { success = false, message = "Customer not found." });
            }

            var product = await _context.Products
                .Include(p => p.Batches)
                .FirstOrDefaultAsync(p => p.Id == productId && p.IsActive);

            if (product == null)
            {
                return Json(new { success = false, message = "Product not found." });
            }

            if (!product.RequiresPrescription)
            {
                return Json(new { success = false, message = "This action is only for prescription products." });
            }

            var prescription = await _context.Prescriptions.FirstOrDefaultAsync(p =>
                p.Id == prescriptionId &&
                p.UserId == customerId &&
                p.Status == PrescriptionStatus.Approved);

            if (prescription == null)
            {
                return Json(new { success = false, message = "Approved prescription not found for this customer." });
            }

            var availableBatch = product.Batches
                .Where(b => b.ExpiryDate > DateTime.Now)
                .OrderBy(b => b.ExpiryDate)
                .FirstOrDefault(b => (b.Quantity - b.ReservedQuantity) >= quantity);

            if (availableBatch == null)
            {
                return Json(new { success = false, message = "Product is out of stock or insufficient quantity." });
            }

            // NOTE: session-scoped interim implementation
            var cart = GetCustomerScopedCart(customerId);

            var existingItem = cart.Items.FirstOrDefault(i =>
                i.ProductId == productId &&
                i.InventoryBatchId == availableBatch.Id &&
                i.PrescriptionId == prescriptionId &&
                i.UserId == customerId);

            if (existingItem != null)
            {
                var requestedQuantity = existingItem.Quantity + quantity;

                if ((availableBatch.Quantity - availableBatch.ReservedQuantity) < requestedQuantity)
                {
                    return Json(new { success = false, message = "Insufficient stock for the requested quantity." });
                }

                existingItem.Quantity = requestedQuantity;
                existingItem.AddedByPharmacist = true;
                existingItem.AddedByUserId = User.Identity.GetUserId();
                existingItem.AddedAt = DateTime.Now;
            }
            else
            {
                cart.Items.Add(new CartItem
                {
                    Id = 0,
                    ProductId = product.Id,
                    ProductName = product.Name,
                    UnitPrice = product.Price,
                    Quantity = quantity,
                    InventoryBatchId = availableBatch.Id,

                    RequiresPrescription = true,
                    PrescriptionId = prescriptionId,

                    UserId = customerId,
                    AddedByPharmacist = true,
                    AddedByUserId = User.Identity.GetUserId(),
                    CreatedAt = DateTime.Now,
                    AddedAt = DateTime.Now,
                    IsCheckedOut = false
                });
            }

            SaveCustomerScopedCart(customerId, cart);

            return Json(new
            {
                success = true,
                message = "Prescription product added to customer cart successfully.",
                cartCount = cart.Items.Sum(i => i.Quantity),
                cartTotal = cart.Total.ToString("C")
            });
        }

        // =========================
        // POST: /ShoppingCart/UpdateCart
        // =========================
        [HttpPost]
        public ActionResult UpdateCart(int productId, int quantity, int batchId = 0)
        {
            var cart = GetCart();

            CartItem item;
            if (batchId > 0)
            {
                item = cart.Items.FirstOrDefault(i => i.ProductId == productId && i.InventoryBatchId == batchId);
            }
            else
            {
                item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
            }

            if (item != null)
            {
                if (quantity <= 0)
                {
                    cart.Items.Remove(item);
                }
                else
                {
                    var batch = _context.InventoryBatches.Find(item.InventoryBatchId);

                    if (batch != null && (batch.Quantity - batch.ReservedQuantity) >= quantity)
                    {
                        item.Quantity = quantity;
                    }
                    else
                    {
                        TempData["Error"] = "Insufficient stock available for the requested quantity.";
                    }
                }
            }

            SaveCart(cart);
            return RedirectToAction("Index");
        }

        // =========================
        // POST: /ShoppingCart/RemoveFromCart
        // =========================
        [HttpPost]
        public ActionResult RemoveFromCart(int productId, int batchId = 0)
        {
            var cart = GetCart();

            CartItem item;
            if (batchId > 0)
            {
                item = cart.Items.FirstOrDefault(i => i.ProductId == productId && i.InventoryBatchId == batchId);
            }
            else
            {
                item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
            }

            if (item != null)
            {
                cart.Items.Remove(item);
            }

            SaveCart(cart);
            return RedirectToAction("Index");
        }

        // =========================
        // GET: /ShoppingCart/CartCount
        // =========================
        public ActionResult CartCount()
        {
            var cart = GetCart();
            var totalItems = cart.Items.Sum(i => i.Quantity);
            return Json(new { count = totalItems }, JsonRequestBehavior.AllowGet);
        }

        // =========================
        // GET: /ShoppingCart/CartSummary
        // =========================
        public ActionResult CartSummary()
        {
            var cart = GetCart();

            var viewModel = new
            {
                ItemCount = cart.Items.Sum(i => i.Quantity),
                Total = cart.Total.ToString("C")
            };

            return Json(viewModel, JsonRequestBehavior.AllowGet);
        }

        // =========================
        // GET: /ShoppingCart/Checkout
        // =========================
        [Authorize]
        public async Task<ActionResult> Checkout()
        {
            var cart = GetCart();

            if (cart.Items.Count == 0)
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction("Index", "Product");
            }

            foreach (var item in cart.Items)
            {
                var batch = await _context.InventoryBatches.FindAsync(item.InventoryBatchId);

                if (batch == null || (batch.Quantity - batch.ReservedQuantity) < item.Quantity)
                {
                    TempData["Error"] = $"Insufficient stock for {item.ProductName}. Please adjust your cart.";
                    return RedirectToAction("Index");
                }

                if (item.RequiresPrescription)
                {
                    if (!item.AddedByPharmacist || !item.PrescriptionId.HasValue)
                    {
                        TempData["Error"] = $"{item.ProductName} must be added by a pharmacist with a valid approved prescription.";
                        return RedirectToAction("Index");
                    }
                }
            }

            var viewModel = new CheckoutViewModel
            {
                Items = cart.Items.Select(i => new CartItemViewModel
                {
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    UnitPrice = i.UnitPrice,
                    Quantity = i.Quantity,
                    InventoryBatchId = i.InventoryBatchId,
                    RequiresPrescription = i.RequiresPrescription,
                    TotalPrice = i.TotalPrice,
                    PrescriptionId = i.PrescriptionId,
                    AddedByPharmacist = i.AddedByPharmacist
                }).ToList(),
                SubTotal = cart.SubTotal,
                TaxAmount = cart.TaxAmount,
                Total = cart.Total,

                // Not used anymore for customer selection
                RequiredPrescriptions = new List<Prescription>(),
                SelectedPrescriptionIds = new List<int>()
            };

            return View(viewModel);
        }

        // =========================
        // CHECKOUT MODEL HELPER
        // =========================
        private async Task PopulateCheckoutModel(CheckoutViewModel model, ShoppingCart cart)
        {
            model.Items = cart.Items.Select(i => new CartItemViewModel
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                UnitPrice = i.UnitPrice,
                Quantity = i.Quantity,
                InventoryBatchId = i.InventoryBatchId,
                RequiresPrescription = i.RequiresPrescription,
                TotalPrice = i.TotalPrice,
                PrescriptionId = i.PrescriptionId,
                AddedByPharmacist = i.AddedByPharmacist
            }).ToList();

            model.SubTotal = cart.SubTotal;
            model.TaxAmount = cart.TaxAmount;
            model.Total = cart.Total;

            model.RequiredPrescriptions = new List<Prescription>();
            model.SelectedPrescriptionIds = new List<int>();

            await Task.CompletedTask;
        }

        // =========================
        // POST: /ShoppingCart/Checkout
        // =========================
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Checkout(CheckoutViewModel model)
        {
            var cart = GetCart();

            if (cart.Items.Count == 0)
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction("Index", "Product");
            }

            if (model.FulfillmentType == FulfillmentType.Delivery)
            {
                if (string.IsNullOrWhiteSpace(model.DeliveryAddress))
                    ModelState.AddModelError("DeliveryAddress", "Delivery address is required.");

                if (string.IsNullOrWhiteSpace(model.DeliveryCity))
                    ModelState.AddModelError("DeliveryCity", "City is required.");

                if (string.IsNullOrWhiteSpace(model.DeliveryPostalCode))
                    ModelState.AddModelError("DeliveryPostalCode", "Postal code is required.");

                model.PickupTimeSlot = null;
            }
            else if (model.FulfillmentType == FulfillmentType.Pickup)
            {
                if (string.IsNullOrWhiteSpace(model.PickupTimeSlot))
                    ModelState.AddModelError("PickupTimeSlot", "Please select a pickup time slot.");

                model.DeliveryAddress = null;
                model.DeliveryCity = null;
                model.DeliveryPostalCode = null;
            }

            foreach (var item in cart.Items)
            {
                var batch = await _context.InventoryBatches.FindAsync(item.InventoryBatchId);

                if (batch == null || (batch.Quantity - batch.ReservedQuantity) < item.Quantity)
                {
                    ModelState.AddModelError("", $"Insufficient stock for {item.ProductName}.");
                }
            }

            var currentUserId = User.Identity.GetUserId();

            foreach (var item in cart.Items.Where(i => i.RequiresPrescription))
            {
                if (!item.AddedByPharmacist)
                {
                    ModelState.AddModelError("", $"{item.ProductName} must be added by a pharmacist.");
                    continue;
                }

                if (!item.PrescriptionId.HasValue)
                {
                    ModelState.AddModelError("", $"{item.ProductName} is missing a linked prescription.");
                    continue;
                }

                var validPrescription = await _context.Prescriptions.AnyAsync(p =>
                    p.Id == item.PrescriptionId.Value &&
                    p.UserId == currentUserId &&
                    p.Status == PrescriptionStatus.Approved);

                if (!validPrescription)
                {
                    ModelState.AddModelError("", $"The prescription linked to {item.ProductName} is invalid.");
                }
            }

            if (!ModelState.IsValid)
            {
                await PopulateCheckoutModel(model, cart);
                return View(model);
            }

            var orderNumber = GenerateOrderNumber();

            var order = new Order
            {
                OrderNumber = orderNumber,
                UserId = currentUserId,
                OrderDate = DateTime.Now,
                Status = OrderStatus.Pending,
                SubTotal = cart.SubTotal,
                TaxAmount = cart.TaxAmount,
                TotalAmount = cart.Total,
                DiscountCode = model.DiscountCode,
                FulfillmentType = model.FulfillmentType,
                DeliveryAddress = model.DeliveryAddress,
                DeliveryCity = model.DeliveryCity,
                DeliveryPostalCode = model.DeliveryPostalCode,
                PickupTimeSlot = model.PickupTimeSlot
            };

            using (var dbTransaction = _context.Database.BeginTransaction())
            {
                try
                {
                    _context.Orders.Add(order);
                    await _context.SaveChangesAsync();

                    foreach (var item in cart.Items)
                    {
                        var batch = await _context.InventoryBatches.FindAsync(item.InventoryBatchId);

                        if (batch == null)
                            throw new Exception($"Batch {item.InventoryBatchId} not found.");

                        if ((batch.Quantity - batch.ReservedQuantity) < item.Quantity)
                            throw new Exception($"Insufficient stock for {item.ProductName}.");

                        batch.ReservedQuantity += item.Quantity;

                        var orderItem = new OrderItem
                        {
                            OrderId = order.Id,
                            ProductId = item.ProductId,
                            InventoryBatchId = item.InventoryBatchId,
                            Quantity = item.Quantity,
                            UnitPrice = item.UnitPrice,
                            TotalPrice = item.TotalPrice
                        };

                        _context.OrderItems.Add(orderItem);
                    }

                    var prescriptionIdsInCart = cart.Items
                        .Where(i => i.RequiresPrescription && i.PrescriptionId.HasValue)
                        .Select(i => i.PrescriptionId.Value)
                        .Distinct()
                        .ToList();

                    foreach (var prescriptionId in prescriptionIdsInCart)
                    {
                        _context.OrderPrescriptions.Add(new OrderPrescription
                        {
                            OrderId = order.Id,
                            PrescriptionId = prescriptionId
                        });

                        var prescription = await _context.Prescriptions.FindAsync(prescriptionId);
                        if (prescription != null && prescription.Status == PrescriptionStatus.Approved)
                        {
                            prescription.Status = PrescriptionStatus.Fulfilled;
                        }
                    }

                    _context.OrderStatusHistories.Add(new OrderStatusHistory
                    {
                        OrderId = order.Id,
                        Status = OrderStatus.Pending,
                        Note = "Order created",
                        ChangedByUserId = currentUserId,
                        ChangedAt = DateTime.Now
                    });

                    await _context.SaveChangesAsync();
                    dbTransaction.Commit();

                    SaveCart(new ShoppingCart());
                    TempData["Success"] = $"Order {orderNumber} created successfully. Proceed to payment.";

                    return RedirectToAction("Payment", new { id = order.Id });
                }
                catch (Exception ex)
                {
                    dbTransaction.Rollback();
                    TempData["Error"] = "An error occurred while processing your order: " + ex.Message;
                    await PopulateCheckoutModel(model, cart);
                    return View(model);
                }
            }
        }

        // =========================
        // GET: /ShoppingCart/Payment/5
        // =========================
        [Authorize]
        public async Task<ActionResult> Payment(int id)
        {
            var order = await _context.Orders.FindAsync(id);

            if (order == null)
                return HttpNotFound();

            var userId = User.Identity.GetUserId();

            if (order.UserId != userId && !User.IsInRole("Admin") && !User.IsInRole("Manager"))
                return new HttpUnauthorizedResult();

            if (order.Status != OrderStatus.Pending && order.Status != OrderStatus.Confirmed)
            {
                TempData["Error"] = "This order cannot be paid for.";
                return RedirectToAction("Details", "Order", new { id });
            }

            ViewBag.StripePublishableKey = System.Configuration.ConfigurationManager.AppSettings["StripePublishableKey"];
            return View(order);
        }

        // =========================
        // POST: /ShoppingCart/Payment/5
        // =========================
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Payment(int id, string paymentMethod)
        {
            if (string.IsNullOrWhiteSpace(paymentMethod))
            {
                ModelState.AddModelError("", "Please select a payment method.");
                var existingOrder = await _context.Orders.FindAsync(id);
                return View(existingOrder);
            }

            var order = await _context.Orders.FindAsync(id);

            if (order == null)
                return HttpNotFound();

            var userId = User.Identity.GetUserId();

            if (order.UserId != userId && !User.IsInRole("Admin") && !User.IsInRole("Manager"))
                return new HttpUnauthorizedResult();

            if (order.Status == OrderStatus.Paid)
            {
                TempData["Success"] = "This order is already paid.";
                return RedirectToAction("Receipt", new { id = order.Id });
            }

            if (order.Status != OrderStatus.Pending && order.Status != OrderStatus.Confirmed)
            {
                TempData["Error"] = "This order cannot be paid.";
                return RedirectToAction("Details", "Order", new { id });
            }

            if (paymentMethod == "Credit Card")
            {
                StripeConfiguration.ApiKey = System.Configuration.ConfigurationManager.AppSettings["StripeSecretKey"];

                var domain = Request.Url.GetLeftPart(UriPartial.Authority);
                var successUrl = domain + Url.Action("PaymentSuccess", "ShoppingCart", new { id = order.Id }) + "?session_id={CHECKOUT_SESSION_ID}";
                var cancelUrl = domain + Url.Action("PaymentCancel", "ShoppingCart", new { id = order.Id });

                var options = new Stripe.Checkout.SessionCreateOptions
                {
                    Mode = "payment",
                    SuccessUrl = successUrl,
                    CancelUrl = cancelUrl,
                    ClientReferenceId = order.Id.ToString(),
                    PaymentMethodTypes = new List<string> { "card" },
                    Metadata = new Dictionary<string, string>
                    {
                        { "orderId", order.Id.ToString() },
                        { "orderNumber", order.OrderNumber },
                        { "userId", order.UserId }
                    },
                    LineItems = new List<Stripe.Checkout.SessionLineItemOptions>
                    {
                        new Stripe.Checkout.SessionLineItemOptions
                        {
                            Quantity = 1,
                            PriceData = new Stripe.Checkout.SessionLineItemPriceDataOptions
                            {
                                Currency = "zar",
                                UnitAmount = (long)(order.TotalAmount * 100m),
                                ProductData = new Stripe.Checkout.SessionLineItemPriceDataProductDataOptions
                                {
                                    Name = $"Order #{order.OrderNumber}"
                                }
                            }
                        }
                    }
                };

                StripeConfiguration.ApiKey = System.Configuration.ConfigurationManager.AppSettings["StripeSecretKey"];

                var service = new Stripe.Checkout.SessionService();
                var session = service.Create(options);

                order.PaymentMethod = paymentMethod;
                order.PaymentTransactionId = session.Id;
                await _context.SaveChangesAsync();

                return Redirect(session.Url);
            }

            using (var dbTransaction = _context.Database.BeginTransaction())
            {
                try
                {
                    order.PaymentMethod = paymentMethod;
                    order.PaymentTransactionId = "OFFLINE-" + Guid.NewGuid().ToString().Substring(0, 8).ToUpper();
                    order.Status = OrderStatus.Paid;
                    order.FulfilledDate = DateTime.Now;

                    _context.OrderStatusHistories.Add(new OrderStatusHistory
                    {
                        OrderId = order.Id,
                        Status = OrderStatus.Paid,
                        Note = $"Payment via {paymentMethod}",
                        ChangedByUserId = order.UserId,
                        ChangedAt = DateTime.Now
                    });

                    await _context.SaveChangesAsync();
                    dbTransaction.Commit();

                    TempData["Success"] = "Payment recorded successfully!";
                    return RedirectToAction("Details", "Order", new { id });
                }
                catch
                {
                    dbTransaction.Rollback();
                    TempData["Error"] = "Payment failed.";
                    return RedirectToAction("Payment", new { id = order.Id });
                }
            }
        }

        // =========================
        // STRIPE WEBHOOK
        // =========================
        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult> StripeWebhook()
        {
            var json = new System.IO.StreamReader(Request.InputStream).ReadToEnd();
            var signatureHeader = Request.Headers["Stripe-Signature"];
            var webhookSecret = System.Configuration.ConfigurationManager.AppSettings["StripeWebhookSecret"];

            try
            {
                var stripeEvent = EventUtility.ConstructEvent(json, signatureHeader, webhookSecret);

                if (stripeEvent.Type == "checkout.session.completed")
                {
                    var session = stripeEvent.Data.Object as Stripe.Checkout.Session;

                    if (session != null && session.Metadata != null && session.Metadata.ContainsKey("orderId"))
                    {
                        int orderId;
                        if (int.TryParse(session.Metadata["orderId"], out orderId))
                        {
                            var order = await _context.Orders.FindAsync(orderId);

                            if (order != null && order.Status != OrderStatus.Paid)
                            {
                                using (var dbTransaction = _context.Database.BeginTransaction())
                                {
                                    try
                                    {
                                        order.Status = OrderStatus.Paid;
                                        order.PaymentMethod = "Credit Card";
                                        order.PaymentTransactionId = session.PaymentIntentId ?? session.Id;
                                        order.FulfilledDate = DateTime.Now;

                                        _context.OrderStatusHistories.Add(new OrderStatusHistory
                                        {
                                            OrderId = order.Id,
                                            Status = OrderStatus.Paid,
                                            Note = "Stripe Checkout payment completed.",
                                            ChangedByUserId = order.UserId,
                                            ChangedAt = DateTime.Now
                                        });

                                        await _context.SaveChangesAsync();
                                        dbTransaction.Commit();
                                    }
                                    catch
                                    {
                                        dbTransaction.Rollback();
                                        return new HttpStatusCodeResult(500);
                                    }
                                }
                            }
                        }
                    }
                }

                return new HttpStatusCodeResult(200);
            }
            catch
            {
                return new HttpStatusCodeResult(400);
            }
        }

        // =========================
        // GET: /ShoppingCart/PaymentSuccess
        // =========================
        [Authorize]
        public async Task<ActionResult> PaymentSuccess(int id, string session_id)
        {
            var order = await _context.Orders.FindAsync(id);

            if (order == null)
                return HttpNotFound();

            var userId = User.Identity.GetUserId();

            if (order.UserId != userId && !User.IsInRole("Admin") && !User.IsInRole("Manager"))
                return new HttpUnauthorizedResult();

            TempData["Success"] = "Payment submitted successfully.";
            return RedirectToAction("Details", "Order", new { id });
        }

        // =========================
        // POST: /ShoppingCart/ClearCart
        // =========================
        [HttpPost]
        public ActionResult ClearCart()
        {
            SaveCart(new ShoppingCart());
            return Json(new { success = true, message = "Cart cleared" });
        }

        private string GenerateOrderNumber()
        {
            return $"ORD-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}";
        }

        public ActionResult PaymentCancel(int id)
        {
            TempData["Error"] = "Payment cancelled.";
            return RedirectToAction("Payment", new { id });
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