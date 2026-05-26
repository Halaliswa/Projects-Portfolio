namespace ScalaPharmacy.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddInrement2 : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.Attendances",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        EmployeeId = c.Int(nullable: false),
                        Date = c.DateTime(nullable: false),
                        ClockInTime = c.DateTime(),
                        ClockOutTime = c.DateTime(),
                        HoursWorked = c.Decimal(nullable: false, precision: 18, scale: 2),
                        OvertimeHours = c.Decimal(nullable: false, precision: 18, scale: 2),
                        Status = c.Int(nullable: false),
                        Notes = c.String(),
                        CreatedAt = c.DateTime(nullable: false),
                        UpdatedAt = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Employees", t => t.EmployeeId, cascadeDelete: true)
                .Index(t => t.EmployeeId);
            
            CreateTable(
                "dbo.Employees",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        FirstName = c.String(nullable: false, maxLength: 50),
                        LastName = c.String(nullable: false, maxLength: 50),
                        Email = c.String(nullable: false),
                        PhoneNumber = c.String(nullable: false),
                        SouthAfricanID = c.String(nullable: false, maxLength: 13),
                        DateOfBirth = c.DateTime(nullable: false),
                        Role = c.Int(nullable: false),
                        EmploymentType = c.Int(nullable: false),
                        Status = c.Int(nullable: false),
                        HireDate = c.DateTime(nullable: false),
                        HourlyRate = c.Decimal(nullable: false, precision: 18, scale: 2),
                        MonthlySalary = c.Decimal(nullable: false, precision: 18, scale: 2),
                        EmergencyContactName = c.String(maxLength: 100),
                        EmergencyContactNumber = c.String(),
                        BankName = c.String(maxLength: 50),
                        AccountNumber = c.String(maxLength: 50),
                        BranchCode = c.String(maxLength: 20),
                        AnnualLeaveDays = c.Decimal(nullable: false, precision: 18, scale: 2),
                        SickLeaveDays = c.Decimal(nullable: false, precision: 18, scale: 2),
                        FamilyResponsibilityDays = c.Decimal(nullable: false, precision: 18, scale: 2),
                        UserId = c.String(),
                        CreatedAt = c.DateTime(nullable: false),
                        UpdatedAt = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.IncidentReports",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        ReportedBy = c.Int(nullable: false),
                        IncidentType = c.Int(nullable: false),
                        IncidentDateTime = c.DateTime(nullable: false),
                        Location = c.String(nullable: false, maxLength: 200),
                        Description = c.String(nullable: false, maxLength: 2000),
                        PeopleInvolved = c.String(),
                        Witnesses = c.String(),
                        Status = c.Int(nullable: false),
                        Resolution = c.String(),
                        ResolvedAt = c.DateTime(),
                        ResolvedBy = c.Int(),
                        Attachments = c.String(),
                        CreatedAt = c.DateTime(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Employees", t => t.ReportedBy, cascadeDelete: true)
                .Index(t => t.ReportedBy);
            
            CreateTable(
                "dbo.LeaveRequests",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        EmployeeId = c.Int(nullable: false),
                        LeaveType = c.Int(nullable: false),
                        StartDate = c.DateTime(nullable: false),
                        EndDate = c.DateTime(nullable: false),
                        Reason = c.String(nullable: false, maxLength: 500),
                        Status = c.Int(nullable: false),
                        RejectionReason = c.String(),
                        RequestedAt = c.DateTime(nullable: false),
                        ReviewedAt = c.DateTime(),
                        ReviewedBy = c.Int(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Employees", t => t.EmployeeId, cascadeDelete: true)
                .Index(t => t.EmployeeId);
            
            CreateTable(
                "dbo.OvertimeRequests",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        EmployeeId = c.Int(nullable: false),
                        Date = c.DateTime(nullable: false),
                        StartTime = c.DateTime(nullable: false),
                        EndTime = c.DateTime(nullable: false),
                        Reason = c.String(maxLength: 500),
                        Status = c.Int(nullable: false),
                        RejectionReason = c.String(),
                        RequestedAt = c.DateTime(nullable: false),
                        ReviewedAt = c.DateTime(),
                        ReviewedBy = c.Int(),
                        IsPaid = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Employees", t => t.EmployeeId, cascadeDelete: true)
                .Index(t => t.EmployeeId);
            
            CreateTable(
                "dbo.Payrolls",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        EmployeeId = c.Int(nullable: false),
                        Year = c.Int(nullable: false),
                        Month = c.Int(nullable: false),
                        BasicSalary = c.Decimal(nullable: false, precision: 18, scale: 2),
                        OvertimePay = c.Decimal(nullable: false, precision: 18, scale: 2),
                        HolidayPay = c.Decimal(nullable: false, precision: 18, scale: 2),
                        Allowances = c.Decimal(nullable: false, precision: 18, scale: 2),
                        Bonus = c.Decimal(nullable: false, precision: 18, scale: 2),
                        Tax = c.Decimal(nullable: false, precision: 18, scale: 2),
                        UIF = c.Decimal(nullable: false, precision: 18, scale: 2),
                        Pension = c.Decimal(nullable: false, precision: 18, scale: 2),
                        MedicalAid = c.Decimal(nullable: false, precision: 18, scale: 2),
                        OtherDeductions = c.Decimal(nullable: false, precision: 18, scale: 2),
                        Status = c.Int(nullable: false),
                        PaymentReference = c.String(),
                        BankReference = c.String(),
                        CreatedAt = c.DateTime(nullable: false),
                        ProcessedAt = c.DateTime(),
                        PaidAt = c.DateTime(),
                        ProcessedBy = c.Int(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Employees", t => t.EmployeeId, cascadeDelete: true)
                .Index(t => t.EmployeeId);
            
            CreateTable(
                "dbo.Shifts",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        EmployeeId = c.Int(nullable: false),
                        ShiftType = c.Int(nullable: false),
                        ShiftDate = c.DateTime(nullable: false),
                        StartTime = c.DateTime(nullable: false),
                        EndTime = c.DateTime(nullable: false),
                        Status = c.Int(nullable: false),
                        IsAccepted = c.Boolean(nullable: false),
                        AcceptedAt = c.DateTime(),
                        Notes = c.String(),
                        CreatedAt = c.DateTime(nullable: false),
                        CreatedBy = c.Int(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Employees", t => t.EmployeeId, cascadeDelete: true)
                .Index(t => t.EmployeeId);
            
            CreateTable(
                "dbo.ShiftSwapRequests",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        RequestingEmployeeId = c.Int(nullable: false),
                        TargetEmployeeId = c.Int(nullable: false),
                        RequestingShiftId = c.Int(nullable: false),
                        TargetShiftId = c.Int(nullable: false),
                        Reason = c.String(maxLength: 500),
                        Status = c.Int(nullable: false),
                        RejectionReason = c.String(),
                        RequestedAt = c.DateTime(nullable: false),
                        ReviewedAt = c.DateTime(),
                        ReviewedBy = c.Int(),
                        Employee_Id = c.Int(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Employees", t => t.RequestingEmployeeId)
                .ForeignKey("dbo.Shifts", t => t.RequestingShiftId)
                .ForeignKey("dbo.Employees", t => t.TargetEmployeeId)
                .ForeignKey("dbo.Shifts", t => t.TargetShiftId)
                .ForeignKey("dbo.Employees", t => t.Employee_Id)
                .Index(t => t.RequestingEmployeeId)
                .Index(t => t.TargetEmployeeId)
                .Index(t => t.RequestingShiftId)
                .Index(t => t.TargetShiftId)
                .Index(t => t.Employee_Id);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.ShiftSwapRequests", "Employee_Id", "dbo.Employees");
            DropForeignKey("dbo.ShiftSwapRequests", "TargetShiftId", "dbo.Shifts");
            DropForeignKey("dbo.ShiftSwapRequests", "TargetEmployeeId", "dbo.Employees");
            DropForeignKey("dbo.ShiftSwapRequests", "RequestingShiftId", "dbo.Shifts");
            DropForeignKey("dbo.ShiftSwapRequests", "RequestingEmployeeId", "dbo.Employees");
            DropForeignKey("dbo.Shifts", "EmployeeId", "dbo.Employees");
            DropForeignKey("dbo.Payrolls", "EmployeeId", "dbo.Employees");
            DropForeignKey("dbo.OvertimeRequests", "EmployeeId", "dbo.Employees");
            DropForeignKey("dbo.LeaveRequests", "EmployeeId", "dbo.Employees");
            DropForeignKey("dbo.IncidentReports", "ReportedBy", "dbo.Employees");
            DropForeignKey("dbo.Attendances", "EmployeeId", "dbo.Employees");
            DropIndex("dbo.ShiftSwapRequests", new[] { "Employee_Id" });
            DropIndex("dbo.ShiftSwapRequests", new[] { "TargetShiftId" });
            DropIndex("dbo.ShiftSwapRequests", new[] { "RequestingShiftId" });
            DropIndex("dbo.ShiftSwapRequests", new[] { "TargetEmployeeId" });
            DropIndex("dbo.ShiftSwapRequests", new[] { "RequestingEmployeeId" });
            DropIndex("dbo.Shifts", new[] { "EmployeeId" });
            DropIndex("dbo.Payrolls", new[] { "EmployeeId" });
            DropIndex("dbo.OvertimeRequests", new[] { "EmployeeId" });
            DropIndex("dbo.LeaveRequests", new[] { "EmployeeId" });
            DropIndex("dbo.IncidentReports", new[] { "ReportedBy" });
            DropIndex("dbo.Attendances", new[] { "EmployeeId" });
            DropTable("dbo.ShiftSwapRequests");
            DropTable("dbo.Shifts");
            DropTable("dbo.Payrolls");
            DropTable("dbo.OvertimeRequests");
            DropTable("dbo.LeaveRequests");
            DropTable("dbo.IncidentReports");
            DropTable("dbo.Employees");
            DropTable("dbo.Attendances");
        }
    }
}
