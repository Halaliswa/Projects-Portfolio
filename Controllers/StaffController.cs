// Controllers/StaffController.cs
using System;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.EntityFramework;
using ScalaPharmacy.Models;
using ScalaPharmacy.Services;
using ScalaPharmacy.ViewModels.Staff;

namespace ScalaPharmacy.Controllers
{
    [Authorize]
    public class StaffController : Controller
    {
        private readonly ApplicationDbContext _context;
        private UserManager<ApplicationUser> _userManager;
        public StaffController()
        {
            _context = new ApplicationDbContext();
            _userManager = new UserManager<ApplicationUser>(new UserStore<ApplicationUser>(_context));
        }

        // GET: /Staff/Dashboard
        public async Task<ActionResult> Dashboard()
        {
            var userId = User.Identity.GetUserId();
            var employee = await _context.Employees.FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null)
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var viewModel = new StaffDashboardViewModel
            {
                Employee = employee,
                TodayShift = await _context.Shifts
                    .FirstOrDefaultAsync(s => s.EmployeeId == employee.Id && s.ShiftDate == DateTime.Today),
                UpcomingShifts = await _context.Shifts
                    .Where(s => s.EmployeeId == employee.Id && s.ShiftDate > DateTime.Today)
                    .OrderBy(s => s.ShiftDate)
                    .Take(5)
                    .ToListAsync(),
                PendingLeaveRequests = await _context.LeaveRequests
                    .Where(l => l.EmployeeId == employee.Id && l.Status == LeaveStatus.Pending)
                    .ToListAsync(),
                RecentAttendance = await _context.Attendances
                    .Where(a => a.EmployeeId == employee.Id)
                    .OrderByDescending(a => a.Date)
                    .Take(7)
                    .ToListAsync()
            };

            return View(viewModel);
        }

        // GET: /Staff/MySchedule
        public async Task<ActionResult> MySchedule(int? year, int? month)
        {
            var userId = User.Identity.GetUserId();

            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null)
                return HttpNotFound();

            var targetYear = year ?? DateTime.Today.Year;
            var targetMonth = month ?? DateTime.Today.Month;

            var startDate = new DateTime(targetYear, targetMonth, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);

            var shiftData = await _context.Shifts
                .Where(s => s.EmployeeId == employee.Id &&
                            s.ShiftDate >= startDate &&
                            s.ShiftDate <= endDate)
                .OrderBy(s => s.ShiftDate)
                .ToListAsync();

            var shifts = shiftData.Select(s => new ShiftViewModel
            {
                Id = s.Id,
                ShiftDate = s.ShiftDate,
                ShiftType = s.ShiftType.ToString(),
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                IsAccepted = s.IsAccepted
            }).ToList();

            ViewBag.Year = targetYear;
            ViewBag.Month = targetMonth;
            ViewBag.MonthName = startDate.ToString("MMMM yyyy");

            return View(shifts);
        }

        [HttpGet]
        public async Task<JsonResult> GetAvailableShiftsForSwap(int myShiftId)
        {
            var userId = User.Identity.GetUserId();

            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null)
                return Json(new { success = false, message = "Employee not found" }, JsonRequestBehavior.AllowGet);

            var myShift = await _context.Shifts
                .FirstOrDefaultAsync(s => s.Id == myShiftId && s.EmployeeId == employee.Id);

            if (myShift == null)
                return Json(new { success = false, message = "Your shift was not found" }, JsonRequestBehavior.AllowGet);

            var availableShiftsData = await _context.Shifts
                .Include(s => s.Employee)
                .Where(s => s.EmployeeId != employee.Id &&
                            s.ShiftDate >= DateTime.Today &&
                            s.IsAccepted)
                .OrderBy(s => s.ShiftDate)
                .ToListAsync();

            var availableShifts = availableShiftsData.Select(s => new AvailableShiftSwapViewModel
            {
                ShiftId = s.Id,
                EmployeeId = s.EmployeeId,
                EmployeeName = s.Employee.FirstName + " " + s.Employee.LastName,
                ShiftType = s.ShiftType.ToString(),
                ShiftDate = s.ShiftDate.ToString("dd MMM yyyy"),
                TimeRange = s.StartTime.ToString("HH:mm") + " - " + s.EndTime.ToString("HH:mm")
            }).ToList();

            return Json(new
            {
                success = true,
                shifts = availableShifts
            }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> RequestShiftSwap(int requestingShiftId, int targetShiftId, string reason)
        {
            var userId = User.Identity.GetUserId();

            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null)
                return Json(new { success = false, message = "Employee not found" });

            if (requestingShiftId == targetShiftId)
                return Json(new { success = false, message = "You cannot swap the same shift" });

            var requestingShift = await _context.Shifts
                .FirstOrDefaultAsync(s => s.Id == requestingShiftId && s.EmployeeId == employee.Id);

            if (requestingShift == null)
                return Json(new { success = false, message = "Your shift was not found" });

            if (!requestingShift.IsAccepted)
                return Json(new { success = false, message = "You must accept your shift before requesting a swap" });

            var targetShift = await _context.Shifts
                .FirstOrDefaultAsync(s => s.Id == targetShiftId && s.EmployeeId != employee.Id);

            if (targetShift == null)
                return Json(new { success = false, message = "Target shift was not found" });

            var alreadyRequested = await _context.ShiftSwapRequests.AnyAsync(r =>
                r.RequestingEmployeeId == employee.Id &&
                r.RequestingShiftId == requestingShiftId &&
                r.Status == SwapStatus.Pending);

            if (alreadyRequested)
                return Json(new { success = false, message = "You already have a pending swap request for this shift" });

            var swapRequest = new ShiftSwapRequest
            {
                RequestingEmployeeId = employee.Id,
                TargetEmployeeId = targetShift.EmployeeId,
                RequestingShiftId = requestingShift.Id,
                TargetShiftId = targetShift.Id,
                Reason = reason,
                Status = SwapStatus.Pending,
                RequestedAt = DateTime.Now
            };

            _context.ShiftSwapRequests.Add(swapRequest);
            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                message = "Shift swap request submitted successfully"
            });
        }

        // POST: /Staff/ClockIn
        // In StaffController.cs - Update ClockIn method

        [HttpPost]
        public async Task<JsonResult> ClockIn()
        {
            var userId = User.Identity.GetUserId();

            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null)
            {
                return Json(new { success = false, message = "Employee record not found." });
            }

            var today = DateTime.Today;
            var now = DateTime.Now;

            var todayShift = await _context.Shifts
                .FirstOrDefaultAsync(s =>
                    s.EmployeeId == employee.Id &&
                    DbFunctions.TruncateTime(s.ShiftDate) == today);

            if (todayShift == null)
            {
                return Json(new
                {
                    success = false,
                    message = "You cannot clock in because you do not have a scheduled shift today."
                });
            }

            if (!todayShift.IsAccepted)
            {
                return Json(new
                {
                    success = false,
                    message = "You must accept your shift before clocking in."
                });
            }

            var scannedToken = Session["AttendanceQrToken"] as string;

            if (string.IsNullOrWhiteSpace(scannedToken))
            {
                return Json(new
                {
                    success = false,
                    message = "Please scan today's attendance QR code before clocking in."
                });
            }

            var validQr = await _context.AttendanceQrCodes
                .FirstOrDefaultAsync(q =>
                    q.Token == scannedToken &&
                    q.Date == today &&
                    q.IsActive &&
                    q.ExpiresAt >= now);

            if (validQr == null)
            {
                return Json(new
                {
                    success = false,
                    message = "The QR code is invalid or expired. Please scan the latest QR code."
                });
            }

            var existingAttendance = await _context.Attendances
                .FirstOrDefaultAsync(a => a.EmployeeId == employee.Id && a.Date == today);

            if (existingAttendance != null && existingAttendance.ClockInTime.HasValue)
            {
                return Json(new { success = false, message = "You have already clocked in today." });
            }

            var attendance = existingAttendance ?? new Attendance
            {
                EmployeeId = employee.Id,
                Date = today,
                CreatedAt = DateTime.Now
            };

            attendance.ClockInTime = now;
            attendance.Status = AttendanceStatus.Present;

            if (now.TimeOfDay > todayShift.StartTime.TimeOfDay.Add(TimeSpan.FromMinutes(15)))
            {
                attendance.Status = AttendanceStatus.Late;
            }

            if (existingAttendance == null)
            {
                _context.Attendances.Add(attendance);
            }

            Session.Remove("AttendanceQrToken");

            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                message = "Clocked in successfully at " + now.ToString("HH:mm:ss"),
                status = attendance.Status.ToString()
            });
        }

        // POST: /Staff/ClockOut
        [HttpPost]
        public async Task<JsonResult> ClockOut()
        {
            var userId = User.Identity.GetUserId();
            var employee = await _context.Employees.FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null)
            {
                return Json(new { success = false, message = "Employee record not found." });
            }

            var today = DateTime.Today;
            var attendance = await _context.Attendances
                .FirstOrDefaultAsync(a => a.EmployeeId == employee.Id && a.Date == today);

            if (attendance == null || !attendance.ClockInTime.HasValue)
            {
                return Json(new { success = false, message = "You haven't clocked in yet." });
            }

            if (attendance.ClockOutTime.HasValue)
            {
                return Json(new { success = false, message = "You have already clocked out." });
            }

            var now = DateTime.Now;
            attendance.ClockOutTime = now;

            var hoursWorked = (decimal)(now - attendance.ClockInTime.Value).TotalHours;
            attendance.HoursWorked = Math.Round(hoursWorked, 2);

            // Calculate overtime (hours > 8)
            attendance.OvertimeHours = hoursWorked > 8 ? Math.Round(hoursWorked - 8, 2) : 0;

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = $"Clocked out at {now:HH:mm:ss}", hoursWorked = attendance.HoursWorked });
        }



        // GET: /Staff/AttendanceHistory
        public async Task<ActionResult> AttendanceHistory(DateTime? startDate, DateTime? endDate)
        {
            var userId = User.Identity.GetUserId();
            var employee = await _context.Employees.FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null) return HttpNotFound();

            var start = startDate ?? DateTime.Today.AddMonths(-1);
            var end = endDate ?? DateTime.Today;

            var attendance = await _context.Attendances
                .Where(a => a.EmployeeId == employee.Id && a.Date >= start && a.Date <= end)
                .OrderByDescending(a => a.Date)
                .ToListAsync();

            ViewBag.StartDate = start.ToString("yyyy-MM-dd");
            ViewBag.EndDate = end.ToString("yyyy-MM-dd");
            ViewBag.TotalHours = attendance.Sum(a => a.HoursWorked);
            ViewBag.TotalOvertime = attendance.Sum(a => a.OvertimeHours);

            return View(attendance);
        }

        // GET: /Staff/RequestLeave
        public ActionResult RequestLeave()
        {
            return View();
        }

     
   

        // POST: /Staff/RequestLeave
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> RequestLeave(LeaveRequest model)
        {
            var userId = User.Identity.GetUserId();

            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null)
                return HttpNotFound();

            // Remove fields that are NOT submitted by the form
            ModelState.Remove("Employee");
            ModelState.Remove("EmployeeId");
            ModelState.Remove("Status");
            ModelState.Remove("RequestedAt");
            ModelState.Remove("ReviewedAt");
            ModelState.Remove("ReviewedBy");
            ModelState.Remove("RejectionReason");
            ModelState.Remove("DaysRequested");

            if (model.StartDate.Date < DateTime.Today)
            {
                ModelState.AddModelError("StartDate", "Start date cannot be in the past.");
            }

            if (model.EndDate.Date < model.StartDate.Date)
            {
                ModelState.AddModelError("EndDate", "End date cannot be before start date.");
            }

            var daysRequested = (decimal)(model.EndDate.Date - model.StartDate.Date).TotalDays + 1;

            if (daysRequested <= 0)
            {
                ModelState.AddModelError("", "Invalid number of leave days.");
            }

            decimal availableDays = 0;

            switch (model.LeaveType)
            {
                case LeaveType.Annual:

                    availableDays = employee.AnnualLeaveDays;

                    if (daysRequested > availableDays)
                    {
                        ModelState.AddModelError("",
                            "Insufficient Annual leave balance. Available: "
                            + availableDays + " days.");
                    }

                    break;

                case LeaveType.Sick:

                    // NO VALIDATION HERE
                    availableDays = employee.SickLeaveDays;

                    break;

                case LeaveType.FamilyResponsibility:

                    availableDays = employee.FamilyResponsibilityDays;

                    if (daysRequested > availableDays)
                    {
                        ModelState.AddModelError("",
                            "Insufficient Family Responsibility leave balance. Available: "
                            + availableDays + " days.");
                    }

                    break;
            }

            if (daysRequested > availableDays)
            {
                ModelState.AddModelError("", "Insufficient " + model.LeaveType + " leave balance. Available: " + availableDays + " days.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.EmployeeId = employee.Id;
          
            model.Status = LeaveStatus.Pending;
            model.RequestedAt = DateTime.Now;
            model.ReviewedAt = null;
            model.ReviewedBy = null;
            model.RejectionReason = "";

            _context.LeaveRequests.Add(model);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Leave request submitted successfully.";
            return RedirectToAction("MyLeaveRequests");
        }

        // GET: /Staff/MyLeaveRequests
        public async Task<ActionResult> MyLeaveRequests()
        {
            var userId = User.Identity.GetUserId();
            var employee = await _context.Employees.FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null) return HttpNotFound();

            var leaveRequests = await _context.LeaveRequests
                .Where(l => l.EmployeeId == employee.Id)
                .OrderByDescending(l => l.RequestedAt)
                .ToListAsync();

            return View(leaveRequests);
        }

        // GET: /Staff/MyPayslips
        public async Task<ActionResult> MyPayslips()
        {
            var userId = User.Identity.GetUserId();
            var employee = await _context.Employees.FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null) return HttpNotFound();

            var payrolls = await _context.Payrolls
                .Where(p => p.EmployeeId == employee.Id && p.Status == PayrollStatus.Paid)
                .OrderByDescending(p => p.Year).ThenByDescending(p => p.Month)
                .ToListAsync();

            return View(payrolls);
        }

        // GET: /Staff/PayslipDetails/5
        public async Task<ActionResult> PayslipDetails(int id)
        {
            var userId = User.Identity.GetUserId();
            var employee = await _context.Employees.FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null) return HttpNotFound();

            var payroll = await _context.Payrolls
                .FirstOrDefaultAsync(p => p.Id == id && p.EmployeeId == employee.Id);

            if (payroll == null) return HttpNotFound();

            return View(payroll);
        }

        // Add these actions to StaffController.cs

        // GET: /Staff/CheckClockStatus
        public async Task<JsonResult> CheckClockStatus()
        {
            var userId = User.Identity.GetUserId();
            var employee = await _context.Employees.FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null)
            {
                return Json(new { isClockedIn = false }, JsonRequestBehavior.AllowGet);
            }

            var today = DateTime.Today;
            var attendance = await _context.Attendances
                .FirstOrDefaultAsync(a => a.EmployeeId == employee.Id && a.Date == today);

            var todayShift = await _context.Shifts
                .FirstOrDefaultAsync(s => s.EmployeeId == employee.Id && s.ShiftDate == today);

            return Json(new
            {
                isClockedIn = attendance != null && attendance.ClockInTime.HasValue && !attendance.ClockOutTime.HasValue,
                clockInTime = attendance?.ClockInTime?.ToString("HH:mm"),
                shiftType = todayShift?.ShiftType.ToString()
            }, JsonRequestBehavior.AllowGet);
        }

        // POST: /Staff/AcceptShift
        // Add to StaffController.cs

        // In StaffController.cs - Ensure AcceptShift is working

        [HttpPost]
        public async Task<JsonResult> AcceptShift(int shiftId)
        {
            try
            {
                var userId = User.Identity.GetUserId();
                var employee = await _context.Employees.FirstOrDefaultAsync(e => e.UserId == userId);

                if (employee == null)
                {
                    return Json(new { success = false, message = "Employee not found." });
                }

                var shift = await _context.Shifts
                    .FirstOrDefaultAsync(s => s.Id == shiftId && s.EmployeeId == employee.Id);

                if (shift == null)
                {
                    return Json(new { success = false, message = "Shift not found." });
                }

                if (shift.IsAccepted)
                {
                    return Json(new { success = false, message = "Shift has already been accepted." });
                }

                // Update the shift
                shift.IsAccepted = true;
                shift.Status = ShiftStatus.Confirmed;
                shift.AcceptedAt = DateTime.Now;

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Shift accepted successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // Add to StaffController.cs

        // GET: /Staff/GetShiftsForMonthJson
        public async Task<JsonResult> GetShiftsForMonthJson(int year, int month)
        {
            try
            {
                var userId = User.Identity.GetUserId();
                var employee = await _context.Employees.FirstOrDefaultAsync(e => e.UserId == userId);

                if (employee == null)
                {
                    return Json(new { success = false, message = "Employee not found" }, JsonRequestBehavior.AllowGet);
                }

                var startDate = new DateTime(year, month, 1);
                var endDate = startDate.AddMonths(1).AddDays(-1);

                var shifts = await _context.Shifts
                    .Where(s => s.EmployeeId == employee.Id && s.ShiftDate >= startDate && s.ShiftDate <= endDate)
                    .OrderBy(s => s.ShiftDate)
                    .Select(s => new
                    {
                        s.Id,
                        ShiftType = s.ShiftType.ToString(),
                        s.ShiftDate,
                        s.StartTime,
                        s.EndTime,
                        Status = s.Status.ToString(),
                        IsAccepted = s.IsAccepted
                    })
                    .ToListAsync();

                return Json(new { success = true, shifts = shifts }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        // GET: /Staff/GetLeaveBalances
        public async Task<JsonResult> GetLeaveBalances()
        {
            var userId = User.Identity.GetUserId();
            var employee = await _context.Employees.FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null)
            {
                return Json(new { annualLeave = 0, sickLeave = 0, familyResponsibility = 0 }, JsonRequestBehavior.AllowGet);
            }

            return Json(new
            {
                annualLeave = employee.AnnualLeaveDays,
                sickLeave = employee.SickLeaveDays,
                familyResponsibility = employee.FamilyResponsibilityDays
            }, JsonRequestBehavior.AllowGet);
        }

      

        // ===================== INCIDENT REPORTS =====================

      
        // GET: /Staff/ReportIncident
        public ActionResult ReportIncident()
        {
            return View(new IncidentReport
            {
                IncidentDateTime = DateTime.Now
            });
        }


        // POST: /Staff/ReportIncident
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ReportIncident(IncidentReport model)
        {
            var userId = User.Identity.GetUserId();

            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null)
                return HttpNotFound();

            ModelState.Remove("Reporter");
            ModelState.Remove("ReportedBy");
            ModelState.Remove("Status");
            ModelState.Remove("CreatedAt");
            ModelState.Remove("Resolution");
            ModelState.Remove("ResolvedAt");
            ModelState.Remove("ResolvedBy");
            ModelState.Remove("Attachments");

            if (!ModelState.IsValid)
                return View(model);

            model.ReportedBy = employee.Id;
            model.Status = IncidentStatus.Reported;
            model.CreatedAt = DateTime.Now;
            model.Resolution = "";
            model.Attachments = "";

            _context.IncidentReports.Add(model);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Incident reported successfully.";
            return RedirectToAction("MyIncidentReports");
        }


        // GET: /Staff/MyIncidentReports
        public async Task<ActionResult> MyIncidentReports()
        {
            var userId = User.Identity.GetUserId();

            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null)
                return HttpNotFound();

            var reports = await _context.IncidentReports
                .Where(i => i.ReportedBy == employee.Id)
                .OrderByDescending(i => i.CreatedAt)
                .ToListAsync();

            return View(reports);
        }

        // ===================== OVERTIME REQUESTS =====================

        // GET: /Staff/OvertimeRequests
        // GET: /Staff/RequestOvertime
        public ActionResult RequestOvertime()
        {
            return View(new OvertimeRequest
            {
                Date = DateTime.Today,
                StartTime = DateTime.Today.AddHours(17),
                EndTime = DateTime.Today.AddHours(19)
            });
        }


        // POST: /Staff/RequestOvertime
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> RequestOvertime(OvertimeRequest model)
        {
            var userId = User.Identity.GetUserId();

            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null)
                return HttpNotFound();

            ModelState.Remove("Employee");
            ModelState.Remove("EmployeeId");
            ModelState.Remove("Status");
            ModelState.Remove("RequestedAt");
            ModelState.Remove("ReviewedAt");
            ModelState.Remove("ReviewedBy");
            ModelState.Remove("RejectionReason");
            ModelState.Remove("IsPaid");

            if (model.Date.Date < DateTime.Today)
                ModelState.AddModelError("Date", "Overtime date cannot be in the past.");

            if (model.EndTime <= model.StartTime)
                ModelState.AddModelError("EndTime", "End time must be after start time.");

            var hours = (decimal)(model.EndTime - model.StartTime).TotalHours;

            if (hours <= 0)
                ModelState.AddModelError("", "Invalid overtime hours.");

            if (hours > 6)
                ModelState.AddModelError("", "Overtime request cannot exceed 6 hours.");

            if (!ModelState.IsValid)
                return View(model);

            model.EmployeeId = employee.Id;
            model.Status = OvertimeStatus.Pending;
            model.RequestedAt = DateTime.Now;
            model.RejectionReason = "";
            model.IsPaid = false;

            _context.OvertimeRequests.Add(model);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Overtime request submitted successfully.";
            return RedirectToAction("MyOvertimeRequests");
        }


        // GET: /Staff/MyOvertimeRequests
        public async Task<ActionResult> MyOvertimeRequests()
        {
            var userId = User.Identity.GetUserId();

            var employee = await _context.Employees
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (employee == null)
                return HttpNotFound();

            var requests = await _context.OvertimeRequests
                .Where(o => o.EmployeeId == employee.Id)
                .OrderByDescending(o => o.RequestedAt)
                .ToListAsync();

            return View(requests);
        }
        // Add this helper method to StaffController.cs

        private async Task<Employee> GetCurrentEmployee()
        {
            var userId = User.Identity.GetUserId();
            if (string.IsNullOrEmpty(userId))
            {
                return null;
            }

            // Try to find by UserId first
            var employee = await _context.Employees.FirstOrDefaultAsync(e => e.UserId == userId);

            // If not found, try by email
            if (employee == null)
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user != null)
                {
                    employee = await _context.Employees.FirstOrDefaultAsync(e => e.Email == user.Email);

                    // Update the UserId if found by email
                    if (employee != null && string.IsNullOrEmpty(employee.UserId))
                    {
                        employee.UserId = userId;
                        await _context.SaveChangesAsync();
                    }
                }
            }

            return employee;
        }



        // GET: /Staff/ScanAttendanceQr?token=...
        public ActionResult ScanAttendanceQr(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                TempData["Error"] = "Invalid QR code.";
                return RedirectToAction("Dashboard");
            }

            Session["AttendanceQrToken"] = token;
            TempData["Success"] = "QR code verified. You may now clock in.";

            return RedirectToAction("Dashboard");
        }

        [HttpPost]
        public async Task<JsonResult> VerifyAttendanceQr(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return Json(new { success = false, message = "Invalid QR code." });

            var today = DateTime.Today;
            var now = DateTime.Now;

            var validQr = await _context.AttendanceQrCodes
                .FirstOrDefaultAsync(q =>
                    q.Token == token &&
                    q.Date == today &&
                    q.IsActive &&
                    q.ExpiresAt >= now);

            if (validQr == null)
            {
                return Json(new
                {
                    success = false,
                    message = "QR code is invalid or expired."
                });
            }

            Session["AttendanceQrToken"] = token;

            return Json(new
            {
                success = true,
                message = "QR verified successfully."
            });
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