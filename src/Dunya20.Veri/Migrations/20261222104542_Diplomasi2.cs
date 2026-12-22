using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Dunya20.Veri.Migrations
{
    /// <inheritdoc />
    public partial class Diplomasi2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "Kalkan",
                table: "Odalar",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "SonSaldiri",
                table: "Odalar",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Ittifaklar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OdaA = table.Column<int>(type: "integer", nullable: false),
                    OdaB = table.Column<int>(type: "integer", nullable: false),
                    Durum = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Zaman = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ittifaklar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Ittifaklar_Odalar_OdaA",
                        column: x => x.OdaA,
                        principalTable: "Odalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Ittifaklar_Odalar_OdaB",
                        column: x => x.OdaB,
                        principalTable: "Odalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Takaslar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    VerenOda = table.Column<int>(type: "integer", nullable: false),
                    AlanOda = table.Column<int>(type: "integer", nullable: false),
                    VerTur = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    VerMiktar = table.Column<decimal>(type: "numeric", nullable: false),
                    IsteTur = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    IsteMiktar = table.Column<decimal>(type: "numeric", nullable: false),
                    Durum = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Zaman = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Takaslar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Takaslar_Odalar_AlanOda",
                        column: x => x.AlanOda,
                        principalTable: "Odalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Takaslar_Odalar_VerenOda",
                        column: x => x.VerenOda,
                        principalTable: "Odalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Ittifaklar_OdaA_OdaB",
                table: "Ittifaklar",
                columns: new[] { "OdaA", "OdaB" });

            migrationBuilder.CreateIndex(
                name: "IX_Ittifaklar_OdaB",
                table: "Ittifaklar",
                column: "OdaB");

            migrationBuilder.CreateIndex(
                name: "IX_Takaslar_AlanOda",
                table: "Takaslar",
                column: "AlanOda");

            migrationBuilder.CreateIndex(
                name: "IX_Takaslar_VerenOda",
                table: "Takaslar",
                column: "VerenOda");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Ittifaklar");

            migrationBuilder.DropTable(
                name: "Takaslar");

            migrationBuilder.DropColumn(
                name: "Kalkan",
                table: "Odalar");

            migrationBuilder.DropColumn(
                name: "SonSaldiri",
                table: "Odalar");
        }
    }
}
