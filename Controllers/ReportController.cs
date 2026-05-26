// Controllers/ReportController.cs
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
    [Authorize(Roles = "Admin,Manager")]
    public class ReportController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReportController()
        {
            _context = new ApplicationDbContext();
        }

        // GET: /Report/Index
        public ActionResult Index()
        {
            var viewModel = new ReportFilterViewModel
            {
                StartDate = DateTime.Now.AddMonths(-1),
                EndDate = DateTime.Now
            };

            return View(viewModel);
        }

        // POST: /Report/Sales
        // Add to ReportController.cs

        public async Task<ActionResult> Sales(ReportFilterViewModel model)
        {
            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                .Include(o => o.OrderItems.Select(oi => oi.Product))
                .Where(o => o.OrderDate >= model.StartDate && o.OrderDate <= model.EndDate && o.Status == OrderStatus.Delivered)
                .ToListAsync();

            var viewModel = new SalesReportViewModel
            {
                StartDate = model.StartDate,
                EndDate = model.EndDate,
                TotalSales = orders.Sum(o => o.TotalAmount),
                TotalOrders = orders.Count,
                AverageOrderValue = orders.Count > 0 ? orders.Sum(o => o.TotalAmount) / orders.Count : 0,
                DailySales = orders.GroupBy(o => o.OrderDate.Date).Select(g => new DailySales { Date = g.Key, OrderCount = g.Count(), Revenue = g.Sum(o => o.TotalAmount) }).OrderBy(d => d.Date).ToList(),
                TopProducts = orders.SelectMany(o => o.OrderItems).GroupBy(oi => oi.Product).Select(g => new TopProduct { ProductName = g.Key.Name, QuantitySold = g.Sum(oi => oi.Quantity), Revenue = g.Sum(oi => oi.TotalPrice) }).OrderByDescending(p => p.Revenue).Take(10).ToList()
            };

            return View(viewModel);
        }

        public async Task<ActionResult> Inventory(ReportFilterViewModel model)
        {
            var batches = await _context.InventoryBatches.Include(b => b.Product).ToListAsync();
            var viewModel = new InventoryReportViewModel
            {
                TotalProducts = batches.Select(b => b.ProductId).Distinct().Count(),
                TotalStockUnits = batches.Sum(b => b.Quantity),
                TotalInventoryValue = batches.Sum(b => b.Quantity * b.PurchasePrice),
                LowStockCount = batches.Count(b => (b.Quantity - b.ReservedQuantity) < 10 && b.ExpiryDate > DateTime.Now),
                ExpiringWithin30Days = batches.Count(b => b.ExpiryDate > DateTime.Now && b.ExpiryDate <= DateTime.Now.AddDays(30)),
                ExpiredCount = batches.Count(b => b.ExpiryDate < DateTime.Now),
                InventoryItems = batches.Select(b => new InventoryItemReport
                {
                    ProductName = b.Product.Name,
                    BatchNumber = b.BatchNumber,
                    Quantity = b.Quantity,
                    ExpiryDate = b.ExpiryDate,
                    DaysToExpiry = (int)(b.ExpiryDate - DateTime.Now).TotalDays,
                    PurchasePrice = b.PurchasePrice,
                    TotalValue = b.Quantity * b.PurchasePrice
                }).OrderByDescending(i => i.TotalValue).ToList()
            };
            return View(viewModel);
        }

        public async Task<ActionResult> Expiry(ReportFilterViewModel model)
        {
            var batches = await _context.InventoryBatches.Include(b => b.Product)
                .Where(b => b.ExpiryDate >= model.StartDate && b.ExpiryDate <= model.EndDate)
                .OrderBy(b => b.ExpiryDate)
                .Select(b => new InventoryItemReport
                {
                    ProductName = b.Product.Name,
                    BatchNumber = b.BatchNumber,
                    Quantity = b.Quantity,
                    ExpiryDate = b.ExpiryDate,
                    DaysToExpiry = (int)(b.ExpiryDate - DateTime.Now).TotalDays,
                    PurchasePrice = b.PurchasePrice,
                    TotalValue = b.Quantity * b.PurchasePrice
                }).ToListAsync();
            return View(batches);
        }

        public async Task<ActionResult> Customer(ReportFilterViewModel model)
        {
            var customers = await _context.Users.Where(u => u.CreatedAt >= model.StartDate && u.CreatedAt <= model.EndDate).ToListAsync();
            var orders = await _context.Orders.Include(o => o.User).Where(o => o.OrderDate >= model.StartDate && o.OrderDate <= model.EndDate).ToListAsync();
            var customerReport = customers.Select(c => new
            {
                Customer = c,
                TotalOrders = orders.Count(o => o.UserId == c.Id),
                TotalSpent = orders.Where(o => o.UserId == c.Id && o.Status == OrderStatus.Delivered).Sum(o => (decimal?)o.TotalAmount) ?? 0
            }).OrderByDescending(c => c.TotalSpent).ToList();
            return View(customerReport);
        }

        public async Task<JsonResult> GetTotalOrders() => Json(await _context.Orders.CountAsync(), JsonRequestBehavior.AllowGet);
        public async Task<JsonResult> GetTotalCustomers() => Json(await _context.Users.CountAsync(), JsonRequestBehavior.AllowGet);
        public async Task<JsonResult> GetTotalRevenue() => Json(await _context.Orders.Where(o => o.Status == OrderStatus.Delivered).SumAsync(o => (decimal?)o.TotalAmount) ?? 0, JsonRequestBehavior.AllowGet);
        public async Task<JsonResult> GetTotalProducts() => Json(await _context.Products.CountAsync(p => p.IsActive), JsonRequestBehavior.AllowGet);

        // GET: /Report/ExportSales
        public async Task<ActionResult> ExportSales(DateTime startDate, DateTime endDate)
        {
            var orders = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                .Include(o => o.OrderItems.Select(oi => oi.Product))
                .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate && o.Status == OrderStatus.Delivered)
                .OrderBy(o => o.OrderDate)
                .ToListAsync();

            // Create CSV
            var csv = new System.Text.StringBuilder();
            csv.AppendLine("Order Number,Order Date,Customer,Total Amount,Items");

            foreach (var order in orders)
            {
                var items = string.Join("; ", order.OrderItems.Select(oi => $"{oi.Product.Name} x{oi.Quantity}"));
                csv.AppendLine($"\"{order.OrderNumber}\",{order.OrderDate:yyyy-MM-dd},\"{order.User.FirstName} {order.User.LastName}\",{order.TotalAmount:C},\"{items}\"");
            }

            var fileName = $"Sales_Report_{startDate:yyyyMMdd}_{endDate:yyyyMMdd}.csv";
            return File(System.Text.Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", fileName);
        }

        // GET: /Report/ExportInventory
        public async Task<ActionResult> ExportInventory()
        {
            var batches = await _context.InventoryBatches
                .Include(b => b.Product)
                .Select(b => new
                {
                    ProductName = b.Product.Name,
                    BatchNumber = b.BatchNumber,
                    Quantity = b.Quantity,
                    Available = b.Quantity - b.ReservedQuantity,
                    ExpiryDate = b.ExpiryDate,
                    PurchasePrice = b.PurchasePrice,
                    TotalValue = b.Quantity * b.PurchasePrice
                })
                .ToListAsync();

            var csv = new System.Text.StringBuilder();
            csv.AppendLine("Product Name,Batch Number,Quantity,Available,Expiry Date,Purchase Price,Total Value");

            foreach (var batch in batches)
            {
                csv.AppendLine($"\"{batch.ProductName}\",{batch.BatchNumber},{batch.Quantity},{batch.Available},{batch.ExpiryDate:yyyy-MM-dd},{batch.PurchasePrice:C},{batch.TotalValue:C}");
            }

            return File(System.Text.Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", $"Inventory_Report_{DateTime.Now:yyyyMMdd}.csv");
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