using ScalaPharmacy.Models;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.EntityFramework;
using Microsoft.AspNet.Identity.Owin;
using Microsoft.Owin;
using Microsoft.Owin.Security.Cookies;
using Owin;
using System;

namespace ScalaPharmacy
{
    public partial class Startup
    {
        public void ConfigureAuth(IAppBuilder app)
        {
            // Configure OWIN contexts
            app.CreatePerOwinContext(ApplicationDbContext.Create);
            app.CreatePerOwinContext<ApplicationUserManager>(ApplicationUserManager.Create);
            app.CreatePerOwinContext<ApplicationSignInManager>(ApplicationSignInManager.Create);

            // Cookie Authentication
            app.UseCookieAuthentication(new CookieAuthenticationOptions
            {
                AuthenticationType = DefaultAuthenticationTypes.ApplicationCookie,
                LoginPath = new PathString("/Account/Login"),
                Provider = new CookieAuthenticationProvider
                {
                    OnValidateIdentity = SecurityStampValidator
                        .OnValidateIdentity<ApplicationUserManager, ApplicationUser>(
                            validateInterval: TimeSpan.FromMinutes(30),
                            regenerateIdentity: (manager, user) =>
                                user.GenerateUserIdentityAsync(manager))
                }
            });

            app.UseExternalSignInCookie(DefaultAuthenticationTypes.ExternalCookie);
            app.UseTwoFactorSignInCookie(DefaultAuthenticationTypes.TwoFactorCookie, TimeSpan.FromMinutes(5));
            app.UseTwoFactorRememberBrowserCookie(DefaultAuthenticationTypes.TwoFactorRememberBrowserCookie);

            // Seed roles and admin
            CreateRolesAndAdminUser();
        }

        private void CreateRolesAndAdminUser()
        {
            using (var context = new ApplicationDbContext())
            {
                var roleManager = new RoleManager<IdentityRole>(new RoleStore<IdentityRole>(context));
                var userManager = new UserManager<ApplicationUser>(new UserStore<ApplicationUser>(context));

                // ✅ Create all roles including Employee
                string[] roles = { "Admin", "Customer", "Pharmacist", "Manager", "Employee", "Driver" };

                foreach (var role in roles)
                {
                    if (!roleManager.RoleExists(role))
                    {
                        roleManager.Create(new IdentityRole(role));
                    }
                }

                // ✅ Create Admin User
                var adminEmail = "admin@scalapharmacy.co.za";
                var adminUser = userManager.FindByEmail(adminEmail);

                if (adminUser == null)
                {
                    var user = new ApplicationUser
                    {
                        UserName = adminEmail,
                        Email = adminEmail,
                        FirstName = "System",
                        LastName = "Administrator",
                        SouthAfricanID = "ADMIN001",
                        EmailConfirmed = true,
                        IsActive = true,
                        CreatedAt = DateTime.Now
                    };

                    string adminPassword = "Admin@123456";

                    var result = userManager.Create(user, adminPassword);

                    if (result.Succeeded)
                    {
                        userManager.AddToRole(user.Id, "Admin");
                        userManager.AddToRole(user.Id, "Manager");
                        userManager.AddToRole(user.Id, "Pharmacist");
                    }
                }
                else
                {
                    // ✅ Ensure admin roles are always assigned
                    if (!userManager.IsInRole(adminUser.Id, "Admin"))
                        userManager.AddToRole(adminUser.Id, "Admin");

                    if (!userManager.IsInRole(adminUser.Id, "Manager"))
                        userManager.AddToRole(adminUser.Id, "Manager");

                    if (!userManager.IsInRole(adminUser.Id, "Pharmacist"))
                        userManager.AddToRole(adminUser.Id, "Pharmacist");
                }

                context.SaveChanges();
            }
        }
    }
}