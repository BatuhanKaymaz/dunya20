using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dunya20.Veri.Migrations
{
    /// <inheritdoc />
    public partial class Diplomasi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DiplomasiPuani",
                table: "Odalar",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            // Önceki sürümden kalan odalarda şefin sabit rolü "sef" olur (şef üretim mesleği edinemez).
            migrationBuilder.Sql("""UPDATE "Oyuncular" o SET "Meslek" = 'sef', "MeslekDegisimi" = NULL FROM "Odalar" d WHERE d."SefId" = o."Id";""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DiplomasiPuani",
                table: "Odalar");
        }
    }
}
