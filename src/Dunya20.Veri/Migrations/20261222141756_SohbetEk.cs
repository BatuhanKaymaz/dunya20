using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dunya20.Veri.Migrations
{
    /// <inheritdoc />
    public partial class SohbetEk : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Kanal",
                table: "Mesajlar",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "OyuncuEngelleri",
                columns: table => new
                {
                    Engelleyen = table.Column<Guid>(type: "uuid", nullable: false),
                    Engellenen = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OyuncuEngelleri", x => new { x.Engelleyen, x.Engellenen });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OyuncuEngelleri");

            migrationBuilder.DropColumn(
                name: "Kanal",
                table: "Mesajlar");
        }
    }
}
