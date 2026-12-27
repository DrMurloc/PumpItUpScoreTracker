using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScoreTracker.Data.Migrations
{
    /// <inheritdoc />
    public partial class RecapParts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RecapPart",
                schema: "scores",
                columns: table => new
                {
                    Edition = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Part = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    MadeBy = table.Column<int>(type: "int", nullable: false),
                    WorkedOutAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IsCompared = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecapPart", x => new { x.Edition, x.UserId });
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecapPart_UserId",
                schema: "scores",
                table: "RecapPart",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RecapPart",
                schema: "scores");
        }
    }
}
