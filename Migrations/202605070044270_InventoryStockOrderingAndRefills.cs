
namespace ScalaPharmacy.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class InventoryStockOrderingAndRefills : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.RefillRequests",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        UserId = c.String(maxLength: 128),
                        ProductId = c.Int(nullable: false),
                        PrescriptionId = c.Int(),
                        RequestedQuantity = c.Int(nullable: false),
                        RequestedAt = c.DateTime(nullable: false),
                        Status = c.Int(nullable: false),
                        CustomerNote = c.String(),
                        StaffNote = c.String(),
                        ReviewedAt = c.DateTime(),
                        ReviewedByUserId = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Prescriptions", t => t.PrescriptionId)
                .ForeignKey("dbo.Products", t => t.ProductId, cascadeDelete: true)
                .ForeignKey("dbo.AspNetUsers", t => t.UserId)
                .Index(t => t.UserId)
                .Index(t => t.ProductId)
                .Index(t => t.PrescriptionId);
            
            CreateTable(
                "dbo.StockOrderItems",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        StockOrderId = c.Int(nullable: false),
                        ProductId = c.Int(nullable: false),
                        QuantityOrdered = c.Int(nullable: false),
                        QuantityReceived = c.Int(nullable: false),
                        EstimatedUnitCost = c.Decimal(nullable: false, precision: 18, scale: 2),
                        ActualUnitCost = c.Decimal(nullable: false, precision: 18, scale: 2),
                        BatchNumber = c.String(),
                        ExpiryDate = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Products", t => t.ProductId, cascadeDelete: true)
                .ForeignKey("dbo.StockOrders", t => t.StockOrderId, cascadeDelete: true)
                .Index(t => t.StockOrderId)
                .Index(t => t.ProductId);
            
            CreateTable(
                "dbo.StockOrders",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        StockOrderNumber = c.String(nullable: false),
                        SupplierId = c.Int(nullable: false),
                        OrderDate = c.DateTime(nullable: false),
                        ExpectedDeliveryDate = c.DateTime(),
                        ReceivedDate = c.DateTime(),
                        Status = c.Int(nullable: false),
                        TotalEstimatedCost = c.Decimal(nullable: false, precision: 18, scale: 2),
                        Notes = c.String(),
                        CreatedByUserId = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Suppliers", t => t.SupplierId, cascadeDelete: true)
                .Index(t => t.SupplierId);
            
            CreateTable(
                "dbo.Suppliers",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        SupplierName = c.String(nullable: false, maxLength: 150),
                        ContactPerson = c.String(maxLength: 100),
                        PhoneNumber = c.String(maxLength: 20),
                        EmailAddress = c.String(maxLength: 150),
                        Address = c.String(maxLength: 250),
                        IsActive = c.Boolean(nullable: false),
                        CreatedAt = c.DateTime(nullable: false),
                    })
                .PrimaryKey(t => t.Id);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.StockOrders", "SupplierId", "dbo.Suppliers");
            DropForeignKey("dbo.StockOrderItems", "StockOrderId", "dbo.StockOrders");
            DropForeignKey("dbo.StockOrderItems", "ProductId", "dbo.Products");
            DropForeignKey("dbo.RefillRequests", "UserId", "dbo.AspNetUsers");
            DropForeignKey("dbo.RefillRequests", "ProductId", "dbo.Products");
            DropForeignKey("dbo.RefillRequests", "PrescriptionId", "dbo.Prescriptions");
            DropIndex("dbo.StockOrders", new[] { "SupplierId" });
            DropIndex("dbo.StockOrderItems", new[] { "ProductId" });
            DropIndex("dbo.StockOrderItems", new[] { "StockOrderId" });
            DropIndex("dbo.RefillRequests", new[] { "PrescriptionId" });
            DropIndex("dbo.RefillRequests", new[] { "ProductId" });
            DropIndex("dbo.RefillRequests", new[] { "UserId" });
            DropTable("dbo.Suppliers");
            DropTable("dbo.StockOrders");
            DropTable("dbo.StockOrderItems");
            DropTable("dbo.RefillRequests");
        }
    }
}
