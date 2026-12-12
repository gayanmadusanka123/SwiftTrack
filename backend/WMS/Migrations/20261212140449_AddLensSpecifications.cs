using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WMS.Migrations
{
    /// <inheritdoc />
    public partial class AddLensSpecifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LensSpecifications",
                columns: table => new
                {
                    EquipmentModelId = table.Column<int>(type: "int", nullable: false),
                    FocalLengthMin = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    FocalLengthMax = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    MaximumAperture = table.Column<decimal>(type: "decimal(4,2)", precision: 4, scale: 2, nullable: true),
                    MountType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LensType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    HasImageStabilization = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LensSpecifications", x => x.EquipmentModelId);
                    table.ForeignKey(
                        name: "FK_LensSpecifications_EquipmentModels_EquipmentModelId",
                        column: x => x.EquipmentModelId,
                        principalTable: "EquipmentModels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LensSpecifications");
        }
    }
}
