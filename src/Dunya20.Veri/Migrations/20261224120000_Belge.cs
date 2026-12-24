using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dunya20.Veri.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(DunyaDb))]
    [Migration("20261224120000_Belge")]
    public partial class Belge : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Belge",
                table: "Odalar",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Belge",
                table: "Odalar");
        }
    }
}
