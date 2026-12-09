using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WMS.Migrations
{
    /// <inheritdoc />
    public partial class AddEquipmentUnitsConditionUpdated : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "condition",
                table: "EquipmentUnits",
                newName: "Condition");

            migrationBuilder.RenameColumn(
                name: "SerielNumber",
                table: "EquipmentUnits",
                newName: "SerialNumber");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Condition",
                table: "EquipmentUnits",
                newName: "condition");

            migrationBuilder.RenameColumn(
                name: "SerialNumber",
                table: "EquipmentUnits",
                newName: "SerielNumber");
        }
    }
}
