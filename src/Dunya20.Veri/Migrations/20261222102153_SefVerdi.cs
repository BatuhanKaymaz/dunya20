using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dunya20.Veri.Migrations
{
    /// <inheritdoc />
    public partial class SefVerdi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "SefVerdi",
                table: "Gorevler",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SefVerdi",
                table: "Gorevler");
        }
    }
}
