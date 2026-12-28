using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PaymentService.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerPaymentPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Payments_BookingId_CustomerUserId",
                table: "Payments");

            migrationBuilder.AddColumn<string>(
                name: "PaymentPlan",
                table: "Payments",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "TwoStage");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_BookingId_CustomerUserId",
                table: "Payments",
                columns: new[] { "BookingId", "CustomerUserId" },
                unique: true,
                filter: "[PaymentPurpose] IN (N'FullBooking', N'Advance') AND [Status] IN (N'Pending', N'Succeeded', N'PartiallyRefunded', N'Refunded')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Payments_BookingId_CustomerUserId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "PaymentPlan",
                table: "Payments");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_BookingId_CustomerUserId",
                table: "Payments",
                columns: new[] { "BookingId", "CustomerUserId" });
        }
    }
}
