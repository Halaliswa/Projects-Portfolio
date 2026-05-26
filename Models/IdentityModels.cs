using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.EntityFramework;

namespace ScalaPharmacy.Models
{
    // You can add profile data for the user by adding more properties to your ApplicationUser class, please visit https://go.microsoft.com/fwlink/?LinkID=317594 to learn more.
    public class ApplicationUser : IdentityUser
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string SouthAfricanID { get; set; } = string.Empty;
        public DateTime? DateOfBirth { get; set; }
        public string MedicalAidNumber { get; set; }
        public string MedicalAidName { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;
        public bool IsTwoFactorEnabled { get; set; } = false;


        public virtual ICollection<CustomerAllergy> Allergies { get; set; } = new List<CustomerAllergy>();
        public virtual ICollection<CustomerMedicalHistory> MedicalHistories { get; set; } = new List<CustomerMedicalHistory>();
        public virtual ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();
        public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
        public virtual ICollection<SupportTicket> SupportTickets { get; set; } = new List<SupportTicket>();


        public async Task<ClaimsIdentity> GenerateUserIdentityAsync(UserManager<ApplicationUser> manager)
        {
            // Note the authenticationType must match the one defined in CookieAuthenticationOptions.AuthenticationType
            var userIdentity = await manager.CreateIdentityAsync(this, DefaultAuthenticationTypes.ApplicationCookie);
            // Add custom user claims here
            return userIdentity;
        }
    }

    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext()
            : base("DefaultConnection", throwIfV1Schema: false)
        {
        }
        public DbSet<CustomerAllergy> CustomerAllergies { get; set; }
        public DbSet<CustomerMedicalHistory> CustomerMedicalHistories { get; set; }
        public DbSet<Prescription> Prescriptions { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<InventoryBatch> InventoryBatches { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<OrderPrescription> OrderPrescriptions { get; set; }
        public DbSet<OrderStatusHistory> OrderStatusHistories { get; set; }
        public DbSet<SupportTicket> SupportTickets { get; set; }
        public DbSet<TicketResponse> TicketResponses { get; set; }
        // Add to ApplicationDbContext.cs
        public DbSet<Employee> Employees { get; set; }
        public DbSet<Shift> Shifts { get; set; }
        public DbSet<Attendance> Attendances { get; set; }
        public DbSet<LeaveRequest> LeaveRequests { get; set; }
        public DbSet<IncidentReport> IncidentReports { get; set; }
        public DbSet<OvertimeRequest> OvertimeRequests { get; set; }
        public DbSet<ShiftSwapRequest> ShiftSwapRequests { get; set; }
        public DbSet<Payroll> Payrolls { get; set; }
        public DbSet<AttendanceQrCode> AttendanceQrCodes { get; set; }
        public DbSet<Driver> Drivers { get; set; }
        public DbSet<DeliveryAssignment> DeliveryAssignments { get; set; }

        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<StockOrder> StockOrders { get; set; }
        public DbSet<StockOrderItem> StockOrderItems { get; set; }
        public DbSet<RefillRequest> RefillRequests { get; set; }
        public DbSet<PrescriptionProduct> PrescriptionProducts { get; set; }
      

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            modelBuilder.Entity<InventoryBatch>()
                .HasRequired(i => i.Product)
                .WithMany(p => p.Batches)
                .HasForeignKey(i => i.ProductId)
                .WillCascadeOnDelete(false);

            modelBuilder.Entity<ShiftSwapRequest>()
      .HasRequired(s => s.RequestingEmployee)
      .WithMany()
      .HasForeignKey(s => s.RequestingEmployeeId)
      .WillCascadeOnDelete(false);

            modelBuilder.Entity<ShiftSwapRequest>()
                .HasRequired(s => s.TargetEmployee)
                .WithMany()
                .HasForeignKey(s => s.TargetEmployeeId)
                .WillCascadeOnDelete(false);

            modelBuilder.Entity<ShiftSwapRequest>()
                .HasRequired(s => s.RequestingShift)
                .WithMany()
                .HasForeignKey(s => s.RequestingShiftId)
                .WillCascadeOnDelete(false);

            modelBuilder.Entity<ShiftSwapRequest>()
                .HasRequired(s => s.TargetShift)
                .WithMany()
                .HasForeignKey(s => s.TargetShiftId)
                .WillCascadeOnDelete(false);

            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<DeliveryAssignment>()
                .HasRequired(d => d.Order)
                .WithMany(o => o.DeliveryAssignments)
                .HasForeignKey(d => d.OrderId)
                .WillCascadeOnDelete(false);
        }
        public static ApplicationDbContext Create()
        {
            return new ApplicationDbContext();
        }


    }
}