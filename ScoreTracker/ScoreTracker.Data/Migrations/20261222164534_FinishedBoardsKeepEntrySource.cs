using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScoreTracker.Data.Migrations
{
    /// <inheritdoc />
    public partial class FinishedBoardsKeepEntrySource : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Source",
                schema: "scores",
                table: "UserWeeklyPlacing",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Source",
                schema: "scores",
                table: "UserDailyStepPlacing",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Source",
                schema: "scores",
                table: "UserWeeklyPlacing");

            migrationBuilder.DropColumn(
                name: "Source",
                schema: "scores",
                table: "UserDailyStepPlacing");
        }
    }
}
