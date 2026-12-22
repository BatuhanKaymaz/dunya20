using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Dunya20.Veri.Migrations
{
    /// <inheritdoc />
    public partial class Sohbet : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Mesajlar",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OdaId = table.Column<int>(type: "integer", nullable: false),
                    OyuncuId = table.Column<Guid>(type: "uuid", nullable: false),
                    Metin = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Zaman = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Silindi = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mesajlar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Mesajlar_Odalar_OdaId",
                        column: x => x.OdaId,
                        principalTable: "Odalar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Mesajlar_OdaId_Id",
                table: "Mesajlar",
                columns: new[] { "OdaId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Mesajlar_OyuncuId_Zaman",
                table: "Mesajlar",
                columns: new[] { "OyuncuId", "Zaman" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Mesajlar");
        }
    }
}
