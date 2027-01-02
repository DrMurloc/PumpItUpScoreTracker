using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScoreTracker.Data.Migrations
{
    /// <inheritdoc />
    public partial class LetterDifficultyPerMix : Migration
    {
        private const string GiveEachMixTheRows = @"
INSERT INTO [scores].[ChartLetterDifficulty] ([ChartId], [MixId], [LetterGrade], [Percentile], [WeightedSum])
SELECT kept.[ChartId], its.[MixId], kept.[LetterGrade], kept.[Percentile], kept.[WeightedSum]
FROM [scores].[ChartLetterDifficulty] AS kept
JOIN (
    SELECT DISTINCT [ChartId], [MixId]
    FROM [scores].[ChartMix]
    WHERE [MixId] IN ('1ABB8F5A-BDA3-40F0-9CE7-1C4F9F8F1D3B', 'A9B7D3C1-52E8-4F06-9B1A-2F8C33E01948')
) AS its ON its.[ChartId] = kept.[ChartId];

DELETE FROM [scores].[ChartLetterDifficulty] WHERE [MixId] IS NULL;";

        private const string KeepPhoenix2sWhereBothHaveOne = @"
DELETE phoenix
FROM [scores].[ChartLetterDifficulty] AS phoenix
JOIN [scores].[ChartLetterDifficulty] AS phoenix2
    ON phoenix2.[ChartId] = phoenix.[ChartId] AND phoenix2.[LetterGrade] = phoenix.[LetterGrade]
WHERE phoenix.[MixId] = '1ABB8F5A-BDA3-40F0-9CE7-1C4F9F8F1D3B'
  AND phoenix2.[MixId] = 'A9B7D3C1-52E8-4F06-9B1A-2F8C33E01948';";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ChartLetterDifficulty_ChartId_LetterGrade",
                schema: "scores",
                table: "ChartLetterDifficulty");

            migrationBuilder.AddColumn<Guid>(
                name: "MixId",
                schema: "scores",
                table: "ChartLetterDifficulty",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql(GiveEachMixTheRows);

            migrationBuilder.AlterColumn<Guid>(
                name: "MixId",
                schema: "scores",
                table: "ChartLetterDifficulty",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChartLetterDifficulty_ChartId_MixId_LetterGrade",
                schema: "scores",
                table: "ChartLetterDifficulty",
                columns: new[] { "ChartId", "MixId", "LetterGrade" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(KeepPhoenix2sWhereBothHaveOne);

            migrationBuilder.DropIndex(
                name: "IX_ChartLetterDifficulty_ChartId_MixId_LetterGrade",
                schema: "scores",
                table: "ChartLetterDifficulty");

            migrationBuilder.DropColumn(
                name: "MixId",
                schema: "scores",
                table: "ChartLetterDifficulty");

            migrationBuilder.CreateIndex(
                name: "IX_ChartLetterDifficulty_ChartId_LetterGrade",
                schema: "scores",
                table: "ChartLetterDifficulty",
                columns: new[] { "ChartId", "LetterGrade" },
                unique: true);
        }
    }
}
