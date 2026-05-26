
namespace ScalaPharmacy.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddDeliveryCodeToDeliveryAssignment : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.DeliveryAssignments", "DeliveryCode", c => c.String(maxLength: 20));
        }
        
        public override void Down()
        {
            DropColumn("dbo.DeliveryAssignments", "DeliveryCode");
        }
    }
}
