using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NaviDeals.AdminAPI.Migrations
{
    /// <inheritdoc />
    public partial class SchemaFirstAdminCoreAlignment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ProfilePhotoUrl",
                table: "Users",
                newName: "ProfilePhotoData");

            migrationBuilder.RenameColumn(
                name: "ImageUrl",
                table: "Shops",
                newName: "Tags");

            migrationBuilder.RenameColumn(
                name: "ImageUrl",
                table: "Offers",
                newName: "Tags");

            migrationBuilder.RenameColumn(
                name: "DocumentUrl",
                table: "Keepers",
                newName: "SocialLinksJson");

            migrationBuilder.RenameColumn(
                name: "Icon",
                table: "Categories",
                newName: "IconData");

            migrationBuilder.AddColumn<int>(
                name: "FailedLoginAttempts",
                table: "Users",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "LockoutEnd",
                table: "Users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IconData",
                table: "Tags",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AdminNotes",
                table: "Shops",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Amenities",
                table: "Shops",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BusinessHoursJson",
                table: "Shops",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageData",
                table: "Shops",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsOpen",
                table: "Shops",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<double>(
                name: "NotificationRadius",
                table: "Shops",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "Shops",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<TimeSpan>(
                name: "AvailableFromTime",
                table: "Offers",
                type: "interval",
                nullable: true);

            migrationBuilder.AddColumn<TimeSpan>(
                name: "AvailableToTime",
                table: "Offers",
                type: "interval",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageData",
                table: "Offers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsFlashSale",
                table: "Offers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "RedemptionInstructions",
                table: "Offers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StockQuantity",
                table: "Offers",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DocumentData",
                table: "Keepers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FailedLoginAttempts",
                table: "admin_accounts",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "LockoutEnd",
                table: "admin_accounts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MediaAssets",
                columns: table => new
                {
                    AssetId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Data = table.Column<byte[]>(type: "bytea", nullable: true),
                    RelatedId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssetType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MediaAssets", x => x.AssetId);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MediaAssets");

            migrationBuilder.DropColumn(
                name: "FailedLoginAttempts",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "LockoutEnd",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "IconData",
                table: "Tags");

            migrationBuilder.DropColumn(
                name: "AdminNotes",
                table: "Shops");

            migrationBuilder.DropColumn(
                name: "Amenities",
                table: "Shops");

            migrationBuilder.DropColumn(
                name: "BusinessHoursJson",
                table: "Shops");

            migrationBuilder.DropColumn(
                name: "ImageData",
                table: "Shops");

            migrationBuilder.DropColumn(
                name: "IsOpen",
                table: "Shops");

            migrationBuilder.DropColumn(
                name: "NotificationRadius",
                table: "Shops");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                table: "Shops");

            migrationBuilder.DropColumn(
                name: "AvailableFromTime",
                table: "Offers");

            migrationBuilder.DropColumn(
                name: "AvailableToTime",
                table: "Offers");

            migrationBuilder.DropColumn(
                name: "ImageData",
                table: "Offers");

            migrationBuilder.DropColumn(
                name: "IsFlashSale",
                table: "Offers");

            migrationBuilder.DropColumn(
                name: "RedemptionInstructions",
                table: "Offers");

            migrationBuilder.DropColumn(
                name: "StockQuantity",
                table: "Offers");

            migrationBuilder.DropColumn(
                name: "DocumentData",
                table: "Keepers");

            migrationBuilder.DropColumn(
                name: "FailedLoginAttempts",
                table: "admin_accounts");

            migrationBuilder.DropColumn(
                name: "LockoutEnd",
                table: "admin_accounts");

            migrationBuilder.RenameColumn(
                name: "ProfilePhotoData",
                table: "Users",
                newName: "ProfilePhotoUrl");

            migrationBuilder.RenameColumn(
                name: "Tags",
                table: "Shops",
                newName: "ImageUrl");

            migrationBuilder.RenameColumn(
                name: "Tags",
                table: "Offers",
                newName: "ImageUrl");

            migrationBuilder.RenameColumn(
                name: "SocialLinksJson",
                table: "Keepers",
                newName: "DocumentUrl");

            migrationBuilder.RenameColumn(
                name: "IconData",
                table: "Categories",
                newName: "Icon");
        }
    }
}
