using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PaymentService.Data.Migrations
{
    /// <inheritdoc />
    public partial class EnforceSingleChargePerBookingPurpose : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Payments_BookingId_CustomerUserId_PaymentPurpose",
                table: "Payments",
                columns: new[] { "BookingId", "CustomerUserId", "PaymentPurpose" },
                unique: true,
                filter: "[Status] IN (N'Pending', N'Succeeded', N'PartiallyRefunded', N'Refunded')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Payments_BookingId_CustomerUserId_PaymentPurpose",
                table: "Payments");
        }
    }
}
