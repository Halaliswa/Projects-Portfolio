using System;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using ScalaPharmacy.Models;

namespace ScalaPharmacy.Controllers
{
    [Authorize(Roles = "Admin,Manager")]
    public class PayrollController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PayrollController()
        {
            _context = new ApplicationDbContext();
        }

        // GET: /Payroll
        public async Task<ActionResult> Index(int? year, int? month)
        {
            var targetYear = year ?? DateTime.Today.Year;
            var targetMonth = month ?? DateTime.Today.Month;

            var payrolls = await _context.Payrolls
                .Include(p => p.Employee)
                .Where(p => p.Year == targetYear && p.Month == targetMonth)
                .OrderBy(p => p.Employee.FirstName)
                .ToListAsync();

            ViewBag.Year = targetYear;
            ViewBag.Month = targetMonth;
            ViewBag.MonthName = new DateTime(targetYear, targetMonth, 1).ToString("MMMM yyyy");

            return View(payrolls);
        }

        // GET: /Payroll/Generate
        public async Task<ActionResult> Generate()
        {
            ViewBag.Employees = new SelectList(
                await _context.Employees
                    .Where(e => e.Status == EmploymentStatus.Active)
                    .OrderBy(e => e.FirstName)
                    .ToListAsync(),
                "Id",
                "FirstName"
            );

            return View(new Payroll
            {
                Year = DateTime.Today.Year,
                Month = DateTime.Today.Month
            });
        }

        // POST: /Payroll/Generate
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Generate(Payroll model)
        {
            ModelState.Remove("Employee");
            ModelState.Remove("Status");
            ModelState.Remove("CreatedAt");
            ModelState.Remove("ProcessedAt");
            ModelState.Remove("PaidAt");
            ModelState.Remove("ProcessedBy");
            ModelState.Remove("PaymentReference");
            ModelState.Remove("BankReference");

            var employee = await _context.Employees.FindAsync(model.EmployeeId);

            if (employee == null)
                ModelState.AddModelError("EmployeeId", "Employee not found.");

            var exists = await _context.Payrolls.AnyAsync(p =>
                p.EmployeeId == model.EmployeeId &&
                p.Year == model.Year &&
                p.Month == model.Month);

            if (exists)
                ModelState.AddModelError("", "Payroll already exists for this employee and month.");

            if (!ModelState.IsValid)
            {
                ViewBag.Employees = new SelectList(
                    await _context.Employees.Where(e => e.Status == EmploymentStatus.Active).ToListAsync(),
                    "Id",
                    "FirstName",
                    model.EmployeeId
                );

                return View(model);
            }

            var startDate = new DateTime(model.Year, model.Month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);

            var approvedOvertime = await _context.OvertimeRequests
                .Where(o => o.EmployeeId == model.EmployeeId &&
                            o.Status == OvertimeStatus.Approved &&
                            o.Date >= startDate &&
                            o.Date <= endDate)
                .ToListAsync();

            var overtimeHours = approvedOvertime.Sum(o => o.HoursRequested);

            var hourlyRate = employee.HourlyRate > 0 ? employee.HourlyRate : 0;
            var overtimePay = overtimeHours * hourlyRate * 1.5m;

            var basicSalary = employee.MonthlySalary > 0
                ? employee.MonthlySalary
                : hourlyRate * 160;

            model.BasicSalary = basicSalary;
            model.OvertimePay = overtimePay;

            model.UIF = Math.Min(model.GrossPay * 0.01m, 177.12m);
            model.Tax = model.GrossPay * 0.18m;
            model.Pension = model.GrossPay * 0.05m;

            model.Status = PayrollStatus.Draft;
            model.CreatedAt = DateTime.Now;
            model.PaymentReference = "";
            model.BankReference = "";

            _context.Payrolls.Add(model);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Payroll generated successfully.";
            return RedirectToAction("Index", new { year = model.Year, month = model.Month });
        }

        // GET: /Payroll/Details/5
        public async Task<ActionResult> Details(int id)
        {
            var payroll = await _context.Payrolls
                .Include(p => p.Employee)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (payroll == null)
                return HttpNotFound();

            return View(payroll);
        }

        // POST: /Payroll/SubmitForApproval/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SubmitForApproval(int id)
        {
            var payroll = await _context.Payrolls.FindAsync(id);

            if (payroll == null)
                return HttpNotFound();

            payroll.Status = PayrollStatus.PendingApproval;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Payroll submitted for approval.";
            return RedirectToAction("Details", new { id });
        }

        // POST: /Payroll/Approve/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Approve(int id)
        {
            var payroll = await _context.Payrolls.FindAsync(id);

            if (payroll == null)
                return HttpNotFound();

            payroll.Status = PayrollStatus.Approved;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Payroll approved successfully.";
            return RedirectToAction("Details", new { id });
        }

        // POST: /Payroll/Process/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Process(int id, string paymentReference, string bankReference)
        {
            var payroll = await _context.Payrolls.FindAsync(id);

            if (payroll == null)
                return HttpNotFound();

            payroll.Status = PayrollStatus.Processed;
            payroll.PaymentReference = paymentReference ?? "";
            payroll.BankReference = bankReference ?? "";
            payroll.ProcessedAt = DateTime.Now;
            payroll.ProcessedBy = 0;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Payroll processed successfully.";
            return RedirectToAction("Details", new { id });
        }

        // POST: /Payroll/MarkAsPaid/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> MarkAsPaid(int id)
        {
            var payroll = await _context.Payrolls.FindAsync(id);

            if (payroll == null)
                return HttpNotFound();

            payroll.Status = PayrollStatus.Paid;
            payroll.PaidAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Payroll marked as paid.";
            return RedirectToAction("Details", new { id });
        }

        // POST: /Payroll/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Delete(int id)
        {
            var payroll = await _context.Payrolls.FindAsync(id);

            if (payroll == null)
                return HttpNotFound();

            if (payroll.Status == PayrollStatus.Paid)
            {
                TempData["Error"] = "Paid payroll cannot be deleted.";
                return RedirectToAction("Details", new { id });
            }

            var year = payroll.Year;
            var month = payroll.Month;

            _context.Payrolls.Remove(payroll);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Payroll deleted successfully.";
            return RedirectToAction("Index", new { year, month });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _context.Dispose();

            base.Dispose(disposing);
        }
    }
}