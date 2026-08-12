using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Courier.DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class AddPickupAndDelivery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AssignedAgentId",
                table: "Orders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DeliveryAttemptCount",
                table: "Orders",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "DeliveryOtp",
                table: "Orders",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "OtpVerified",
                table: "Orders",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReattemptScheduledDate",
                table: "Orders",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RouteDate",
                table: "Orders",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RouteSequence",
                table: "Orders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SignaturePath",
                table: "Orders",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DeliveryAttempts",
                columns: table => new
                {
                    DeliveryAttemptId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AttemptNumber = table.Column<int>(type: "int", nullable: false),
                    AgentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Outcome = table.Column<int>(type: "int", nullable: false),
                    DeliveredItemCount = table.Column<int>(type: "int", nullable: true),
                    TotalItemCount = table.Column<int>(type: "int", nullable: true),
                    OtpVerified = table.Column<bool>(type: "bit", nullable: false),
                    FailureReason = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ReattemptScheduledDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliveryAttempts", x => x.DeliveryAttemptId);
                    table.ForeignKey(
                        name: "FK_DeliveryAttempts_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "OrderId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DeliveryAttempts_Users_AgentId",
                        column: x => x.AgentId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "Pickups",
                columns: table => new
                {
                    PickupId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PickupNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MerchantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RequestedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContactName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ContactPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PickupAddress = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    ItemCount = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ScheduledDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TimeSlot = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    AssignedRiderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ConfirmedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConfirmedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ConfirmationNotes = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pickups", x => x.PickupId);
                    table.ForeignKey(
                        name: "FK_Pickups_Merchants_MerchantId",
                        column: x => x.MerchantId,
                        principalTable: "Merchants",
                        principalColumn: "MerchantId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Pickups_Users_AssignedRiderId",
                        column: x => x.AssignedRiderId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Pickups_Users_RequestedByUserId",
                        column: x => x.RequestedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_AssignedAgentId",
                table: "Orders",
                column: "AssignedAgentId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_RouteDate",
                table: "Orders",
                column: "RouteDate");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryAttempts_AgentId",
                table: "DeliveryAttempts",
                column: "AgentId");

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryAttempts_OrderId",
                table: "DeliveryAttempts",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_Pickups_AssignedRiderId",
                table: "Pickups",
                column: "AssignedRiderId");

            migrationBuilder.CreateIndex(
                name: "IX_Pickups_MerchantId",
                table: "Pickups",
                column: "MerchantId");

            migrationBuilder.CreateIndex(
                name: "IX_Pickups_PickupNumber",
                table: "Pickups",
                column: "PickupNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pickups_RequestedByUserId",
                table: "Pickups",
                column: "RequestedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Pickups_Status",
                table: "Pickups",
                column: "Status");

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Users_AssignedAgentId",
                table: "Orders",
                column: "AssignedAgentId",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Orders_Users_AssignedAgentId",
                table: "Orders");

            migrationBuilder.DropTable(
                name: "DeliveryAttempts");

            migrationBuilder.DropTable(
                name: "Pickups");

            migrationBuilder.DropIndex(
                name: "IX_Orders_AssignedAgentId",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_RouteDate",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "AssignedAgentId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveryAttemptCount",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveryOtp",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "OtpVerified",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "ReattemptScheduledDate",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "RouteDate",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "RouteSequence",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "SignaturePath",
                table: "Orders");
        }
    }
}
