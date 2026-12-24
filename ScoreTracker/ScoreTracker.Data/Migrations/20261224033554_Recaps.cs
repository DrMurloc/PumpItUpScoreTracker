using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScoreTracker.Data.Migrations
{
    /// <inheritdoc />
    public partial class Recaps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Recap",
                schema: "scores",
                columns: table => new
                {
                    Edition = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Deck = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    WorkedOutAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Recap", x => new { x.Edition, x.UserId });
                });

            migrationBuilder.CreateTable(
                name: "RecapEdition",
                schema: "scores",
                columns: table => new
                {
                    Edition = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Shared = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    WorkedOutAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecapEdition", x => x.Edition);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Recap_UserId",
                schema: "scores",
                table: "Recap",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Recap",
                schema: "scores");

            migrationBuilder.DropTable(
                name: "RecapEdition",
                schema: "scores");
        }
    }
}
