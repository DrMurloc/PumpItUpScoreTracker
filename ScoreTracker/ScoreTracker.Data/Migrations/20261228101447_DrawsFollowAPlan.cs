using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScoreTracker.Data.Migrations
{
    /// <inheritdoc />
    public partial class DrawsFollowAPlan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Plan",
                schema: "scores",
                table: "UserRandomSettings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Plan",
                schema: "scores",
                table: "TournamentRandomSettings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Bucket",
                schema: "scores",
                table: "RandomizerDrawCard",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsKept",
                schema: "scores",
                table: "RandomizerDrawCard",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DoneAt",
                schema: "scores",
                table: "RandomizerDraw",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Plan",
                schema: "scores",
                table: "RandomizerDraw",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhosPlaying",
                schema: "scores",
                table: "RandomizerDraw",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Plan",
                schema: "scores",
                table: "UserRandomSettings");

            migrationBuilder.DropColumn(
                name: "Plan",
                schema: "scores",
                table: "TournamentRandomSettings");

            migrationBuilder.DropColumn(
                name: "Bucket",
                schema: "scores",
                table: "RandomizerDrawCard");

            migrationBuilder.DropColumn(
                name: "IsKept",
                schema: "scores",
                table: "RandomizerDrawCard");

            migrationBuilder.DropColumn(
                name: "DoneAt",
                schema: "scores",
                table: "RandomizerDraw");

            migrationBuilder.DropColumn(
                name: "Plan",
                schema: "scores",
                table: "RandomizerDraw");

            migrationBuilder.DropColumn(
                name: "WhosPlaying",
                schema: "scores",
                table: "RandomizerDraw");
        }
    }
}
