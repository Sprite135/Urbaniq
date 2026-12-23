using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecommerce.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AlignRelationsAndCatalogFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Repair drift in existing installations. These columns were already optional
            // in the previous EF snapshot; scaffolding cannot detect physical SQL drift.
            migrationBuilder.Sql(@"
                IF EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('Orders') AND name='AddressId' AND is_nullable=0)
                    ALTER TABLE dbo.Orders ALTER COLUMN AddressId uniqueidentifier NULL;
                IF EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('OrderItems') AND name='ProductId' AND is_nullable=0)
                    ALTER TABLE dbo.OrderItems ALTER COLUMN ProductId uniqueidentifier NULL;
                IF EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('OrderItems') AND name='ProductVariantId' AND is_nullable=0)
                    ALTER TABLE dbo.OrderItems ALTER COLUMN ProductVariantId uniqueidentifier NULL;
                IF EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name='FK_OrderItems_Products_ProductId' AND delete_referential_action<>0)
                BEGIN
                    ALTER TABLE dbo.OrderItems DROP CONSTRAINT FK_OrderItems_Products_ProductId;
                    ALTER TABLE dbo.OrderItems WITH CHECK ADD CONSTRAINT FK_OrderItems_Products_ProductId
                        FOREIGN KEY(ProductId) REFERENCES dbo.Products(Id) ON DELETE NO ACTION;
                END;
                INSERT INTO dbo.ProductImages(Id,ProductId,ImageUrl,Color,DisplayOrder,IsPrimary)
                SELECT NEWID(),p.Id,p.Image,NULL,0,1 FROM dbo.Products p
                WHERE p.Image IS NOT NULL AND LEN(LTRIM(RTRIM(p.Image)))>0
                    AND NOT EXISTS(SELECT 1 FROM dbo.ProductImages i WHERE i.ProductId=p.Id);");

            migrationBuilder.AddColumn<Guid>(
                name: "AssignedUserId",
                table: "Coupons",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AutoCouponRuleId",
                table: "Coupons",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CouponUsers_OrderId",
                table: "CouponUsers",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_CouponUsers_UserId",
                table: "CouponUsers",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Coupons_AssignedUserId",
                table: "Coupons",
                column: "AssignedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Coupons_AutoCouponRuleId_AssignedUserId",
                table: "Coupons",
                columns: new[] { "AutoCouponRuleId", "AssignedUserId" },
                unique: true,
                filter: "[AutoCouponRuleId] IS NOT NULL AND [AssignedUserId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Coupons_AutoCouponRules_AutoCouponRuleId",
                table: "Coupons",
                column: "AutoCouponRuleId",
                principalTable: "AutoCouponRules",
                principalColumn: "RuleId");

            migrationBuilder.AddForeignKey(
                name: "FK_Coupons_Users_AssignedUserId",
                table: "Coupons",
                column: "AssignedUserId",
                principalTable: "Users",
                principalColumn: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_CouponUsers_Orders_OrderId",
                table: "CouponUsers",
                column: "OrderId",
                principalTable: "Orders",
                principalColumn: "OrderId");

            migrationBuilder.AddForeignKey(
                name: "FK_CouponUsers_Users_UserId",
                table: "CouponUsers",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Coupons_AutoCouponRules_AutoCouponRuleId",
                table: "Coupons");

            migrationBuilder.DropForeignKey(
                name: "FK_Coupons_Users_AssignedUserId",
                table: "Coupons");

            migrationBuilder.DropForeignKey(
                name: "FK_CouponUsers_Orders_OrderId",
                table: "CouponUsers");

            migrationBuilder.DropForeignKey(
                name: "FK_CouponUsers_Users_UserId",
                table: "CouponUsers");

            migrationBuilder.DropIndex(
                name: "IX_CouponUsers_OrderId",
                table: "CouponUsers");

            migrationBuilder.DropIndex(
                name: "IX_CouponUsers_UserId",
                table: "CouponUsers");

            migrationBuilder.DropIndex(
                name: "IX_Coupons_AssignedUserId",
                table: "Coupons");

            migrationBuilder.DropIndex(
                name: "IX_Coupons_AutoCouponRuleId_AssignedUserId",
                table: "Coupons");

            migrationBuilder.DropColumn(
                name: "AssignedUserId",
                table: "Coupons");

            migrationBuilder.DropColumn(
                name: "AutoCouponRuleId",
                table: "Coupons");
        }
    }
}
