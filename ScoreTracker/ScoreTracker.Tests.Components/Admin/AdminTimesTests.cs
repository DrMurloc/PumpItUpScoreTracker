using ScoreTracker.Web.Pages.Admin.Parts;
using Xunit;

namespace ScoreTracker.Tests.Components.Admin;

public sealed class AdminTimesTests
{
    private static DateTimeOffset Utc(string at) => DateTimeOffset.Parse($"{at}Z");

    [Theory]
    [InlineData("2026-07-01T00:00", "Every day at 5:30 AM")]
    [InlineData("2027-01-01T00:00", "Every day at 4:30 AM")]
    [Trait("Verifies", "ADMIN-024")]
    public void ASchedulesHourMovesWithDaylightTimeAndItsUtcDoesNot(string now, string words)
    {
        var schedule = Schedule.Of("30 9 * * *");

        Assert.Equal((words, "09:30 UTC"), (schedule.InWords(Utc(now)), Eastern.Utc(schedule.NextAfter(Utc(now)))));
    }

    [Theory]
    [InlineData("*/5 * * * *", "Every 5 minutes", "2026-12-24T15:05")]
    [InlineData("30 * * * *", "Every hour", "2026-12-24T15:30")]
    [InlineData("10 */6 * * *", "Every 6 hours", "2026-12-24T18:10")]
    [InlineData("45 10 * * *", "Every day at 5:45 AM", "2026-12-25T10:45")]
    [InlineData("30 16 * * 0", "Sundays at 11:30 AM", "2026-12-27T16:30")]
    [InlineData("0 0 1 * *", "Once a month", "2027-01-01T00:00")]
    [Trait("Verifies", "ADMIN-018")]
    public void AScheduleSaysWhenItRunsAndWhenItRunsNext(string cron, string words, string next)
    {
        var schedule = Schedule.Of(cron);

        Assert.Equal((words, Utc(next)), (schedule.InWords(Utc("2026-12-24T15:00")), schedule.NextAfter(Utc("2026-12-24T15:00"))));
        Assert.Equal(cron.StartsWith("*/"), schedule.KeepsOneLineADay);
    }

    [Theory]
    [InlineData("2026-12-24T10:45", "5:45 AM")]
    [InlineData("2026-12-24T04:59", "yesterday, 11:59 PM")]
    [InlineData("2026-12-20T16:30", "Sunday, 11:30 AM")]
    [InlineData("2026-12-17T16:30", "17 Dec, 11:30 AM")]
    [Trait("Verifies", "ADMIN-024")]
    public void WhatWasIsSaidByItsEasternDay(string at, string words) => Assert.Equal(words, Eastern.When(Utc(at), Utc("2026-12-24T15:00")));

    [Theory]
    [InlineData("2026-12-24T15:05", "in 5 min")]
    [InlineData("2026-12-25T04:30", "today at 11:30 PM")]
    [InlineData("2026-12-25T10:45", "tomorrow at 5:45 AM")]
    [InlineData("2026-12-27T16:30", "Sunday at 11:30 AM")]
    [InlineData("2027-02-01T05:00", "on 1 February")]
    [Trait("Verifies", "ADMIN-024")]
    public void WhatIsComingIsSaidByItsEasternDay(string at, string words) => Assert.Equal(words, Eastern.Soon(Utc(at), Utc("2026-12-24T15:00")));

    [Theory]
    [InlineData("dQw4w9WgXcQ")]
    [InlineData(" https://www.youtube.com/watch?v=dQw4w9WgXcQ&t=12 ")]
    [InlineData("https://www.youtube.com/watch?app=desktop&v=dQw4w9WgXcQ")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ?si=abc")]
    [InlineData("https://www.youtube.com/embed/dQw4w9WgXcQ")]
    [InlineData("m.youtube.com/shorts/dQw4w9WgXcQ")]
    [Trait("Verifies", "ADMIN-015")]
    public void AVideoIsTakenByItsAddressOrItsId(string typed) => Assert.Equal(new Uri("https://www.youtube.com/embed/dQw4w9WgXcQ"), YouTubeVideo.In(typed));

    [Theory]
    [InlineData("")]
    [InlineData("a video")]
    [InlineData("https://example.com/watch?v=dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/@example")]
    [Trait("Verifies", "ADMIN-015")]
    public void AnythingElseIsNoVideo(string typed) => Assert.Null(YouTubeVideo.In(typed));
}
