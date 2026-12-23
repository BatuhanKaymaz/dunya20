using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dunya20.Veri.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(DunyaDb))]
    [Migration("20261223190000_SonOda")]
    public partial class SonOda : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SonOdaId",
                table: "Oyuncular",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SonOdaId",
                table: "Oyuncular");
        }
    }
}
