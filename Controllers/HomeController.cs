// Controllers/HomeController.cs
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
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController()
        {
            _context = new ApplicationDbContext();
        }

        // GET: /Home/Index
        public async Task<ActionResult> Index()
        {
            // Get featured products
            var featuredProducts = await _context.Products
                .Where(p => p.IsActive)
                .OrderBy(p => p.Name)
                .Take(8)
                .ToListAsync();

            return View(featuredProducts);
        }

        // GET: /Home/Dashboard
        [Authorize]
        public ActionResult Dashboard()
        {
            if (User.IsInRole("Admin") || User.IsInRole("Manager"))
            {
                return RedirectToAction("AdminDashboard");
            }
            else if (User.IsInRole("Pharmacist"))
            {
                return RedirectToAction("PharmacistDashboard");
            }
            else
            {
                return RedirectToAction("CustomerDashboard");
            }
        }

        // GET: /Home/AdminDashboard
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult> AdminDashboard()
        {
            var today = DateTime.Now.Date;
            var weekAgo = DateTime.Now.AddDays(-7);
            var monthAgo = DateTime.Now.AddMonths(-1);

            var viewModel = new AdminDashboardViewModel
            {
                TotalCustomers = await _context.Users.CountAsync(),
                TotalOrders = await _context.Orders.CountAsync(),
                PendingPrescriptions = await _context.Prescriptions.CountAsync(p => p.Status == PrescriptionStatus.Pending),
                PendingTickets = await _context.SupportTickets.CountAsync(t => t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress),
                TodayRevenue = await _context.Orders.Where(o => DbFunctions.TruncateTime(o.OrderDate) == today && o.Status == OrderStatus.Delivered).SumAsync(o => (decimal?)o.TotalAmount) ?? 0,
                WeekRevenue = await _context.Orders.Where(o => o.OrderDate >= weekAgo && o.Status == OrderStatus.Delivered).SumAsync(o => (decimal?)o.TotalAmount) ?? 0,
                MonthRevenue = await _context.Orders.Where(o => o.OrderDate >= monthAgo && o.Status == OrderStatus.Delivered).SumAsync(o => (decimal?)o.TotalAmount) ?? 0,
                LowStockAlerts = await _context.InventoryBatches
                    .Include(b => b.Product)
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
                        DaysToExpiry = DbFunctions.DiffDays(DateTime.Now, b.ExpiryDate) ?? 0,
                        IsExpired = b.ExpiryDate < DateTime.Now,
                        IsLowStock = (b.Quantity - b.ReservedQuantity) < 10
                    })
                    .ToListAsync(),
                RecentOrders = await _context.Orders
                    .Include(o => o.User)
                    .OrderByDescending(o => o.OrderDate)
                    .Take(10)
                    .Select(o => new RecentOrder
                    {
                        OrderId = o.Id,
                        OrderNumber = o.OrderNumber,
                        CustomerName = o.User.FirstName + " " + o.User.LastName,
                        Amount = o.TotalAmount,
                        Status = o.Status.ToString(),
                        OrderDate = o.OrderDate
                    })
                    .ToListAsync(),
                RecentTickets = await _context.SupportTickets
                    .Include(t => t.User)
                    .OrderByDescending(t => t.CreatedAt)
                    .Take(10)
                    .Select(t => new RecentTicket
                    {
                        TicketId = t.Id,
                        TicketNumber = t.TicketNumber,
                        CustomerName = t.User.FirstName + " " + t.User.LastName,
                        Subject = t.Subject,
                        Status = t.Status.ToString(),
                        CreatedAt = t.CreatedAt
                    })
                    .ToListAsync()
            };

            return View(viewModel);
        }

        // GET: /Home/PharmacistDashboard
        [Authorize(Roles = "Pharmacist")]
        public async Task<ActionResult> PharmacistDashboard()
        {
            var today = DateTime.Now.Date;
            var pendingPrescriptions = await _context.Prescriptions.CountAsync(p => p.Status == PrescriptionStatus.Pending);
            var todayFulfilledOrders = await _context.Orders.CountAsync(o => o.FulfilledDate.HasValue && DbFunctions.TruncateTime(o.FulfilledDate) == today);
            var lowStockItems = await _context.InventoryBatches.CountAsync(b => (b.Quantity - b.ReservedQuantity) < 10 && b.ExpiryDate > DateTime.Now);
            var pendingTickets = await _context.SupportTickets.CountAsync(t => t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress);

            ViewBag.PendingPrescriptions = pendingPrescriptions;
            ViewBag.TodayFulfilledOrders = todayFulfilledOrders;
            ViewBag.LowStockItems = lowStockItems;
            ViewBag.PendingTickets = pendingTickets;

            return View();
        }

        // GET: /Home/CustomerDashboard
        [Authorize]
        public async Task<ActionResult> CustomerDashboard()
        {
            var userId = User.Identity.GetUserId();
            // Fix for the error CS1503: Argument 2: cannot convert from 'string' to 'System.Threading.CancellationToken'
            // The issue is with the line: var user = await _context.Users.MinAsync(userId);
            // MinAsync expects a selector function, not a string. Correcting the code to fetch the user by ID.

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);

            var viewModel = new CustomerDashboardViewModel
            {
                User = user,
                RecentPrescriptions = await _context.Prescriptions
                    .Where(p => p.UserId == userId)
                    .OrderByDescending(p => p.UploadedAt)
                    .Take(5)
                    .ToListAsync(),
                RecentOrders = await _context.Orders
                    .Where(o => o.UserId == userId)
                    .OrderByDescending(o => o.OrderDate)
                    .Take(5)
                    .ToListAsync(),
                RecentTickets = await _context.SupportTickets
                    .Where(t => t.UserId == userId)
                    .OrderByDescending(t => t.CreatedAt)
                    .Take(5)
                    .ToListAsync(),
                ActivePrescriptionsCount = await _context.Prescriptions.CountAsync(p => p.UserId == userId && p.Status == PrescriptionStatus.Approved),
                PendingOrdersCount = await _context.Orders.CountAsync(o => o.UserId == userId && o.Status != OrderStatus.Delivered && o.Status != OrderStatus.Cancelled),
                OpenTicketsCount = await _context.SupportTickets.CountAsync(t => t.UserId == userId && t.Status != TicketStatus.Closed)
            };

            return View(viewModel);
        }

        // Add these actions to HomeController.cs

        // GET: /Home/GetTodayStats
        public async Task<JsonResult> GetTodayStats()
        {
            var today = DateTime.Now.Date;
            var userId = User.Identity.GetUserId();

            var todayPrescriptions = await _context.Prescriptions
                .CountAsync(p => p.UserId == userId && p.UploadedAt.Date == today);

            var todayOrders = await _context.Orders
                .CountAsync(o => o.UserId == userId && o.OrderDate.Date == today);

            var totalOrders = await _context.Orders
                .CountAsync(o => o.UserId == userId && o.Status != OrderStatus.Cancelled);

            var deliveredOrders = await _context.Orders
                .CountAsync(o => o.UserId == userId && o.Status == OrderStatus.Delivered);

            var completionRate = totalOrders > 0 ? (deliveredOrders * 100 / totalOrders) : 0;

            return Json(new { todayPrescriptions, todayOrders, completionRate }, JsonRequestBehavior.AllowGet);
        }

        // GET: /Home/GetRevenueStats
        public async Task<JsonResult> GetRevenueStats()
        {
            var today = DateTime.Now.Date;
            var weekAgo = DateTime.Now.AddDays(-7);
            var monthAgo = DateTime.Now.AddMonths(-1);

            var todayRevenue = await _context.Orders
                .Where(o => o.OrderDate.Date == today && o.Status == OrderStatus.Delivered)
                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0;

            var weekRevenue = await _context.Orders
                .Where(o => o.OrderDate >= weekAgo && o.Status == OrderStatus.Delivered)
                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0;

            var monthRevenue = await _context.Orders
                .Where(o => o.OrderDate >= monthAgo && o.Status == OrderStatus.Delivered)
                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0;

            return Json(new { todayRevenue, weekRevenue, monthRevenue }, JsonRequestBehavior.AllowGet);
        }

        // GET: /Home/About
        public ActionResult About()
        {
            ViewBag.Message = "Your application description page.";
            return View();
        }

        // GET: /Home/Contact
        public ActionResult Contact()
        {
            ViewBag.Message = "Your contact page.";
            return View();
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