namespace ScalaPharmacy.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class shiftQR : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Shifts", "QrCode", c => c.String());
            AddColumn("dbo.Shifts", "AccessCode", c => c.String());
            AddColumn("dbo.Shifts", "QrCodeScanned", c => c.Boolean(nullable: false));
            AddColumn("dbo.Shifts", "AccessCodeUsed", c => c.Boolean(nullable: false));
            AddColumn("dbo.Shifts", "QrCodeGeneratedAt", c => c.DateTime());
            AddColumn("dbo.Shifts", "AccessCodeGeneratedAt", c => c.DateTime());
        }
        
        public override void Down()
        {
            DropColumn("dbo.Shifts", "AccessCodeGeneratedAt");
            DropColumn("dbo.Shifts", "QrCodeGeneratedAt");
            DropColumn("dbo.Shifts", "AccessCodeUsed");
            DropColumn("dbo.Shifts", "QrCodeScanned");
            DropColumn("dbo.Shifts", "AccessCode");
            DropColumn("dbo.Shifts", "QrCode");
        }
    }
}
