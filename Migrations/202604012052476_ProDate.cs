namespace ScalaPharmacy.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class ProDate : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Products", "CreatedAt", c => c.DateTime(nullable: false));
        }
        
        public override void Down()
        {
            DropColumn("dbo.Products", "CreatedAt");
        }
    }
}
