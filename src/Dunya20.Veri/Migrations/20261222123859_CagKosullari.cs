using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dunya20.Veri.Migrations
{
    /// <inheritdoc />
    public partial class CagKosullari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "SonCagGecisi",
                table: "Odalar",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "YilSavasKaybi",
                table: "Odalar",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "YilUretimi",
                table: "Odalar",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SonCagGecisi",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "YilSavasKaybi",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "YilUretimi",
                table: "Odalar");
        }
    }
}
