using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookingService.Migrations
{
    /// <inheritdoc />
    public partial class LinkBookingEquipmentToWms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BookingItems_EquipmentUnitId",
                table: "BookingItems");

            migrationBuilder.RenameColumn(
                name: "EquipmentUnitId",
                table: "BookingItems",
                newName: "LegacyEquipmentUnitId");

            migrationBuilder.AlterColumn<Guid>(
                name: "LegacyEquipmentUnitId",
                table: "BookingItems",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<int>(
                name: "EquipmentUnitId",
                table: "BookingItems",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BookingItems_EquipmentUnitId",
                table: "BookingItems",
                column: "EquipmentUnitId");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                IF EXISTS (
                    SELECT 1
                    FROM BookingItems
                    WHERE EquipmentUnitId IS NOT NULL
                )
                    THROW 51000, 'Cannot reverse the WMS equipment ID migration after integer inventory IDs have been stored.', 1;
                """);

            migrationBuilder.DropIndex(
                name: "IX_BookingItems_EquipmentUnitId",
                table: "BookingItems");

            migrationBuilder.DropColumn(
                name: "EquipmentUnitId",
                table: "BookingItems");

            migrationBuilder.RenameColumn(
                name: "LegacyEquipmentUnitId",
                table: "BookingItems",
                newName: "EquipmentUnitId");

            migrationBuilder.AlterColumn<Guid>(
                name: "EquipmentUnitId",
                table: "BookingItems",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BookingItems_EquipmentUnitId",
                table: "BookingItems",
                column: "EquipmentUnitId");
        }
    }
}
