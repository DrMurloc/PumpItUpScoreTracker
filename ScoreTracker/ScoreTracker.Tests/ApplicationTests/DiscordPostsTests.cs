using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Discord;
using Moq;
using ScoreTracker.Data.Clients;
using ScoreTracker.Domain.Records;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class DiscordPostsTests
{
    [Fact]
    [Trait("Verifies", "TDRAW-015")]
    public async Task NoPostNotifiesAnybodyWhateverIsTypedThere()
    {
        var channel = new Mock<IMessageChannel>();
        const string typed = "@everyone vs <@&1187420553911234567>";
        var (card, _) = DiscordRichMessageRenderer.Render(new RichBotMessage(new RichBotSection(typed, null), [], null, null, []), words => words);

        await channel.Object.PostAsync(typed);
        await channel.Object.PostAsync(card);

        Assert.Equal(2, channel.Invocations.Count);
        Assert.All(channel.Invocations, post =>
        {
            var allowed = Assert.Single(post.Arguments.OfType<AllowedMentions>());
            Assert.True(allowed.AllowedTypes is null or AllowedMentionTypes.None);
            Assert.Empty((allowed.UserIds ?? []).Concat(allowed.RoleIds ?? new List<ulong>()));
        });
        Assert.Equal(typed, channel.Invocations[0].Arguments[0]);
        Assert.Contains(card, channel.Invocations[1].Arguments);
        Assert.Contains(MessageFlags.ComponentsV2, channel.Invocations[1].Arguments);
    }
}
