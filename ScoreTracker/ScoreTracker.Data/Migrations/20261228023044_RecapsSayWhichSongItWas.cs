using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScoreTracker.Data.Migrations
{
    /// <inheritdoc />
    public partial class RecapsSayWhichSongItWas : Migration
    {
        public const string Sql = """
            UPDATE part SET IsCompared = 0
            FROM scores.RecapPart AS part
            JOIN scores.Recap AS recap ON recap.Edition = part.Edition AND recap.UserId = part.UserId
            WHERE recap.Summary LIKE '%"TheNationalAnthem"%' OR recap.Summary LIKE '%"FanClubPresident"%'
                OR recap.Summary LIKE '%"OneFolderAtATime"%' OR recap.Summary LIKE '%"FullDiscography"%'
                OR recap.Summary LIKE '%"StairwayToHeaven"%' OR recap.Summary LIKE '%"Completionist"%'
                OR recap.Summary LIKE '%"SpecialSnowflake"%' OR recap.Summary LIKE '%"YouKnowPumpItUpDoesntDoLampsRight"%'
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Summary",
                schema: "scores",
                table: "Recap",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(4000)",
                oldMaxLength: 4000);

            migrationBuilder.Sql(Sql);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Summary",
                schema: "scores",
                table: "Recap",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");
        }
    }
}
