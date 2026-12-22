using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dunya20.Veri.Migrations
{
    /// <inheritdoc />
    public partial class CagZorlugu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "YilGorev",
                table: "Oyuncular",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CagYili",
                table: "Odalar",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "YilGelisimEylemi",
                table: "Odalar",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "YilSavasi",
                table: "Odalar",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "YilTakas",
                table: "Odalar",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "YilGorev",
                table: "Oyuncular");

            migrationBuilder.DropColumn(
                name: "CagYili",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "YilGelisimEylemi",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "YilSavasi",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "YilTakas",
                table: "Odalar");
        }
    }
}
