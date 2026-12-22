using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Dunya20.Veri.Migrations
{
    /// <inheritdoc />
    public partial class Yonetici : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "EngelBitis",
                table: "AspNetUsers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EngelSebebi",
                table: "AspNetUsers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Engelli",
                table: "AspNetUsers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Duyurular",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Metin = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Zaman = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Duyurular", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Sikayetler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Kimden = table.Column<Guid>(type: "uuid", nullable: false),
                    Hedef = table.Column<Guid>(type: "uuid", nullable: false),
                    Neden = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    MesajId = table.Column<long>(type: "bigint", nullable: true),
                    Zaman = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Acik = table.Column<bool>(type: "boolean", nullable: false),
                    Karar = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sikayetler", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Sikayetler_Acik",
                table: "Sikayetler",
                column: "Acik");

            migrationBuilder.CreateIndex(
                name: "IX_Sikayetler_Kimden_Hedef",
                table: "Sikayetler",
                columns: new[] { "Kimden", "Hedef" },
                unique: true,
                filter: "\"Acik\" = true");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Duyurular");

            migrationBuilder.DropTable(
                name: "Sikayetler");

            migrationBuilder.DropColumn(
                name: "EngelBitis",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "EngelSebebi",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "Engelli",
                table: "AspNetUsers");
        }
    }
}
