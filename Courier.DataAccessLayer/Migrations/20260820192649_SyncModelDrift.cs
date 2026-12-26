using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Courier.DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class SyncModelDrift : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SlaDays",
                table: "ParcelCategories",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "PickupId",
                table: "Orders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ParcelReturns",
                columns: table => new
                {
                    ParcelReturnId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReturnNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Reason = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReviewedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AssignedAgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ResolutionNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParcelReturns", x => x.ParcelReturnId);
                    table.ForeignKey(
                        name: "FK_ParcelReturns_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "OrderId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ParcelReturns_Users_AssignedAgentId",
                        column: x => x.AssignedAgentId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ParcelReturns_Users_RequestedByUserId",
                        column: x => x.RequestedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_PickupId",
                table: "Orders",
                column: "PickupId");

            migrationBuilder.CreateIndex(
                name: "IX_ParcelReturns_AssignedAgentId",
                table: "ParcelReturns",
                column: "AssignedAgentId");

            migrationBuilder.CreateIndex(
                name: "IX_ParcelReturns_OrderId",
                table: "ParcelReturns",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ParcelReturns_RequestedByUserId",
                table: "ParcelReturns",
                column: "RequestedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ParcelReturns_ReturnNumber",
                table: "ParcelReturns",
                column: "ReturnNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ParcelReturns_Status",
                table: "ParcelReturns",
                column: "Status");

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Pickups_PickupId",
                table: "Orders",
                column: "PickupId",
                principalTable: "Pickups",
                principalColumn: "PickupId",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Orders_Pickups_PickupId",
                table: "Orders");

            migrationBuilder.DropTable(
                name: "ParcelReturns");

            migrationBuilder.DropIndex(
                name: "IX_Orders_PickupId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "SlaDays",
                table: "ParcelCategories");

            migrationBuilder.DropColumn(
                name: "PickupId",
                table: "Orders");
        }
    }
}
