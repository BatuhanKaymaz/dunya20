using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Dunya20.Veri.Migrations
{
    /// <inheritdoc />
    public partial class YilRaporu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "YilRaporlari",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OdaId = table.Column<int>(type: "integer", nullable: false),
                    Yil = table.Column<int>(type: "integer", nullable: false),
                    Uretim = table.Column<decimal>(type: "numeric", nullable: false),
                    YiyecekTuketim = table.Column<decimal>(type: "numeric", nullable: false),
                    OdunTuketim = table.Column<decimal>(type: "numeric", nullable: false),
                    Bozulan = table.Column<decimal>(type: "numeric", nullable: false),
                    Olen = table.Column<int>(type: "integer", nullable: false),
                    Dogan = table.Column<int>(type: "integer", nullable: false),
                    MoralOnce = table.Column<decimal>(type: "numeric", nullable: false),
                    MoralSonra = table.Column<decimal>(type: "numeric", nullable: false),
                    Kitlik = table.Column<bool>(type: "boolean", nullable: false),
                    Olaylar = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CagNotu = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Zaman = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YilRaporlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_YilRaporlari_Odalar_OdaId",
                        column: x => x.OdaId,
                        principalTable: "Odalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_YilRaporlari_OdaId_Yil",
                table: "YilRaporlari",
                columns: new[] { "OdaId", "Yil" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "YilRaporlari");
        }
    }
}
