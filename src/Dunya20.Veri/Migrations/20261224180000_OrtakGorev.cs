using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dunya20.Veri.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(DunyaDb))]
    [Migration("20261224180000_OrtakGorev")]
    public partial class OrtakGorev : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "OrtakBitis",
                table: "Odalar",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OrtakHedef",
                table: "Odalar",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "OrtakIlerleme",
                table: "Odalar",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "OrtakTur",
                table: "Odalar",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "OrtakBitis", table: "Odalar");
            migrationBuilder.DropColumn(name: "OrtakHedef", table: "Odalar");
            migrationBuilder.DropColumn(name: "OrtakIlerleme", table: "Odalar");
            migrationBuilder.DropColumn(name: "OrtakTur", table: "Odalar");
        }
    }
}
