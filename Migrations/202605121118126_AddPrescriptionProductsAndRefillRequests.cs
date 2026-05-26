
namespace ScalaPharmacy.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddPrescriptionProductsAndRefillRequests : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.PrescriptionProducts",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        PrescriptionId = c.Int(nullable: false),
                        ProductId = c.Int(nullable: false),
                        Quantity = c.Int(nullable: false),
                        DosageInstruction = c.String(),
                        CreatedAt = c.DateTime(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Prescriptions", t => t.PrescriptionId, cascadeDelete: true)
                .ForeignKey("dbo.Products", t => t.ProductId, cascadeDelete: true)
                .Index(t => t.PrescriptionId)
                .Index(t => t.ProductId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.PrescriptionProducts", "ProductId", "dbo.Products");
            DropForeignKey("dbo.PrescriptionProducts", "PrescriptionId", "dbo.Prescriptions");
            DropIndex("dbo.PrescriptionProducts", new[] { "ProductId" });
            DropIndex("dbo.PrescriptionProducts", new[] { "PrescriptionId" });
            DropTable("dbo.PrescriptionProducts");
        }
    }
}
