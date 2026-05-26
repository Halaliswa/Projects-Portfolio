namespace ScalaPharmacy.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class Driver : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.DeliveryAssignments",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        OrderId = c.Int(nullable: false),
                        DriverId = c.Int(nullable: false),
                        AssignedAt = c.DateTime(nullable: false),
                        PickedUpAt = c.DateTime(),
                        OutForDeliveryAt = c.DateTime(),
                        DeliveredAt = c.DateTime(),
                        Status = c.Int(nullable: false),
                        DeliveryNotes = c.String(maxLength: 500),
                        FailureReason = c.String(maxLength: 500),
                        DeliveryFee = c.Decimal(nullable: false, precision: 18, scale: 2),
                        DistanceKm = c.Decimal(nullable: false, precision: 18, scale: 2),
                        SignatureUrl = c.String(),
                        ProofOfDeliveryImage = c.String(),
                        CreatedAt = c.DateTime(nullable: false),
                        UpdatedAt = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Drivers", t => t.DriverId, cascadeDelete: true)
                .ForeignKey("dbo.Orders", t => t.OrderId)
                .Index(t => t.OrderId)
                .Index(t => t.DriverId);
            
            CreateTable(
                "dbo.Drivers",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        EmployeeId = c.Int(nullable: false),
                        LicenseNumber = c.String(nullable: false, maxLength: 50),
                        VehicleNumber = c.String(nullable: false, maxLength: 20),
                        VehicleType = c.String(nullable: false, maxLength: 50),
                        Status = c.Int(nullable: false),
                        IsActive = c.Boolean(nullable: false),
                        BaseDeliveryFee = c.Decimal(nullable: false, precision: 18, scale: 2),
                        PerKmRate = c.Decimal(nullable: false, precision: 18, scale: 2),
                        CreatedAt = c.DateTime(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Employees", t => t.EmployeeId, cascadeDelete: true)
                .Index(t => t.EmployeeId);
            
            AddColumn("dbo.Orders", "TrackingNumber", c => c.String());
            AddColumn("dbo.Orders", "EstimatedDeliveryDate", c => c.DateTime());
            AddColumn("dbo.Orders", "ActualDeliveryDate", c => c.DateTime());
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.DeliveryAssignments", "OrderId", "dbo.Orders");
            DropForeignKey("dbo.Drivers", "EmployeeId", "dbo.Employees");
            DropForeignKey("dbo.DeliveryAssignments", "DriverId", "dbo.Drivers");
            DropIndex("dbo.Drivers", new[] { "EmployeeId" });
            DropIndex("dbo.DeliveryAssignments", new[] { "DriverId" });
            DropIndex("dbo.DeliveryAssignments", new[] { "OrderId" });
            DropColumn("dbo.Orders", "ActualDeliveryDate");
            DropColumn("dbo.Orders", "EstimatedDeliveryDate");
            DropColumn("dbo.Orders", "TrackingNumber");
            DropTable("dbo.Drivers");
            DropTable("dbo.DeliveryAssignments");
        }
    }
}
