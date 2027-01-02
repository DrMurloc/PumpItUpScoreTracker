using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScoreTracker.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNumberInFull : Migration
    {
        private const string PutTheNumbersInFull = @"
UPDATE [scores].[ChartSkillMetric]
SET [Value] = -[Value] * 1000
WHERE [MetricName] = 'data_version' AND [Value] < 0;";

        private const string PutTheLongNumbersAsTheyFit = @"
UPDATE [scores].[ChartSkillMetric]
SET [Value] = -[Value] / 1000
WHERE [MetricName] = 'data_version' AND [Value] >= 100000;";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "Value",
                schema: "scores",
                table: "ChartSkillMetric",
                type: "decimal(10,4)",
                precision: 10,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(9,4)",
                oldPrecision: 9,
                oldScale: 4);

            migrationBuilder.Sql(PutTheNumbersInFull);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ChartSkillMetric_ReleaseNumber",
                schema: "scores",
                table: "ChartSkillMetric",
                sql: "[MetricName] <> 'data_version' OR [Value] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ChartSkillMetric_ReleaseNumber",
                schema: "scores",
                table: "ChartSkillMetric");

            migrationBuilder.Sql(PutTheLongNumbersAsTheyFit);

            migrationBuilder.AlterColumn<decimal>(
                name: "Value",
                schema: "scores",
                table: "ChartSkillMetric",
                type: "decimal(9,4)",
                precision: 9,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(10,4)",
                oldPrecision: 10,
                oldScale: 4);
        }
    }
}
