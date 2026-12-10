using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Delineo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class bellyThickness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<double>(
                name: "ManualMeasures_BellyThicknessMm",
                table: "CeramicArtifacts",
                type: "float",
                nullable: true,
                oldClrType: typeof(double),
                oldType: "float");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<double>(
                name: "ManualMeasures_BellyThicknessMm",
                table: "CeramicArtifacts",
                type: "float",
                nullable: false,
                defaultValue: 0.0,
                oldClrType: typeof(double),
                oldType: "float",
                oldNullable: true);
        }
    }
}
