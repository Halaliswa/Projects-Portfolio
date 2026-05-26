// Controllers/ManageUsersController.cs
using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.EntityFramework;
using ScalaPharmacy.Models;
using ScalaPharmacy.Services;
using ScalaPharmacy.ViewModels;
using ScalaPharmacy.ViewModels.Manage;
using QRCoder;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace ScalaPharmacy.Controllers
{
    [Authorize(Roles = "Admin,Manager")]
    public class ManageUsersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public ManageUsersController()
        {
            _context = new ApplicationDbContext();
            _userManager = new UserManager<ApplicationUser>(new UserStore<ApplicationUser>(_context));
            _roleManager = new RoleManager<IdentityRole>(new RoleStore<IdentityRole>(_context));
        }

        // GET: /ManageUsers/Index
        public async Task<ActionResult> Index(string searchTerm, string role)
        {
            var query = _context.Users.AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(u => u.Email.Contains(searchTerm) ||
                                        u.FirstName.Contains(searchTerm) ||
                                        u.LastName.Contains(searchTerm) ||
                                        u.SouthAfricanID.Contains(searchTerm));
            }

            var users = await query.ToListAsync();

            var userViewModels = new System.Collections.Generic.List<UserViewModel>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user.Id);

                if (!string.IsNullOrEmpty(role) && !roles.Contains(role))
                {
                    continue;
                }

                userViewModels.Add(new UserViewModel
                {
                    Id = user.Id,
                    Email = user.Email,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    SouthAfricanID = user.SouthAfricanID,
                    PhoneNumber = user.PhoneNumber,
                    IsActive = user.IsActive,
                    CreatedAt = user.CreatedAt,
                    Roles = roles.ToList()
                });
            }

            // Get all roles for filter
            ViewBag.Roles = await _roleManager.Roles.Select(r => r.Name).ToListAsync();
            ViewBag.SearchTerm = searchTerm;
            ViewBag.SelectedRole = role;

            return View(userViewModels);
        }

        // GET: /ManageUsers/AddStaff
        public ActionResult AddStaff()
        {
            // Get roles for dropdown (exclude Admin)
            var roles = _roleManager.Roles.Where(r => r.Name != "Admin").Select(r => r.Name).ToList();
            ViewBag.Roles = new SelectList(roles);
            return View(new AddStaffViewModel());
        }

        // POST: /ManageUsers/AddStaff
        // POST: /ManageUsers/AddStaff
        // POST: /ManageUsers/AddStaff
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> AddStaff(AddStaffViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Check if user already exists
                var existingUser = await _userManager.FindByEmailAsync(model.Email);
                var generatedPassword = GenerateRandomPassword();

                ApplicationUser user;
                bool isNewUser = false;

                if (existingUser != null)
                {
                    user = existingUser;

                    // Add Employee role if not already
                    if (!await _userManager.IsInRoleAsync(user.Id, "Employee"))
                    {
                        await _userManager.AddToRoleAsync(user.Id, "Employee");
                    }
                }
                else
                {
                    isNewUser = true;
                    // Create new user
                    user = new ApplicationUser
                    {
                        UserName = model.Email,
                        Email = model.Email,
                        FirstName = model.FirstName,
                        LastName = model.LastName,
                        SouthAfricanID = model.SouthAfricanID,
                        PhoneNumber = model.PhoneNumber,
                        CreatedAt = DateTime.Now,
                        IsActive = true,
                        EmailConfirmed = true
                    };

                    var result = await _userManager.CreateAsync(user, generatedPassword);

                    if (!result.Succeeded)
                    {
                        foreach (var error in result.Errors)
                        {
                            ModelState.AddModelError("", error);
                        }
                        // Repopulate roles dropdown
                        var roles = _roleManager.Roles.Where(r => r.Name != "Admin").Select(r => r.Name).ToList();
                        ViewBag.Roles = new SelectList(roles, model.Role);
                        return View(model);
                    }

                    // Add to Employee role
                    await _userManager.AddToRoleAsync(user.Id, "Employee");
                }

                // Check if Employee record already exists
                var existingEmployee = await _context.Employees
                    .FirstOrDefaultAsync(e => e.Email == model.Email);

                Employee employee;

                if (existingEmployee != null)
                {
                    // Update existing employee record
                    employee = existingEmployee;
                    employee.FirstName = model.FirstName;
                    employee.LastName = model.LastName;
                    employee.PhoneNumber = model.PhoneNumber;
                    employee.SouthAfricanID = model.SouthAfricanID;
                    employee.DateOfBirth = model.DateOfBirth;
                    employee.Role = GetEmployeeRoleFromString(model.Role);
                    employee.EmploymentType = model.EmploymentType;
                    employee.HireDate = model.HireDate;
                    employee.HourlyRate = model.HourlyRate;
                    employee.MonthlySalary = model.MonthlySalary;
                    employee.EmergencyContactName = model.EmergencyContactName;
                    employee.EmergencyContactNumber = model.EmergencyContactNumber;
                    employee.BankName = model.BankName;
                    employee.AccountNumber = model.AccountNumber;
                    employee.BranchCode = model.BranchCode;
                    employee.UserId = user.Id;  // IMPORTANT: Link to the user
                    employee.UpdatedAt = DateTime.Now;

                    await _context.SaveChangesAsync();
                }
                else
                {
                    // Create new Employee record
                    employee = new Employee
                    {
                        FirstName = model.FirstName,
                        LastName = model.LastName,
                        Email = model.Email,
                        PhoneNumber = model.PhoneNumber,
                        SouthAfricanID = model.SouthAfricanID,
                        DateOfBirth = model.DateOfBirth,
                        Role = GetEmployeeRoleFromString(model.Role),
                        EmploymentType = model.EmploymentType,
                        HireDate = model.HireDate,
                        HourlyRate = model.HourlyRate,
                        MonthlySalary = model.MonthlySalary,
                        EmergencyContactName = model.EmergencyContactName,
                        EmergencyContactNumber = model.EmergencyContactNumber,
                        BankName = model.BankName,
                        AccountNumber = model.AccountNumber,
                        BranchCode = model.BranchCode,
                        UserId = user.Id,  // IMPORTANT: Link to the user
                        CreatedAt = DateTime.Now,
                        Status = EmploymentStatus.Active
                    };

                    _context.Employees.Add(employee);
                    await _context.SaveChangesAsync();
                }

                // Send welcome email only for new users
                if (isNewUser && model.SendWelcomeEmail)
                {
                    await SendStaffWelcomeEmailAsync(model.Email, model.FirstName, model.LastName, generatedPassword, model.Role);
                }
                else if (model.SendWelcomeEmail)
                {
                    await SendStaffWelcomeEmailAsync(model.Email, model.FirstName, model.LastName, "Use your existing password", model.Role);
                }

                TempData["Success"] = $"Employee {model.Email} created successfully! Login details sent to their email.";
                return RedirectToAction("Index");
            }

            // Repopulate roles dropdown
            var rolesList = _roleManager.Roles.Where(r => r.Name != "Admin").Select(r => r.Name).ToList();
            ViewBag.Roles = new SelectList(rolesList, model.Role);
            return View(model);
        }
        // GET: /ManageUsers/AddPharmacist
        public ActionResult AddPharmacist()
        {
            return View();
        }

        // POST: /ManageUsers/AddPharmacist
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> AddPharmacist(AddPharmacistViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var existingUser = await _userManager.FindByEmailAsync(model.Email);
            var generatedPassword = GenerateRandomPassword();

            if (existingUser != null)
            {
                if (!await _userManager.IsInRoleAsync(existingUser.Id, "Pharmacist"))
                {
                    await _userManager.AddToRoleAsync(existingUser.Id, "Pharmacist");
                }

                var existingEmployee = await _context.Employees
                    .FirstOrDefaultAsync(e => e.Email == model.Email || e.UserId == existingUser.Id);

                if (existingEmployee == null)
                {
                    var employee = BuildPharmacistEmployee(model, existingUser.Id);
                    _context.Employees.Add(employee);
                }
                else
                {
                    existingEmployee.FirstName = model.FirstName;
                    existingEmployee.LastName = model.LastName;
                    existingEmployee.Email = model.Email;
                    existingEmployee.PhoneNumber = model.PhoneNumber;
                    existingEmployee.SouthAfricanID = model.SouthAfricanID;
                    existingEmployee.DateOfBirth = model.DateOfBirth;
                    existingEmployee.EmergencyContactName = model.EmergencyContactName;
                    existingEmployee.EmergencyContactNumber = model.EmergencyContactNumber;
                    existingEmployee.BankName = model.BankName;
                    existingEmployee.AccountNumber = model.AccountNumber;
                    existingEmployee.BranchCode = model.BranchCode;
                    existingEmployee.Role = EmployeeRole.Pharmacist;
                    existingEmployee.EmploymentType = EmploymentType.FullTime;
                    existingEmployee.HireDate = existingEmployee.HireDate == default(DateTime)
                        ? DateTime.Now
                        : existingEmployee.HireDate;
                    existingEmployee.HourlyRate = existingEmployee.HourlyRate <= 0 ? 250 : existingEmployee.HourlyRate;
                    existingEmployee.MonthlySalary = existingEmployee.MonthlySalary <= 0 ? 35000 : existingEmployee.MonthlySalary;
                    existingEmployee.Status = EmploymentStatus.Active;
                    existingEmployee.UserId = existingUser.Id;
                    existingEmployee.UpdatedAt = DateTime.Now;
                }

                var saveExistingResult = await TrySaveEmployeeChanges(model);
                if (saveExistingResult != null)
                {
                    return saveExistingResult;
                }

                if (model.SendWelcomeEmail)
                {
                    await SendStaffWelcomeEmailAsync(
                        model.Email,
                        model.FirstName,
                        model.LastName,
                        "Use your existing password",
                        "Pharmacist"
                    );
                }

                TempData["Success"] = $"Pharmacist {model.Email} added successfully!";
                return RedirectToAction("Index");
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FirstName = model.FirstName,
                LastName = model.LastName,
                SouthAfricanID = model.SouthAfricanID,
                PhoneNumber = model.PhoneNumber,
                CreatedAt = DateTime.Now,
                IsActive = true,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, generatedPassword);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error);
                }

                return View(model);
            }

            await _userManager.AddToRoleAsync(user.Id, "Pharmacist");

            var newEmployee = BuildPharmacistEmployee(model, user.Id);
            _context.Employees.Add(newEmployee);

            var saveNewResult = await TrySaveEmployeeChanges(model);
            if (saveNewResult != null)
            {
                return saveNewResult;
            }

            if (model.SendWelcomeEmail)
            {
                await SendStaffWelcomeEmailAsync(
                    model.Email,
                    model.FirstName,
                    model.LastName,
                    generatedPassword,
                    "Pharmacist"
                );
            }

            TempData["Success"] = $"Pharmacist {model.Email} created successfully! Login details sent to their email.";
            return RedirectToAction("Index");
        }

        private Employee BuildPharmacistEmployee(AddPharmacistViewModel model, string userId)
        {
            return new Employee
            {
                FirstName = model.FirstName,
                LastName = model.LastName,
                Email = model.Email,
                PhoneNumber = model.PhoneNumber,
                SouthAfricanID = model.SouthAfricanID,

                DateOfBirth = model.DateOfBirth,
                EmergencyContactName = model.EmergencyContactName,
                EmergencyContactNumber = model.EmergencyContactNumber,
                BankName = model.BankName,
                AccountNumber = model.AccountNumber,
                BranchCode = model.BranchCode,

                Role = EmployeeRole.Pharmacist,
                EmploymentType = EmploymentType.FullTime,
                HireDate = DateTime.Now,
                HourlyRate = 250,
                MonthlySalary = 35000,
                UserId = userId,
                CreatedAt = DateTime.Now,
                Status = EmploymentStatus.Active
            };
        }

        private async Task<ActionResult> TrySaveEmployeeChanges(AddPharmacistViewModel model)
        {
            try
            {
                await _context.SaveChangesAsync();
                return null;
            }
            catch (System.Data.Entity.Validation.DbEntityValidationException ex)
            {
                var errors = ex.EntityValidationErrors
                    .SelectMany(e => e.ValidationErrors)
                    .Select(e => e.PropertyName + ": " + e.ErrorMessage);

                ModelState.AddModelError("", string.Join(" | ", errors));
                return View("AddPharmacist", model);
            }
        }


        // GET: /ManageUsers/Edit/5
        public async Task<ActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return HttpNotFound();
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return HttpNotFound();
            }

            var userRoles = await _userManager.GetRolesAsync(user.Id);
            var allRoles = await _roleManager.Roles.Select(r => r.Name).ToListAsync();

            var viewModel = new EditUserViewModel
            {
                Id = user.Id,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                PhoneNumber = user.PhoneNumber,
                IsActive = user.IsActive,
                SelectedRoles = userRoles.ToList(),
                AllRoles = allRoles
            };

            return View(viewModel);
        }

        // GET: /ManageUsers/GetRecentEmployees
        public async Task<JsonResult> GetRecentEmployees()
        {
            var employees = await _context.Employees
                .OrderByDescending(e => e.CreatedAt)
                .Take(10)
                .Select(e => new
                {
                    e.Id,
                    e.FirstName,
                    e.LastName,
                    e.Email,
                    e.PhoneNumber,
                    e.SouthAfricanID,
                    e.Role,
                    e.HireDate,
                    e.Status,
                    IsActive = e.Status == EmploymentStatus.Active,
                    UserId = e.UserId
                })
                .ToListAsync();

            return Json(employees, JsonRequestBehavior.AllowGet);
        }

        // GET: /ManageUsers/GetTotalEmployees
        public async Task<JsonResult> GetTotalEmployees()
        {
            var count = await _context.Employees.CountAsync();
            return Json(count, JsonRequestBehavior.AllowGet);
        }

        // POST: /ManageUsers/DeleteEmployee
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> DeleteEmployee(string id)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(id);
                if (user == null)
                {
                    return Json(new { success = false, message = "Employee not found." });
                }

                // Delete the user (this will cascade to Employee due to the relationship)
                var result = await _userManager.DeleteAsync(user);

                if (result.Succeeded)
                {
                    return Json(new { success = true, message = "Employee deleted successfully." });
                }

                return Json(new { success = false, message = "Error deleting employee." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: /ManageUsers/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Edit(EditUserViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByIdAsync(model.Id);
                if (user == null)
                {
                    return HttpNotFound();
                }

                user.FirstName = model.FirstName;
                user.LastName = model.LastName;
                user.PhoneNumber = model.PhoneNumber;
                user.IsActive = model.IsActive;

                // Update email if changed
                if (user.Email != model.Email)
                {
                    user.Email = model.Email;
                    user.UserName = model.Email;

                    // Update Employee record email
                    var employee = await _context.Employees.FirstOrDefaultAsync(e => e.UserId == user.Id);
                    if (employee != null)
                    {
                        employee.Email = model.Email;
                    }
                }

                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    // Update roles
                    var currentRoles = await _userManager.GetRolesAsync(user.Id);
                    var rolesToAdd = model.SelectedRoles?.Except(currentRoles).ToList() ?? new System.Collections.Generic.List<string>();
                    var rolesToRemove = currentRoles.Except(model.SelectedRoles ?? new System.Collections.Generic.List<string>()).ToList();

                    foreach (var role in rolesToAdd)
                    {
                        await _userManager.AddToRoleAsync(user.Id, role);
                    }

                    foreach (var role in rolesToRemove)
                    {
                        await _userManager.RemoveFromRoleAsync(user.Id, role);
                    }

                    // Update Employee role if needed
                    var employeeToUpdate = await _context.Employees.FirstOrDefaultAsync(e => e.UserId == user.Id);
                    if (employeeToUpdate != null && model.SelectedRoles != null && model.SelectedRoles.Any())
                    {
                        employeeToUpdate.Role = GetEmployeeRoleFromString(model.SelectedRoles.First());
                    }

                    await _context.SaveChangesAsync();

                    TempData["Success"] = "User updated successfully.";
                    return RedirectToAction("Index");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error);
                }
            }

            model.AllRoles = await _roleManager.Roles.Select(r => r.Name).ToListAsync();
            return View(model);
        }

        // POST: /ManageUsers/Activate/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Activate(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return HttpNotFound();
            }

            user.IsActive = true;
            await _userManager.UpdateAsync(user);

            // Update Employee status
            var employee = await _context.Employees.FirstOrDefaultAsync(e => e.UserId == user.Id);
            if (employee != null)
            {
                employee.Status = EmploymentStatus.Active;
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = $"User {user.Email} activated successfully.";
            return RedirectToAction("Index");
        }

        // POST: /ManageUsers/Deactivate/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Deactivate(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return HttpNotFound();
            }

            // Prevent deactivating yourself
            if (user.Id == User.Identity.GetUserId())
            {
                TempData["Error"] = "You cannot deactivate your own account.";
                return RedirectToAction("Index");
            }

            user.IsActive = false;
            await _userManager.UpdateAsync(user);

            // Update Employee status
            var employee = await _context.Employees.FirstOrDefaultAsync(e => e.UserId == user.Id);
            if (employee != null)
            {
                employee.Status = EmploymentStatus.Suspended;
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = $"User {user.Email} deactivated successfully.";
            return RedirectToAction("Index");
        }

        // GET: /ManageUsers/ResetPassword/5
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> ResetPassword(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return HttpNotFound();
            }

            ViewBag.UserEmail = user.Email;
            return View();
        }

        // POST: /ManageUsers/ResetPassword/5
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ResetPassword(string id, string newPassword)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return HttpNotFound();
            }

            if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6)
            {
                ModelState.AddModelError("", "Password must be at least 6 characters long.");
                ViewBag.UserEmail = user.Email;
                return View();
            }

            var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user.Id);
            var result = await _userManager.ResetPasswordAsync(user.Id, resetToken, newPassword);

            if (result.Succeeded)
            {
                TempData["Success"] = $"Password for {user.Email} has been reset.";
                return RedirectToAction("Index");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error);
            }

            ViewBag.UserEmail = user.Email;
            return View();
        }

        #region Helper Methods

        private string GenerateRandomPassword()
        {
            const string upperChars = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string lowerChars = "abcdefghijkmnopqrstuvwxyz";
            const string digits = "23456789";
            const string specialChars = "!@#$%";

            var random = new Random();
            var password = new char[10];

            password[0] = upperChars[random.Next(upperChars.Length)];
            password[1] = lowerChars[random.Next(lowerChars.Length)];
            password[2] = digits[random.Next(digits.Length)];
            password[3] = specialChars[random.Next(specialChars.Length)];

            var allChars = upperChars + lowerChars + digits + specialChars;
            for (int i = 4; i < password.Length; i++)
            {
                password[i] = allChars[random.Next(allChars.Length)];
            }

            for (int i = password.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                var temp = password[i];
                password[i] = password[j];
                password[j] = temp;
            }

            return new string(password);
        }

        private EmployeeRole GetEmployeeRoleFromString(string role)
        {
            switch (role)
            {
                case "Pharmacist": return EmployeeRole.Pharmacist;
                case "Manager": return EmployeeRole.Manager;
                case "Admin": return EmployeeRole.Admin;
                case "Cashier": return EmployeeRole.Cashier;
                case "Driver": return EmployeeRole.Driver;
                default: return EmployeeRole.PharmacistAssistant;
            }
        }

        private async Task SendStaffWelcomeEmailAsync(string email, string firstName, string lastName, string password, string role)
        {
            try
            {
                var subject = $"Welcome to Scala Pharmacy - Your {role} Account Created";
                var loginUrl = $"{Request.Url.Scheme}://{Request.Url.Authority}/Account/Login";

                var body = $@"
                    <!DOCTYPE html>
                    <html>
                    <head>
                        <style>
                            body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                            .container {{ max-width: 600px; margin: 0 auto; background: #0B4F6C; border-radius: 10px; overflow: hidden; }}
                            .header {{ background: #0B4F6C; padding: 30px; text-align: center; }}
                            .header h1 {{ color: white; margin: 0; font-size: 24px; }}
                            .content {{ background: white; padding: 30px; }}
                            .credentials {{ background: #f8f9fa; padding: 20px; border-radius: 8px; margin: 20px 0; border-left: 4px solid #0B4F6C; }}
                            .button {{ display: inline-block; padding: 12px 30px; background: #0B4F6C; color: white; text-decoration: none; border-radius: 5px; margin-top: 20px; }}
                            .footer {{ text-align: center; padding: 20px; font-size: 12px; color: #666; }}
                        </style>
                    </head>
                    <body>
                        <div class='container'>
                            <div class='header'>
                                <h1>Welcome to Scala Pharmacy!</h1>
                            </div>
                            <div class='content'>
                                <h2>Hello {firstName} {lastName},</h2>
                                <p>Your {role} account has been successfully created.</p>
                                
                                <div class='credentials'>
                                    <strong>Login Credentials:</strong><br />
                                    Email: <strong>{email}</strong><br />
                                    Password: <strong>{password}</strong>
                                </div>
                                
                                <p><strong>Important:</strong> Please change your password after your first login.</p>
                                
                                <div style='text-align: center;'>
                                    <a href='{loginUrl}' class='button'>Login to Your Account</a>
                                </div>
                                
                                <p>If you have any questions, please contact the system administrator.</p>
                                
                                <p>Best regards,<br />
                                <strong>Scala Pharmacy Team</strong></p>
                            </div>
                            <div class='footer'>
                                <p>&copy; {DateTime.Now.Year} Scala Pharmacy. All rights reserved.</p>
                            </div>
                        </div>
                    </body>
                    </html>
                ";

                var smtpHost = "smtp.gmail.com";
                var smtpPort = 587;
                var smtpUser = "halaliswantshembeni@gmail.com";
                var smtpPassword = "gnfu eegf xzwf msbc";
                var fromEmail = "noreply@scalapharmacy.co.za";
                var fromName = "Scala Pharmacy";

                using (var client = new SmtpClient(smtpHost, smtpPort))
                {
                    client.EnableSsl = true;
                    client.Credentials = new NetworkCredential(smtpUser, smtpPassword);

                    var mailMessage = new MailMessage
                    {
                        From = new MailAddress(fromEmail, fromName),
                        Subject = subject,
                        Body = body,
                        IsBodyHtml = true
                    };
                    mailMessage.To.Add(email);

                    await client.SendMailAsync(mailMessage);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Email sending failed: {ex.Message}");
            }
        }

        private async Task SendPharmacistWelcomeEmailAsync(string email, string firstName, string lastName, string password)
        {
            await SendStaffWelcomeEmailAsync(email, firstName, lastName, password, "Pharmacist");
        }

        // Add to ManageUsersController.cs

        // GET: /ManageUsers/ShiftManagement
        public async Task<ActionResult> ShiftManagement(int? year, int? month)
        {
            var targetYear = year ?? DateTime.Today.Year;
            var targetMonth = month ?? DateTime.Today.Month;

            var employees = await _context.Employees
                .Where(e => e.Status == EmploymentStatus.Active)
                .ToListAsync();

            ViewBag.Year = targetYear;
            ViewBag.Month = targetMonth;
            ViewBag.MonthName = new DateTime(targetYear, targetMonth, 1).ToString("MMMM yyyy");

            return View(employees);
        }

        // GET: /ManageUsers/GetShiftsForMonth
        // GET: /ManageUsers/GetShiftsForMonth
        public async Task<JsonResult> GetShiftsForMonth(int year, int month)
        {
            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);

            var shiftData = await _context.Shifts
                .Include(s => s.Employee)
                .Where(s => s.ShiftDate >= startDate && s.ShiftDate <= endDate)
                .OrderBy(s => s.ShiftDate)
                .ThenBy(s => s.StartTime)
                .ToListAsync();

            var shifts = shiftData.Select(s => new
            {
                Id = s.Id,
                EmployeeId = s.EmployeeId,
                EmployeeName = s.Employee != null
                    ? s.Employee.FirstName + " " + s.Employee.LastName
                    : "Unknown Employee",

                ShiftType = s.ShiftType.ToString(),
                ShiftDate = s.ShiftDate.ToString("yyyy-MM-dd"),
                StartTime = s.StartTime.ToString("yyyy-MM-ddTHH:mm:ss"),
                EndTime = s.EndTime.ToString("yyyy-MM-ddTHH:mm:ss"),

                Status = s.Status.ToString(),
                IsAccepted = s.IsAccepted
            }).ToList();

            return Json(shifts, JsonRequestBehavior.AllowGet);
        }

        // POST: /ManageUsers/AssignShift
        // In ManageUsersController.cs - Update AssignShift method

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> AssignShift(Shift model)
        {
            if (ModelState.IsValid)
            {
                // Set shift times based on type
                switch (model.ShiftType)
                {
                    case ShiftType.Morning:
                        model.StartTime = model.ShiftDate.AddHours(6);
                        model.EndTime = model.ShiftDate.AddHours(14);
                        break;
                    case ShiftType.Afternoon:
                        model.StartTime = model.ShiftDate.AddHours(14);
                        model.EndTime = model.ShiftDate.AddHours(22);
                        break;
                    case ShiftType.Night:
                        model.StartTime = model.ShiftDate.AddHours(22);
                        model.EndTime = model.ShiftDate.AddDays(1).AddHours(6);
                        break;
                }

                model.CreatedAt = DateTime.Now;
                model.CreatedBy = int.TryParse(User.Identity.GetUserId(), out var id) ? id : 0;
                model.Status = ShiftStatus.Scheduled;
                model.IsAccepted = false;

                _context.Shifts.Add(model);
                await _context.SaveChangesAsync();

                // Generate QR Code and Access Code
                var qrService = new QRCodeService();
                var qrCodeBase64 = qrService.GenerateShiftQRCode(model.Id, model.EmployeeId, model.ShiftDate);
                var accessCode = qrService.GenerateAccessCode(model.Id, model.EmployeeId, model.ShiftDate);

                model.QrCode = qrCodeBase64;
                model.AccessCode = accessCode;
                model.QrCodeGeneratedAt = DateTime.Now;
                model.AccessCodeGeneratedAt = DateTime.Now;
                model.QrCodeScanned = false;
                model.AccessCodeUsed = false;

                await _context.SaveChangesAsync();

                TempData["Success"] = $"Shift assigned successfully! Access Code: {accessCode}";
                return RedirectToAction("ShiftManagement");
            }

            ViewBag.Employees = new SelectList(_context.Employees.Where(e => e.Status == EmploymentStatus.Active), "Id", "FirstName");
            return View(model);
        }

        // In ManageUsersController.cs - Add action to regenerate access code

        [HttpPost]
        public async Task<JsonResult> RegenerateAccessCode(int shiftId)
        {
            try
            {
                var shift = await _context.Shifts.FindAsync(shiftId);
                if (shift == null)
                {
                    return Json(new { success = false, message = "Shift not found." });
                }

                var qrService = new QRCodeService();
                var newAccessCode = qrService.GenerateAccessCode(shift.Id, shift.EmployeeId, shift.ShiftDate);

                shift.AccessCode = newAccessCode;
                shift.AccessCodeGeneratedAt = DateTime.Now;
                shift.AccessCodeUsed = false;

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = $"Access Code regenerated successfully. New code: {newAccessCode}", accessCode = newAccessCode });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: /ManageUsers/EditShift/5
        public async Task<ActionResult> EditShift(int id)
        {
            var shift = await _context.Shifts
                .Include(s => s.Employee)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (shift == null)
            {
                return HttpNotFound();
            }

            ViewBag.Employees = new SelectList(_context.Employees.Where(e => e.Status == EmploymentStatus.Active), "Id", "FirstName", shift.EmployeeId);
            return View(shift);
        }

        // POST: /ManageUsers/EditShift/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> EditShift(Shift model)
        {
            var shift = await _context.Shifts.FindAsync(model.Id);

            if (shift == null)
            {
                return HttpNotFound();
            }

            shift.EmployeeId = model.EmployeeId;
            shift.ShiftDate = model.ShiftDate;
            shift.ShiftType = model.ShiftType;
            shift.Notes = model.Notes;

            // Update shift times
            switch (shift.ShiftType)
            {
                case ShiftType.Morning:
                    shift.StartTime = shift.ShiftDate.AddHours(6);
                    shift.EndTime = shift.ShiftDate.AddHours(14);
                    break;
                case ShiftType.Afternoon:
                    shift.StartTime = shift.ShiftDate.AddHours(14);
                    shift.EndTime = shift.ShiftDate.AddHours(22);
                    break;
                case ShiftType.Night:
                    shift.StartTime = shift.ShiftDate.AddHours(22);
                    shift.EndTime = shift.ShiftDate.AddDays(1).AddHours(6);
                    break;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Shift updated successfully!";
            return RedirectToAction("ShiftManagement");
        }

        // POST: /ManageUsers/DeleteShift/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteShift(int id)
        {
            var shift = await _context.Shifts.FindAsync(id);

            if (shift != null)
            {
                _context.Shifts.Remove(shift);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Shift deleted successfully!";
            }

            return RedirectToAction("ShiftManagement");
        }

        // GET: /ManageUsers/LeaveRequests
        public async Task<ActionResult> LeaveRequests()
        {
            var requests = await _context.LeaveRequests
                .Include(l => l.Employee)
                .OrderByDescending(l => l.RequestedAt)
                .ToListAsync();

            return View(requests);
        }


        // POST: /ManageUsers/ApproveLeave/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ApproveLeave(int id)
        {
            var request = await _context.LeaveRequests
                .Include(l => l.Employee)
                .FirstOrDefaultAsync(l => l.Id == id);

            if (request == null)
                return HttpNotFound();

            if (request.Status != LeaveStatus.Pending)
            {
                TempData["Error"] = "This leave request has already been reviewed.";
                return RedirectToAction("LeaveRequests");
            }

            request.Status = LeaveStatus.Approved;
            request.ReviewedAt = DateTime.Now;

            if (request.Employee != null)
            {
                if (request.LeaveType == LeaveType.Annual)
                    request.Employee.AnnualLeaveDays -= request.DaysRequested;

                if (request.LeaveType == LeaveType.Sick)
                    request.Employee.SickLeaveDays -= request.DaysRequested;

                if (request.LeaveType == LeaveType.FamilyResponsibility)
                    request.Employee.FamilyResponsibilityDays -= request.DaysRequested;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Leave request approved successfully.";
            return RedirectToAction("LeaveRequests");
        }


        // POST: /ManageUsers/RejectLeave/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> RejectLeave(int id, string rejectionReason)
        {
            var request = await _context.LeaveRequests.FindAsync(id);

            if (request == null)
                return HttpNotFound();

            if (request.Status != LeaveStatus.Pending)
            {
                TempData["Error"] = "This leave request has already been reviewed.";
                return RedirectToAction("LeaveRequests");
            }

            request.Status = LeaveStatus.Rejected;
            request.ReviewedAt = DateTime.Now;
            request.RejectionReason = rejectionReason ?? "No reason provided.";

            await _context.SaveChangesAsync();

            TempData["Success"] = "Leave request rejected successfully.";
            return RedirectToAction("LeaveRequests");
        }

        // GET: /ManageUsers/ShiftSwapRequests
        public async Task<ActionResult> ShiftSwapRequests()
        {
            var requests = await _context.ShiftSwapRequests
                .Include(s => s.RequestingEmployee)
                .Include(s => s.TargetEmployee)
                .Include(s => s.RequestingShift)
                .Include(s => s.TargetShift)
                .OrderByDescending(s => s.RequestedAt)
                .ToListAsync();

            return View(requests);
        }


        // POST: /ManageUsers/ApproveShiftSwap/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ApproveShiftSwap(int id)
        {
            var request = await _context.ShiftSwapRequests
                .Include(r => r.RequestingShift)
                .Include(r => r.TargetShift)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (request == null)
                return HttpNotFound();

            if (request.Status != SwapStatus.Pending)
            {
                TempData["Error"] = "This shift swap request has already been reviewed.";
                return RedirectToAction("ShiftSwapRequests");
            }

            var requestingShift = request.RequestingShift;
            var targetShift = request.TargetShift;

            if (requestingShift == null || targetShift == null)
            {
                TempData["Error"] = "One of the shifts no longer exists.";
                return RedirectToAction("ShiftSwapRequests");
            }

            var tempEmployeeId = requestingShift.EmployeeId;

            requestingShift.EmployeeId = targetShift.EmployeeId;
            targetShift.EmployeeId = tempEmployeeId;

            requestingShift.IsAccepted = false;
            targetShift.IsAccepted = false;

            requestingShift.Status = ShiftStatus.Scheduled;
            targetShift.Status = ShiftStatus.Scheduled;

            request.Status = SwapStatus.Approved;
            request.ReviewedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Shift swap approved successfully.";
            return RedirectToAction("ShiftSwapRequests");
        }


        // POST: /ManageUsers/RejectShiftSwap/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> RejectShiftSwap(int id, string rejectionReason)
        {
            var request = await _context.ShiftSwapRequests.FindAsync(id);

            if (request == null)
                return HttpNotFound();

            if (request.Status != SwapStatus.Pending)
            {
                TempData["Error"] = "This shift swap request has already been reviewed.";
                return RedirectToAction("ShiftSwapRequests");
            }

            request.Status = SwapStatus.Rejected;
            request.ReviewedAt = DateTime.Now;
            request.RejectionReason = rejectionReason ?? "No reason provided.";

            await _context.SaveChangesAsync();

            TempData["Success"] = "Shift swap rejected successfully.";
            return RedirectToAction("ShiftSwapRequests");
        }

        // GET: /ManageUsers/AttendanceManagement
        public async Task<ActionResult> AttendanceManagement(DateTime? startDate, DateTime? endDate)
        {
            var start = startDate ?? DateTime.Today.AddDays(-7);
            var end = endDate ?? DateTime.Today;

            var attendance = await _context.Attendances
                .Include(a => a.Employee)
                .Where(a => a.Date >= start && a.Date <= end)
                .OrderByDescending(a => a.Date)
                .ThenBy(a => a.Employee.FirstName)
                .ToListAsync();

            ViewBag.StartDate = start.ToString("yyyy-MM-dd");
            ViewBag.EndDate = end.ToString("yyyy-MM-dd");

            return View(attendance);
        }

        // GET: /ManageUsers/IncidentReports
        public async Task<ActionResult> IncidentReports()
        {
            var reports = await _context.IncidentReports
                .Include(i => i.Reporter)
                .OrderByDescending(i => i.CreatedAt)
                .ToListAsync();

            return View(reports);
        }


        // POST: /ManageUsers/UpdateIncidentStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UpdateIncidentStatus(int id, IncidentStatus status, string resolution)
        {
            var report = await _context.IncidentReports.FindAsync(id);

            if (report == null)
                return HttpNotFound();

            report.Status = status;

            if (status == IncidentStatus.Resolved || status == IncidentStatus.Closed)
            {
                report.Resolution = resolution ?? "";
                report.ResolvedAt = DateTime.Now;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Incident report updated successfully.";
            return RedirectToAction("IncidentReports");
        }

        // GET: /ManageUsers/OvertimeRequests
        public async Task<ActionResult> OvertimeRequests()
        {
            var requests = await _context.OvertimeRequests
                .Include(o => o.Employee)
                .OrderByDescending(o => o.RequestedAt)
                .ToListAsync();

            return View(requests);
        }


        // POST: /ManageUsers/ApproveOvertime
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ApproveOvertime(int id)
        {
            var request = await _context.OvertimeRequests.FindAsync(id);

            if (request == null)
                return HttpNotFound();

            if (request.Status != OvertimeStatus.Pending)
            {
                TempData["Error"] = "This overtime request has already been reviewed.";
                return RedirectToAction("OvertimeRequests");
            }

            request.Status = OvertimeStatus.Approved;
            request.ReviewedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Overtime request approved successfully.";
            return RedirectToAction("OvertimeRequests");
        }


        // POST: /ManageUsers/RejectOvertime
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> RejectOvertime(int id, string rejectionReason)
        {
            var request = await _context.OvertimeRequests.FindAsync(id);

            if (request == null)
                return HttpNotFound();

            if (request.Status != OvertimeStatus.Pending)
            {
                TempData["Error"] = "This overtime request has already been reviewed.";
                return RedirectToAction("OvertimeRequests");
            }

            request.Status = OvertimeStatus.Rejected;
            request.ReviewedAt = DateTime.Now;
            request.RejectionReason = rejectionReason ?? "No reason provided.";

            await _context.SaveChangesAsync();

            TempData["Success"] = "Overtime request rejected successfully.";
            return RedirectToAction("OvertimeRequests");
        }

        // GET: /ManageUsers/AttendanceQr
        public async Task<ActionResult> AttendanceQr()
        {
            var today = DateTime.Today;

            var qr = await _context.AttendanceQrCodes
                .Where(q => q.Date == today && q.IsActive)
                .OrderByDescending(q => q.GeneratedAt)
                .FirstOrDefaultAsync();

            return View(qr);
        }


        // POST: /ManageUsers/GenerateAttendanceQr
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> GenerateAttendanceQr()
        {
            var today = DateTime.Today;

            var oldCodes = await _context.AttendanceQrCodes
                .Where(q => q.Date == today && q.IsActive)
                .ToListAsync();

            foreach (var code in oldCodes)
            {
                code.IsActive = false;
            }

            var token = Guid.NewGuid().ToString("N");

            var qrCode = new AttendanceQrCode
            {
                Token = token,
                Date = today,
                GeneratedAt = DateTime.Now,
                ExpiresAt = DateTime.Now.AddHours(12),
                IsActive = true,
                GeneratedBy = User.Identity.Name
            };

            _context.AttendanceQrCodes.Add(qrCode);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Attendance QR code generated successfully.";
            return RedirectToAction("AttendanceQr");
        }


        // GET: /ManageUsers/AttendanceQrImage?token=...
        public ActionResult AttendanceQrImage(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return HttpNotFound();

            var scanUrl = Url.Action(
                "ScanAttendanceQr",
                "Staff",
                new { token = token },
                Request.Url.Scheme
            );

            using (var qrGenerator = new QRCodeGenerator())
            using (var qrData = qrGenerator.CreateQrCode(scanUrl, QRCodeGenerator.ECCLevel.Q))
            using (var qrCode = new QRCode(qrData))
            using (var bitmap = qrCode.GetGraphic(20))
            using (var stream = new MemoryStream())
            {
                bitmap.Save(stream, ImageFormat.Png);
                return File(stream.ToArray(), "image/png");
            }
        }

        // GET: /ManageUsers/AssignDeliveryDriver
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult> AssignDeliveryDriver(int orderId)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
            {
                return HttpNotFound();
            }

            var availableDrivers = await _context.Drivers
                .Include(d => d.Employee)
                .Where(d => d.Status == DriverStatus.Available && d.IsActive)
                .ToListAsync();

            ViewBag.Order = order;
            ViewBag.AvailableDrivers = availableDrivers;

            return View();
        }

        // POST: /ManageUsers/AssignDeliveryDriver
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> AssignDeliveryDriver(int orderId, int driverId)
        {
            var order = await _context.Orders.FindAsync(orderId);

            if (order == null)
            {
                return HttpNotFound();
            }

            var driver = await _context.Drivers.FindAsync(driverId);

            if (driver == null)
            {
                return HttpNotFound();
            }

            // Calculate delivery fee
            var distance = 5.0m; // Calculate based on address - simplified for demo
            var deliveryFee = driver.BaseDeliveryFee + (distance * driver.PerKmRate);

            var deliveryAssignment = new DeliveryAssignment
            {
                OrderId = order.Id,
                DriverId = driver.Id,
                AssignedAt = DateTime.Now,
                Status = DeliveryStatus.Assigned,
                DeliveryFee = deliveryFee,
                DistanceKm = distance,
                CreatedAt = DateTime.Now
            };

            _context.DeliveryAssignments.Add(deliveryAssignment);

            order.Status = OrderStatus.Dispatched;
            order.TrackingNumber = GenerateTrackingNumber();
            order.EstimatedDeliveryDate = DateTime.Now.AddHours(2);


            _context.OrderStatusHistories.Add(new OrderStatusHistory
            {
                OrderId = order.Id,
                Status = OrderStatus.Dispatched,
                Note = $"Order dispatched to driver: {driver.Employee.FirstName} {driver.Employee.LastName}",
                ChangedByUserId = User.Identity.GetUserId(),
                ChangedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Driver {driver.Employee.FirstName} {driver.Employee.LastName} assigned to order {order.OrderNumber}";
            return RedirectToAction("Details", "Order", new { id = order.Id });
        }

        private string GenerateTrackingNumber()
        {
            return $"TRK-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}";
        }

        // Add to ManageUsersController.cs

        // GET: /ManageUsers/AddDriver
        public ActionResult AddDriver()
        {
            return View(new AddDriverViewModel());
        }

        // POST: /ManageUsers/AddDriver
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> AddDriver(AddDriverViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Check if user already exists
                var existingUser = await _userManager.FindByEmailAsync(model.Email);
                var generatedPassword = GenerateRandomPassword();

                ApplicationUser user;
                bool isNewUser = false;

                if (existingUser != null)
                {
                    user = existingUser;

                    // Add Driver role if not already
                    if (!await _userManager.IsInRoleAsync(user.Id, "Driver"))
                    {
                        await _userManager.AddToRoleAsync(user.Id, "Driver");
                    }
                }
                else
                {
                    isNewUser = true;
                    // Create new user
                    user = new ApplicationUser
                    {
                        UserName = model.Email,
                        Email = model.Email,
                        FirstName = model.FirstName,
                        LastName = model.LastName,
                        SouthAfricanID = model.SouthAfricanID,
                        PhoneNumber = model.PhoneNumber,
                        CreatedAt = DateTime.Now,
                        IsActive = true,
                        EmailConfirmed = true
                    };

                    var result = await _userManager.CreateAsync(user, generatedPassword);

                    if (!result.Succeeded)
                    {
                        foreach (var error in result.Errors)
                        {
                            ModelState.AddModelError("", error);
                        }
                        return View(model);
                    }

                    // Add to Driver role
                    await _userManager.AddToRoleAsync(user.Id, "Driver");
                }

                // Create Employee record for the driver
                var employee = new Employee
                {
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    Email = model.Email,
                    PhoneNumber = model.PhoneNumber,
                    SouthAfricanID = model.SouthAfricanID,
                    DateOfBirth = model.DateOfBirth,
                    Role = EmployeeRole.Driver,
                    EmploymentType = EmploymentType.FullTime,
                    HireDate = model.HireDate,
                    HourlyRate = 0,
                    MonthlySalary = 0,
                    EmergencyContactName = model.EmergencyContactName,
                    EmergencyContactNumber = model.EmergencyContactNumber,
                    BankName = model.BankName,
                    AccountNumber = model.AccountNumber,
                    BranchCode = model.BranchCode,
                    UserId = user.Id,
                    CreatedAt = DateTime.Now,
                    Status = EmploymentStatus.Active
                };

                _context.Employees.Add(employee);
                await _context.SaveChangesAsync();

                // Create Driver record
                var driver = new Driver
                {
                    EmployeeId = employee.Id,
                    LicenseNumber = model.LicenseNumber,
                    VehicleNumber = model.VehicleNumber,
                    VehicleType = model.VehicleType,
                    Status = DriverStatus.Available,
                    IsActive = true,
                    BaseDeliveryFee = model.BaseDeliveryFee,
                    PerKmRate = model.PerKmRate,
                    CreatedAt = DateTime.Now
                };

                _context.Drivers.Add(driver);
                await _context.SaveChangesAsync();

                // Send welcome email
                if (model.SendWelcomeEmail)
                {
                    await SendDriverWelcomeEmailAsync(model.Email, model.FirstName, model.LastName, generatedPassword);
                }

                TempData["Success"] = $"Driver {model.Email} created successfully! Login details sent to their email.";
                return RedirectToAction("Index");
            }

            return View(model);
        }

        // Add SendDriverWelcomeEmailAsync method
        private async Task SendDriverWelcomeEmailAsync(string email, string firstName, string lastName, string password)
        {
            try
            {
                var subject = "Welcome to Scala Pharmacy - Your Driver Account Created";
                var loginUrl = $"{Request.Url.Scheme}://{Request.Url.Authority}/Account/Login";

                var body = $@"
            <!DOCTYPE html>
            <html>
            <head>
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; background: #0B4F6C; border-radius: 10px; overflow: hidden; }}
                    .header {{ background: #0B4F6C; padding: 30px; text-align: center; }}
                    .header h1 {{ color: white; margin: 0; font-size: 24px; }}
                    .content {{ background: white; padding: 30px; }}
                    .credentials {{ background: #f8f9fa; padding: 20px; border-radius: 8px; margin: 20px 0; border-left: 4px solid #0B4F6C; }}
                    .button {{ display: inline-block; padding: 12px 30px; background: #0B4F6C; color: white; text-decoration: none; border-radius: 5px; margin-top: 20px; }}
                    .footer {{ text-align: center; padding: 20px; font-size: 12px; color: #666; }}
                </style>
            </head>
            <body>
                <div class='container'>
                    <div class='header'>
                        <h1>Welcome to Scala Pharmacy!</h1>
                    </div>
                    <div class='content'>
                        <h2>Hello {firstName} {lastName},</h2>
                        <p>Your Driver account has been successfully created.</p>
                        
                        <div class='credentials'>
                            <strong>Login Credentials:</strong><br />
                            Email: <strong>{email}</strong><br />
                            Password: <strong>{password}</strong>
                        </div>
                        
                        <p><strong>Important:</strong> Please change your password after your first login.</p>
                        
                        <div style='text-align: center;'>
                            <a href='{loginUrl}' class='button'>Login to Your Account</a>
                        </div>
                        
                        <p>If you have any questions, please contact the system administrator.</p>
                        
                        <p>Best regards,<br />
                        <strong>Scala Pharmacy Team</strong></p>
                    </div>
                    <div class='footer'>
                        <p>&copy; {DateTime.Now.Year} Scala Pharmacy. All rights reserved.</p>
                    </div>
                </div>
            </body>
            </html>
        ";

                var smtpHost = "smtp.gmail.com";
                var smtpPort = 587;
                var smtpUser = "halaliswantshembeni@gmail.com";
                var smtpPassword = "gnfu eegf xzwf msbc";
                var fromEmail = "noreply@scalapharmacy.co.za";
                var fromName = "Scala Pharmacy";

                using (var client = new SmtpClient(smtpHost, smtpPort))
                {
                    client.EnableSsl = true;
                    client.Credentials = new NetworkCredential(smtpUser, smtpPassword);

                    var mailMessage = new MailMessage
                    {
                        From = new MailAddress(fromEmail, fromName),
                        Subject = subject,
                        Body = body,
                        IsBodyHtml = true
                    };
                    mailMessage.To.Add(email);

                    await client.SendMailAsync(mailMessage);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Email sending failed: {ex.Message}");
            }
        }



        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _context.Dispose();
                _userManager.Dispose();
                _roleManager.Dispose();
            }
            base.Dispose(disposing);
        }

        #endregion
    }
}