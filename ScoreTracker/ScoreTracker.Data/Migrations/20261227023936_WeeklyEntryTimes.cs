using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScoreTracker.Data.Migrations
{
    /// <inheritdoc />
    public partial class WeeklyEntryTimes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ScoreBefore",
                schema: "scores",
                table: "WeeklyUserEntry",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ScoreSetAt",
                schema: "scores",
                table: "WeeklyUserEntry",
                type: "datetimeoffset",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ScoreBefore",
                schema: "scores",
                table: "WeeklyUserEntry");

            migrationBuilder.DropColumn(
                name: "ScoreSetAt",
                schema: "scores",
                table: "WeeklyUserEntry");
        }
    }
}
