using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dunya20.Veri.Migrations
{
    /// <inheritdoc />
    public partial class GoogleGirisi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "GoogleKimligi",
                table: "AspNetUsers",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_GoogleKimligi",
                table: "AspNetUsers",
                column: "GoogleKimligi",
                unique: true,
                filter: "\"GoogleKimligi\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_GoogleKimligi",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "GoogleKimligi",
                table: "AspNetUsers");
        }
    }
}
