namespace ScalaPharmacy.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddAttendanceQrCode : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.AttendanceQrCodes",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Token = c.String(nullable: false),
                        Date = c.DateTime(nullable: false),
                        GeneratedAt = c.DateTime(nullable: false),
                        ExpiresAt = c.DateTime(nullable: false),
                        IsActive = c.Boolean(nullable: false),
                        GeneratedBy = c.String(),
                    })
                .PrimaryKey(t => t.Id);
            
        }
        
        public override void Down()
        {
            DropTable("dbo.AttendanceQrCodes");
        }
    }
}
