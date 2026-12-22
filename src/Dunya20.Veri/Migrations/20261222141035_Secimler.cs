using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Dunya20.Veri.Migrations
{
    /// <inheritdoc />
    public partial class Secimler : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "SonGuven",
                table: "Odalar",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Secimler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OdaId = table.Column<int>(type: "integer", nullable: false),
                    Tip = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Acik = table.Column<bool>(type: "boolean", nullable: false),
                    Acan = table.Column<Guid>(type: "uuid", nullable: true),
                    Acilis = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Kapanis = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Sonuc = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Secimler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Secimler_Odalar_OdaId",
                        column: x => x.OdaId,
                        principalTable: "Odalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SecimAdaylari",
                columns: table => new
                {
                    SecimId = table.Column<int>(type: "integer", nullable: false),
                    OyuncuId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SecimAdaylari", x => new { x.SecimId, x.OyuncuId });
                    table.ForeignKey(
                        name: "FK_SecimAdaylari_Secimler_SecimId",
                        column: x => x.SecimId,
                        principalTable: "Secimler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SecimOylari",
                columns: table => new
                {
                    SecimId = table.Column<int>(type: "integer", nullable: false),
                    OyuncuId = table.Column<Guid>(type: "uuid", nullable: false),
                    Secilen = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SecimOylari", x => new { x.SecimId, x.OyuncuId });
                    table.ForeignKey(
                        name: "FK_SecimOylari_Secimler_SecimId",
                        column: x => x.SecimId,
                        principalTable: "Secimler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Secimler_OdaId",
                table: "Secimler",
                column: "OdaId",
                unique: true,
                filter: "\"Acik\" = true");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SecimAdaylari");

            migrationBuilder.DropTable(
                name: "SecimOylari");

            migrationBuilder.DropTable(
                name: "Secimler");

            migrationBuilder.DropColumn(
                name: "SonGuven",
                table: "Odalar");
        }
    }
}
