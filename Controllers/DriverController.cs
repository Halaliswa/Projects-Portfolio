// Controllers/DriverController.cs
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using ScalaPharmacy.Models;

namespace ScalaPharmacy.Controllers
{
    [Authorize(Roles = "Driver,Admin,Manager")]
    public class DriverController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DriverController()
        {
            _context = new ApplicationDbContext();
        }

        public async Task<ActionResult> Dashboard()
        {
            var driver = await GetLoggedInDriver();

            if (driver == null)
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            return View();
        }

        private async Task<Driver> GetLoggedInDriver()
        {
            var userId = User.Identity.GetUserId();

            return await _context.Drivers
                .Include(d => d.Employee)
                .FirstOrDefaultAsync(d => d.Employee.UserId == userId);
        }

        [HttpGet]
        public async Task<JsonResult> GetDriverStats()
        {
            var driver = await GetLoggedInDriver();

            if (driver == null)
            {
                return Json(new { success = false, message = "Driver not found." }, JsonRequestBehavior.AllowGet);
            }

            var today = DateTime.Today;

            var todayDeliveries = await _context.DeliveryAssignments
                .CountAsync(d => d.DriverId == driver.Id &&
                                 d.DeliveredAt.HasValue &&
                                 d.DeliveredAt.Value >= today);

            var totalEarnings = await _context.DeliveryAssignments
                .Where(d => d.DriverId == driver.Id && d.Status == DeliveryStatus.Delivered)
                .SumAsync(d => (decimal?)d.DeliveryFee) ?? 0;

            var completedDeliveries = await _context.DeliveryAssignments
                .CountAsync(d => d.DriverId == driver.Id && d.Status == DeliveryStatus.Delivered);

            var totalKm = await _context.DeliveryAssignments
                .Where(d => d.DriverId == driver.Id && d.Status == DeliveryStatus.Delivered)
                .SumAsync(d => (decimal?)d.DistanceKm) ?? 0;

            var activeDeliveries = await _context.DeliveryAssignments
                .CountAsync(d => d.DriverId == driver.Id &&
                                 d.Status != DeliveryStatus.Delivered &&
                                 d.Status != DeliveryStatus.Cancelled &&
                                 d.Status != DeliveryStatus.Failed);

            return Json(new
            {
                success = true,
                todayDeliveries,
                totalEarnings,
                completedDeliveries,
                kmDriven = totalKm,
                activeDeliveries,
                status = driver.Status.ToString(),
                isOnline = driver.IsOnline,
                latitude = driver.CurrentLatitude,
                longitude = driver.CurrentLongitude,
                lastLocationUpdatedAt = driver.LastLocationUpdatedAt?.ToString("dd MMM yyyy HH:mm")
            }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public async Task<JsonResult> GetCurrentDelivery()
        {
            var driver = await GetLoggedInDriver();

            if (driver == null)
            {
                return Json(null, JsonRequestBehavior.AllowGet);
            }

            var currentDelivery = await _context.DeliveryAssignments
                .Include(d => d.Order)
                .Include(d => d.Order.User)
                .Where(d => d.DriverId == driver.Id &&
                            (d.Status == DeliveryStatus.PickedUp ||
                             d.Status == DeliveryStatus.OutForDelivery))
                .OrderByDescending(d => d.AssignedAt)
                .FirstOrDefaultAsync();

            if (currentDelivery == null)
            {
                return Json(null, JsonRequestBehavior.AllowGet);
            }

            return Json(ToDeliveryJson(currentDelivery, driver), JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public async Task<JsonResult> GetPendingDeliveries()
        {
            var driver = await GetLoggedInDriver();

            if (driver == null)
            {
                return Json(new List<object>(), JsonRequestBehavior.AllowGet);
            }

            var pendingDeliveries = await _context.DeliveryAssignments
                .Include(d => d.Order)
                .Include(d => d.Order.User)
                .Where(d => d.DriverId == driver.Id && d.Status == DeliveryStatus.Assigned)
                .OrderBy(d => d.AssignedAt)
                .ToListAsync();

            var result = pendingDeliveries
                .Select(d => ToDeliveryJson(d, driver))
                .ToList();

            return Json(result, JsonRequestBehavior.AllowGet);
        }

        private object ToDeliveryJson(DeliveryAssignment delivery, Driver driver)
        {
            var order = delivery.Order;
            var customer = order.User;

            var address = $"{order.DeliveryAddress}, {order.DeliveryCity}, {order.DeliveryPostalCode}";

            return new
            {
                DeliveryId = delivery.Id,
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                CustomerName = customer.FirstName + " " + customer.LastName,
                CustomerPhone = customer.PhoneNumber,
                DeliveryAddress = address,
                RawDeliveryAddress = order.DeliveryAddress,
                DeliveryCity = order.DeliveryCity,
                DeliveryPostalCode = order.DeliveryPostalCode,
                Status = delivery.Status.ToString(),
                DeliveryFee = delivery.DeliveryFee,
                DistanceKm = delivery.DistanceKm,
                AssignedAt = delivery.AssignedAt.ToString("dd MMM yyyy HH:mm"),
                PickedUpAt = delivery.PickedUpAt?.ToString("dd MMM yyyy HH:mm"),
                OutForDeliveryAt = delivery.OutForDeliveryAt?.ToString("dd MMM yyyy HH:mm"),
                DeliveredAt = delivery.DeliveredAt?.ToString("dd MMM yyyy HH:mm"),
                DriverLatitude = driver.CurrentLatitude,
                DriverLongitude = driver.CurrentLongitude,
                MapUrl = BuildGoogleMapsUrl(driver.CurrentLatitude, driver.CurrentLongitude, address)
            };
        }

        private string BuildGoogleMapsUrl(double? latitude, double? longitude, string destinationAddress)
        {
            var destination = Uri.EscapeDataString(destinationAddress ?? "");

            if (latitude.HasValue && longitude.HasValue)
            {
                return $"https://www.google.com/maps/dir/?api=1&origin={latitude.Value},{longitude.Value}&destination={destination}&travelmode=driving";
            }

            return $"https://www.google.com/maps/search/?api=1&query={destination}";
        }

        [HttpPost]
        public async Task<JsonResult> UpdateLocation(double latitude, double longitude)
        {
            var driver = await GetLoggedInDriver();

            if (driver == null)
            {
                return Json(new { success = false, message = "Driver not found." });
            }

            if (latitude < -90 || latitude > 90 || longitude < -180 || longitude > 180)
            {
                return Json(new { success = false, message = "Invalid GPS coordinates." });
            }

            driver.CurrentLatitude = latitude;
            driver.CurrentLongitude = longitude;
            driver.LastLocationUpdatedAt = DateTime.Now;
            driver.IsOnline = true;

            if (driver.Status == DriverStatus.Offline)
            {
                driver.Status = DriverStatus.Available;
            }

            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                message = "GPS location updated.",
                latitude,
                longitude,
                updatedAt = DateTime.Now.ToString("HH:mm:ss")
            });
        }

        [HttpPost]
        public async Task<JsonResult> ToggleDriverStatus()
        {
            var driver = await GetLoggedInDriver();

            if (driver == null)
            {
                return Json(new { success = false, message = "Driver not found." });
            }

            var hasActiveDelivery = await _context.DeliveryAssignments
                .AnyAsync(d => d.DriverId == driver.Id &&
                               (d.Status == DeliveryStatus.PickedUp ||
                                d.Status == DeliveryStatus.OutForDelivery));

            if (hasActiveDelivery)
            {
                return Json(new
                {
                    success = false,
                    message = "You cannot go offline while you have an active delivery."
                });
            }

            if (driver.Status == DriverStatus.Available)
            {
                driver.Status = DriverStatus.Offline;
                driver.IsOnline = false;
            }
            else
            {
                driver.Status = DriverStatus.Available;
                driver.IsOnline = true;
            }

            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                message = $"Status updated to {driver.Status}",
                status = driver.Status.ToString(),
                isOnline = driver.IsOnline
            });
        }

        [HttpPost]
        public async Task<JsonResult> AcceptDelivery(int deliveryId)
        {
            var driver = await GetLoggedInDriver();

            if (driver == null)
            {
                return Json(new { success = false, message = "Driver not found." });
            }

            var delivery = await _context.DeliveryAssignments
                .Include(d => d.Order)
                .FirstOrDefaultAsync(d => d.Id == deliveryId);

            if (delivery == null)
            {
                return Json(new { success = false, message = "Delivery not found." });
            }

            if (delivery.DriverId != driver.Id)
            {
                return Json(new { success = false, message = "This delivery is not assigned to you." });
            }

            if (delivery.Status != DeliveryStatus.Assigned)
            {
                return Json(new { success = false, message = "This delivery cannot be accepted now." });
            }

            delivery.Status = DeliveryStatus.PickedUp;
            delivery.PickedUpAt = DateTime.Now;
            delivery.UpdatedAt = DateTime.Now;

            if (driver.CurrentLatitude.HasValue && driver.CurrentLongitude.HasValue)
            {
                delivery.PickupLatitude = driver.CurrentLatitude;
                delivery.PickupLongitude = driver.CurrentLongitude;
            }

            driver.Status = DriverStatus.OnDelivery;
            driver.IsOnline = true;

            delivery.Order.Status = OrderStatus.Dispatched;

            _context.OrderStatusHistories.Add(new OrderStatusHistory
            {
                OrderId = delivery.OrderId,
                Status = OrderStatus.Dispatched,
                Note = "Driver accepted and picked up the order.",
                ChangedByUserId = User.Identity.GetUserId(),
                ChangedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Delivery accepted and marked as picked up." });
        }

        [HttpPost]
        public async Task<JsonResult> MarkOutForDelivery(int deliveryId)
        {
            var driver = await GetLoggedInDriver();

            if (driver == null)
            {
                return Json(new { success = false, message = "Driver not found." });
            }

            var delivery = await _context.DeliveryAssignments
                .Include(d => d.Order)
                .FirstOrDefaultAsync(d => d.Id == deliveryId);

            if (delivery == null)
            {
                return Json(new { success = false, message = "Delivery not found." });
            }

            if (delivery.DriverId != driver.Id)
            {
                return Json(new { success = false, message = "This delivery is not assigned to you." });
            }

            if (delivery.Status != DeliveryStatus.PickedUp)
            {
                return Json(new { success = false, message = "You must accept/pick up this delivery first." });
            }

            delivery.Status = DeliveryStatus.OutForDelivery;
            delivery.OutForDeliveryAt = DateTime.Now;
            delivery.UpdatedAt = DateTime.Now;

            driver.Status = DriverStatus.OnDelivery;
            driver.IsOnline = true;

            _context.OrderStatusHistories.Add(new OrderStatusHistory
            {
                OrderId = delivery.OrderId,
                Status = OrderStatus.Dispatched,
                Note = "Driver is out for delivery.",
                ChangedByUserId = User.Identity.GetUserId(),
                ChangedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Marked as out for delivery." });
        }

        [HttpPost]
        public async Task<JsonResult> MarkDelivered(
     int deliveryId,
     string deliveryCode,
     string customerName,
     string signature,
     double? latitude,
     double? longitude)
        {
            var driver = await GetLoggedInDriver();

            if (driver == null)
            {
                return Json(new { success = false, message = "Driver not found." });
            }

            if (string.IsNullOrWhiteSpace(deliveryCode))
            {
                return Json(new { success = false, message = "Delivery code is required." });
            }

            if (string.IsNullOrWhiteSpace(customerName))
            {
                return Json(new { success = false, message = "Receiver name is required." });
            }

            if (string.IsNullOrWhiteSpace(signature))
            {
                return Json(new { success = false, message = "Receiver signature is required." });
            }

            var delivery = await _context.DeliveryAssignments
                .Include(d => d.Order)
                .FirstOrDefaultAsync(d => d.Id == deliveryId);

            if (delivery == null)
            {
                return Json(new { success = false, message = "Delivery not found." });
            }

            if (delivery.DriverId != driver.Id)
            {
                return Json(new { success = false, message = "This delivery is not assigned to you." });
            }

            if (delivery.Status != DeliveryStatus.OutForDelivery)
            {
                return Json(new { success = false, message = "Delivery must be out for delivery before it can be marked delivered." });
            }

            var enteredCode = deliveryCode.Trim().ToUpper();
            var correctCode = (delivery.DeliveryCode ?? "").Trim().ToUpper();

            if (string.IsNullOrWhiteSpace(correctCode))
            {
                return Json(new { success = false, message = "Delivery code was not generated for this order." });
            }

            if (enteredCode != correctCode)
            {
                return Json(new { success = false, message = "Invalid delivery code. Please ask the customer for the correct code." });
            }

            var deliveredAt = DateTime.Now;

            delivery.Status = DeliveryStatus.Delivered;
            delivery.DeliveredAt = deliveredAt;
            delivery.UpdatedAt = deliveredAt;
            delivery.ReceiverName = customerName;
            delivery.ReceiverSignature = signature;
            delivery.DeliveryNotes = $"Delivered to {customerName}. Signature: {signature}";

            if (latitude.HasValue && longitude.HasValue)
            {
                delivery.DeliveryLatitude = latitude;
                delivery.DeliveryLongitude = longitude;

                driver.CurrentLatitude = latitude;
                driver.CurrentLongitude = longitude;
                driver.LastLocationUpdatedAt = deliveredAt;
            }
            else if (driver.CurrentLatitude.HasValue && driver.CurrentLongitude.HasValue)
            {
                delivery.DeliveryLatitude = driver.CurrentLatitude;
                delivery.DeliveryLongitude = driver.CurrentLongitude;
            }

            var order = delivery.Order;
            order.Status = OrderStatus.Delivered;
            order.DeliveredDate = deliveredAt;
            order.ActualDeliveryDate = deliveredAt;

            driver.Status = DriverStatus.Available;
            driver.IsOnline = true;

            _context.OrderStatusHistories.Add(new OrderStatusHistory
            {
                OrderId = order.Id,
                Status = OrderStatus.Delivered,
                Note = $"Order delivered by driver. Received by: {customerName}",
                ChangedByUserId = User.Identity.GetUserId(),
                ChangedAt = deliveredAt
            });

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Delivery completed successfully." });
        }

        [HttpPost]
        public async Task<JsonResult> ReportDeliveryIssue(int deliveryId, string issue)
        {
            var driver = await GetLoggedInDriver();

            if (driver == null)
            {
                return Json(new { success = false, message = "Driver not found." });
            }

            if (string.IsNullOrWhiteSpace(issue))
            {
                return Json(new { success = false, message = "Please describe the issue." });
            }

            var delivery = await _context.DeliveryAssignments
                .Include(d => d.Order)
                .FirstOrDefaultAsync(d => d.Id == deliveryId);

            if (delivery == null)
            {
                return Json(new { success = false, message = "Delivery not found." });
            }

            if (delivery.DriverId != driver.Id)
            {
                return Json(new { success = false, message = "This delivery is not assigned to you." });
            }

            delivery.Status = DeliveryStatus.Failed;
            delivery.FailureReason = issue;
            delivery.UpdatedAt = DateTime.Now;

            driver.Status = DriverStatus.Available;

            _context.OrderStatusHistories.Add(new OrderStatusHistory
            {
                OrderId = delivery.OrderId,
                Status = OrderStatus.Dispatched,
                Note = "Delivery failed. Reason: " + issue,
                ChangedByUserId = User.Identity.GetUserId(),
                ChangedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Issue reported. Management has been notified." });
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