
namespace ScalaPharmacy.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddDriverGPS : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.DeliveryAssignments", "PickupLatitude", c => c.Double());
            AddColumn("dbo.DeliveryAssignments", "PickupLongitude", c => c.Double());
            AddColumn("dbo.DeliveryAssignments", "DeliveryLatitude", c => c.Double());
            AddColumn("dbo.DeliveryAssignments", "DeliveryLongitude", c => c.Double());
            AddColumn("dbo.DeliveryAssignments", "ReceiverName", c => c.String());
            AddColumn("dbo.DeliveryAssignments", "ReceiverSignature", c => c.String());
            AddColumn("dbo.Drivers", "CurrentLatitude", c => c.Double());
            AddColumn("dbo.Drivers", "CurrentLongitude", c => c.Double());
            AddColumn("dbo.Drivers", "LastLocationUpdatedAt", c => c.DateTime());
            AddColumn("dbo.Drivers", "IsOnline", c => c.Boolean(nullable: false));
        }
        
        public override void Down()
        {
            DropColumn("dbo.Drivers", "IsOnline");
            DropColumn("dbo.Drivers", "LastLocationUpdatedAt");
            DropColumn("dbo.Drivers", "CurrentLongitude");
            DropColumn("dbo.Drivers", "CurrentLatitude");
            DropColumn("dbo.DeliveryAssignments", "ReceiverSignature");
            DropColumn("dbo.DeliveryAssignments", "ReceiverName");
            DropColumn("dbo.DeliveryAssignments", "DeliveryLongitude");
            DropColumn("dbo.DeliveryAssignments", "DeliveryLatitude");
            DropColumn("dbo.DeliveryAssignments", "PickupLongitude");
            DropColumn("dbo.DeliveryAssignments", "PickupLatitude");
        }
    }
}
