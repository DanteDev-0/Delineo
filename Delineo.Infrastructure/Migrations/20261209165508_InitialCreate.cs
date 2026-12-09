using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Delineo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CeramicArtifacts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InventoryCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    OriginalPhotoPath = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SvgContent = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CalculatedMeasures_BaseDiameterMm = table.Column<double>(type: "float", nullable: false),
                    CalculatedMeasures_MaxBellyDiameterMm = table.Column<double>(type: "float", nullable: false),
                    CalculatedMeasures_OuterHeightMm = table.Column<double>(type: "float", nullable: false),
                    CalculatedMeasures_RimDiameterMm = table.Column<double>(type: "float", nullable: false),
                    ManualMeasures_BellyThicknessMm = table.Column<double>(type: "float", nullable: false),
                    ManualMeasures_InnerHeightMm = table.Column<double>(type: "float", nullable: true),
                    ManualMeasures_MarkerSizeMm = table.Column<double>(type: "float", nullable: false),
                    ManualMeasures_NeckThicknessMm = table.Column<double>(type: "float", nullable: true),
                    ManualMeasures_RimThicknessMm = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CeramicArtifacts", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CeramicArtifacts_InventoryCode",
                table: "CeramicArtifacts",
                column: "InventoryCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CeramicArtifacts");
        }
    }
}
