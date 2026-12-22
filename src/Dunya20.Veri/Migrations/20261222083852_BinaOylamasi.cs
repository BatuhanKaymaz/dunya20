using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Dunya20.Veri.Migrations
{
    /// <inheritdoc />
    public partial class BinaOylamasi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BinaOylamalari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OdaId = table.Column<int>(type: "integer", nullable: false),
                    Acik = table.Column<bool>(type: "boolean", nullable: false),
                    Acilis = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Kapanis = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Sonuc = table.Column<string>(type: "text", nullable: true),
                    Secenekler = table.Column<List<string>>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BinaOylamalari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BinaOylamalari_Odalar_OdaId",
                        column: x => x.OdaId,
                        principalTable: "Odalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BinaOylari",
                columns: table => new
                {
                    OylamaId = table.Column<int>(type: "integer", nullable: false),
                    OyuncuId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tur = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BinaOylari", x => new { x.OylamaId, x.OyuncuId });
                    table.ForeignKey(
                        name: "FK_BinaOylari_BinaOylamalari_OylamaId",
                        column: x => x.OylamaId,
                        principalTable: "BinaOylamalari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BinaOylamalari_OdaId",
                table: "BinaOylamalari",
                column: "OdaId",
                unique: true,
                filter: "\"Acik\" = true");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BinaOylari");

            migrationBuilder.DropTable(
                name: "BinaOylamalari");
        }
    }
}
