using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Dunya20.Veri.Migrations
{
    /// <inheritdoc />
    public partial class KoyOyunu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Önceki sürümden kalan odalara başlangıç ambarı ver (kişi başı 25 yiyecek, 10 odun, 1 barınak).
            migrationBuilder.AddColumn<int>(
                name: "Barinak",
                table: "Odalar",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Cag",
                table: "Odalar",
                type: "text",
                nullable: false,
                defaultValue: "cag1");

            migrationBuilder.AddColumn<int>(
                name: "GelisimPuani",
                table: "Odalar",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Ipucu",
                table: "Odalar",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "KesifPuani",
                table: "Odalar",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<List<string>>(
                name: "Kesifler",
                table: "Odalar",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");

            migrationBuilder.AddColumn<decimal>(
                name: "Moral",
                table: "Odalar",
                type: "numeric",
                nullable: false,
                defaultValue: 70m);

            migrationBuilder.AddColumn<decimal>(
                name: "Odun",
                table: "Odalar",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Ot",
                table: "Odalar",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Suru",
                table: "Odalar",
                type: "numeric",
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<decimal>(
                name: "Tas",
                table: "Odalar",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "UretimSayaci",
                table: "Odalar",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "Yil",
                table: "Odalar",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<decimal>(
                name: "Yiyecek",
                table: "Odalar",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "YukseltHedefi",
                table: "Odalar",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Binalar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OdaId = table.Column<int>(type: "integer", nullable: false),
                    Tur = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Seviye = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Binalar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Binalar_Odalar_OdaId",
                        column: x => x.OdaId,
                        principalTable: "Odalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Gorevler",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OyuncuId = table.Column<Guid>(type: "uuid", nullable: false),
                    OdaId = table.Column<int>(type: "integer", nullable: false),
                    Kod = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Hedef = table.Column<string>(type: "text", nullable: true),
                    Baslangic = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Bitis = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Toplandi = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Gorevler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Gorevler_Odalar_OdaId",
                        column: x => x.OdaId,
                        principalTable: "Odalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Binalar_OdaId_Tur",
                table: "Binalar",
                columns: new[] { "OdaId", "Tur" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Gorevler_OdaId",
                table: "Gorevler",
                column: "OdaId");

            migrationBuilder.CreateIndex(
                name: "IX_Gorevler_OyuncuId",
                table: "Gorevler",
                column: "OyuncuId",
                unique: true,
                filter: "\"Toplandi\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Gorevler_OyuncuId_Baslangic",
                table: "Gorevler",
                columns: new[] { "OyuncuId", "Baslangic" });

            migrationBuilder.Sql("""
                UPDATE "Odalar" o SET
                    "Yiyecek" = 25 * u.n, "Odun" = 10 * u.n, "KesifPuani" = 10, "Barinak" = u.n
                FROM (SELECT "OdaId", COUNT(*)::int AS n FROM "Oyuncular" WHERE "OdaId" IS NOT NULL GROUP BY "OdaId") u
                WHERE u."OdaId" = o."Id";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Binalar");

            migrationBuilder.DropTable(
                name: "Gorevler");

            migrationBuilder.DropColumn(
                name: "Barinak",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "Cag",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "GelisimPuani",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "Ipucu",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "KesifPuani",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "Kesifler",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "Moral",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "Odun",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "Ot",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "Suru",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "Tas",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "UretimSayaci",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "Yil",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "Yiyecek",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "YukseltHedefi",
                table: "Odalar");
        }
    }
}
