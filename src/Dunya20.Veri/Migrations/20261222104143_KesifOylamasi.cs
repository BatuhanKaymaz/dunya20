using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dunya20.Veri.Migrations
{
    /// <inheritdoc />
    public partial class KesifOylamasi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BinaOylamalari_OdaId",
                table: "BinaOylamalari");

            migrationBuilder.AddColumn<string>(
                name: "Tip",
                table: "BinaOylamalari",
                type: "text",
                nullable: false,
                defaultValue: "bina");

            migrationBuilder.CreateIndex(
                name: "IX_BinaOylamalari_OdaId_Tip",
                table: "BinaOylamalari",
                columns: new[] { "OdaId", "Tip" },
                unique: true,
                filter: "\"Acik\" = true");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BinaOylamalari_OdaId_Tip",
                table: "BinaOylamalari");

            migrationBuilder.DropColumn(
                name: "Tip",
                table: "BinaOylamalari");

            migrationBuilder.CreateIndex(
                name: "IX_BinaOylamalari_OdaId",
                table: "BinaOylamalari",
                column: "OdaId",
                unique: true,
                filter: "\"Acik\" = true");
        }
    }
}
