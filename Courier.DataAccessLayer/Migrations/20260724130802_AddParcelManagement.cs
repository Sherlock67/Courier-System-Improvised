using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Courier.DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class AddParcelManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DeliveryInstructions",
                table: "Orders",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "HeightCm",
                table: "Orders",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "LengthCm",
                table: "Orders",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ParcelCategoryId",
                table: "Orders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TrackingNumber",
                table: "Orders",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "WeightKg",
                table: "Orders",
                type: "decimal(10,3)",
                precision: 10,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "WidthCm",
                table: "Orders",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            // Backfill a tracking number for any pre-existing orders. TrackingNumber is
            // non-null + unique, so reuse the already-unique OrderNumber to let the unique
            // index below be created safely (no-op on an empty Orders table).
            migrationBuilder.Sql("UPDATE [Orders] SET [TrackingNumber] = [OrderNumber] WHERE [TrackingNumber] = '';");

            migrationBuilder.CreateTable(
                name: "ParcelCategories",
                columns: table => new
                {
                    ParcelCategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParcelCategories", x => x.ParcelCategoryId);
                });

            migrationBuilder.CreateTable(
                name: "ParcelDocuments",
                columns: table => new
                {
                    ParcelDocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    StoredPath = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    IsImage = table.Column<bool>(type: "bit", nullable: false),
                    UploadedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParcelDocuments", x => x.ParcelDocumentId);
                    table.ForeignKey(
                        name: "FK_ParcelDocuments_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "OrderId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_ParcelCategoryId",
                table: "Orders",
                column: "ParcelCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_TrackingNumber",
                table: "Orders",
                column: "TrackingNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ParcelCategories_Name",
                table: "ParcelCategories",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ParcelDocuments_OrderId",
                table: "ParcelDocuments",
                column: "OrderId");

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_ParcelCategories_ParcelCategoryId",
                table: "Orders",
                column: "ParcelCategoryId",
                principalTable: "ParcelCategories",
                principalColumn: "ParcelCategoryId",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Orders_ParcelCategories_ParcelCategoryId",
                table: "Orders");

            migrationBuilder.DropTable(
                name: "ParcelCategories");

            migrationBuilder.DropTable(
                name: "ParcelDocuments");

            migrationBuilder.DropIndex(
                name: "IX_Orders_ParcelCategoryId",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_TrackingNumber",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveryInstructions",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "HeightCm",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "LengthCm",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "ParcelCategoryId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "TrackingNumber",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "WeightKg",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "WidthCm",
                table: "Orders");
        }
    }
}
