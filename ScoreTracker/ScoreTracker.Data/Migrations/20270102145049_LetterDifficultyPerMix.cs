using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScoreTracker.Data.Migrations
{
    /// <inheritdoc />
    public partial class LetterDifficultyPerMix : Migration
    {
        private const string GiveEachMixTheRows = @"
INSERT INTO [scores].[ChartMixLetterDifficulty] ([ChartId], [MixId], [LetterGrade], [Percentile], [WeightedSum])
SELECT kept.[ChartId], its.[MixId], kept.[LetterGrade], kept.[Percentile], kept.[WeightedSum]
FROM [scores].[ChartLetterDifficulty] AS kept
JOIN (
    SELECT DISTINCT [ChartId], [MixId]
    FROM [scores].[ChartMix]
    WHERE [MixId] IN ('1ABB8F5A-BDA3-40F0-9CE7-1C4F9F8F1D3B', 'A9B7D3C1-52E8-4F06-9B1A-2F8C33E01948')
) AS its ON its.[ChartId] = kept.[ChartId];";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ChartMixLetterDifficulty",
                schema: "scores",
                columns: table => new
                {
                    ChartId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MixId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LetterGrade = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    Percentile = table.Column<double>(type: "float", nullable: false),
                    WeightedSum = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChartMixLetterDifficulty", x => new { x.ChartId, x.MixId, x.LetterGrade });
                });

            migrationBuilder.Sql(GiveEachMixTheRows);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChartMixLetterDifficulty",
                schema: "scores");
        }
    }
}
