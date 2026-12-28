using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScoreTracker.Data.Migrations
{
    /// <inheritdoc />
    public partial class RecapsKeepEveryChartOnRise : Migration
    {
        public const string Sql = """
            UPDATE part SET IsCompared = 0
            FROM scores.RecapPart AS part
            JOIN scores.Recap AS recap ON recap.Edition = part.Edition AND recap.UserId = part.UserId
            WHERE CAST(JSON_VALUE(recap.Deck, '$.rise.topScores') AS int) > 24
                OR CAST(JSON_VALUE(recap.Deck, '$.rise.playedBothWays.feetWon') AS int) > 24
                OR CAST(JSON_VALUE(recap.Deck, '$.rise.playedBothWays.handsWon') AS int) > 24
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(Sql);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
