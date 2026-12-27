using System.Globalization;
using System.Text;
using System.Text.Json;
using ScoreTracker.CommunityTools.Contracts;

namespace ScoreTracker.Web.Services.ToolCode;

public static class ToolGuide
{
    private const int RowsAPage = 500;
    private const int RequestsAMinute = 600;
    private const string MarksOfMarkdown = @"\`*_[]<>&~#|";

    private static readonly JsonSerializerOptions AsADeliveryIsSent = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public static string FileNameFor(string tool)
    {
        var letters = tool.Normalize(NormalizationForm.FormKD).ToLowerInvariant().Where(letter => char.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark);
        var words = string.Concat(letters.Select(letter => char.IsAsciiLetterOrDigit(letter) ? letter : ' ')).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return $"{(words.Length > 0 ? string.Join('-', words) : "tool")}-piu-scores.md";
    }

    public static string For(AboutTheTool tool, SampleLanguage language, string endpoints)
    {
        var (values, players) = (tool.Values, HowMany(tool.Players, "player"));
        return $$"""
            # {{Plain(tool.Name)}}: building on PIU Scores

            For whoever writes the code, an AI agent included. Made for this tool on {{Day(tool.AsOf)}}. The exact shape of every answer is in the schema, `piu-scores-openapi.json`, the same file as <{{values.Site}}/swagger/v1/swagger.json>.

            PIU Scores keeps Pump It Up players’ scores. A tool reads the scores of the players who share with it, and can be called when they get new ones.

            ## This tool

            - **Address:** `{{values.Site}}`
            - **Reads:** {{players}} today, besides its maker: {{WhoTheyAre(tool)}}.
            - **Keys:** {{KeysOf(tool)}}.
            - **Deliveries:** {{WhatItGets(tool)}}
            - **The header it checks:** `X-PIU-Scores-Token`, {{(tool.ChecksAHeader ? "set" : "not set yet")}}.

            The key, the header’s value and the verification secret aren’t in this file. Read them from the environment, as `PIU_KEY`, `PIU_TOKEN` and `PIU_VERIFICATION_SECRET`. They never belong in code, a repository, a log or a web page.

            ## What it has to keep to

            - Free to use, no ads, no paid features. It helps players understand the game, not one person’s edge.
            - It only reads. A key can’t save scores or act as a player.
            - A player with `isPublic: false` shares with this tool, not with everybody. Don’t show their scores to others.
            - Somebody who stops sharing is gone from `/api/v2/players` at once, and asking for them answers 404.
            - 600 requests a minute for each key.

            ## Signing in

            `Authorization: Bearer <key>` on every call, with `Bearer` written exactly so.

            - A key works under `/api/v2/` only. The older `/api/` answers 401.
            - A 401 has no body. The key is missing, wrong, revoked or expired.
            - A key is the tool, never a player, so `/api/v2/players/me` answers 400 `tool-has-no-self`.
            - Call from a server. A browser may call the API too, but then everybody can read the key.

            ## What every call has in common

            - **Name the mix.** `mix={{values.Mix}}`. The names are in `/api/v2/mixes`. Without one: 400 `mix-required`.
            - **Lists come in pages:** `data`, `limit` (1 to 500, 100 if you don’t ask), `total`, `next`. Follow `next` as it is until it’s null. Never build or store a cursor: it fits only its own filters, and none survives a restart of the site. On 400 `invalid-cursor`, start at the first page again.
            - **Too fast: 429.** Wait as many seconds as `Retry-After` says, and one more, because it’s rounded down. Then ask again.
            - **Refusals** are `application/problem+json`: `type` ends in `/errors/` and a code, then `title`, `status` and `detail`. What this key may not read answers 404, never 403. A 401, 429 or 500 has no such body, and a 500 is an HTML page.
            - **A number, date or true/false that can’t be read is ignored,** not refused: `level=twenty` gives you every level.
            - **Several values:** `type=Single,Double`, or the parameter twice. A name that doesn’t exist is refused.
            - **Nothing new?** Mixes, songs, charts, skills, channels, versions and tier lists send an `ETag`. Send it back as `If-None-Match`, and the answer is an empty 304.
            - **Look at `scoringModel` before you read a `score`.** `phoenix` goes up to 1,000,000 and has plates. `legacy` is a letter grade, and its numbers don’t compare.

            ## Everybody’s scores

            1. `/api/v2/players?limit=500`, page by page.
            2. For each `userId`: `/api/v2/players/{userId}/scores?mix={{values.Mix}}&limit=500`, page by page.
            3. `/api/v2/charts?mix={{values.Mix}}&limit=500` once. A score’s `chartId` is a chart’s `id`.

            {{HowLongItTakes(tool)}}Do it once, and let deliveries keep it up to date. Everybody’s best on one chart is a single list: `/api/v2/charts/{chartId}/scores?mix={{values.Mix}}`.

            ## Hearing about new scores

            When a player gets new scores, PIU Scores can POST to the tool’s server. Its maker picks what arrives, on the tool’s page:

            - **Score Push:** the scores that changed.
            - **Player ping:** who, and on which mix. `changes` is empty, so ask the API.
            - **PIUGame session:** {{(IsASessionTool(tool) ? "the player’s session on piugame.com. That’s this tool. See below." : "something else entirely, and not for this tool.")}}

            **First, prove the server is yours.** PIU Scores POSTs `{"type":"url_verification"}`. Answer 200 within 10 seconds, with the verification secret as the body. That call has the `X-PIU-Scores-Token` header, and no `X-PIU-Delivery-Id`. Until it passes nothing is sent, and a new address or a new secret needs it again.

            {{(IsASessionTool(tool) ? TheSession(tool) : ADeliveryAndWhatToDoWithIt(tool))}}

            ## Endpoints

            {{endpoints}}

            ## A start in {{language.Name()}}

            The key in it is cut short. Read the whole one from `PIU_KEY`.

            ```{{language.Key()}}
            {{CodeSamples.ThatAsks(language, values)}}
            ```
            {{(IsASessionTool(tool) ? "" : TheOtherDirection(tool, language))}}
            ## Plates and grades

            - Plates, the lowest first: Rough Game, Fair Game, Talented Game, Marvelous Game, Superb Game, Extreme Game, Ultimate Game, Perfect Game. On Rise, a Full Combo reads `Ultimate Game`.
            - Letter grades, the lowest first: F, D, C, B, A, A+, AA, AA+, AAA, AAA+, S, S+, SS, SS+, SSS, SSS+. Where one starts differs from mix to mix, so take `letterGrade` from the API and don’t work it out.

            ## Traps

            - A delivery’s list is called `changes`.
            - `next` is a whole address in the API, and only a path in a delivery.
            - A plate reads `Superb Game` in the API, and `SuperbGame` in a delivery.
            - `recordedAfter` and `since` go by the day of the play. Today’s import can bring last week’s plays, so they can’t tell you what’s new. Deliveries can.
            - A page of 500 from the journal has `next: null` even when there’s more. Ask with `limit=499`.
            - `/scores` holds failed stages, too. `isBroken=false` leaves them out.
            - A chart’s `id` is the same on every mix. Its `level` and `noteCount` aren’t.
            - `gameTag` can be null, and it’s one for each player, not one for each mix.

            ## Questions

            Ask in the PIU Scores Discord: <{{CommunityToolLinks.PiuScoresDiscord}}>. Try every endpoint at <{{values.Site}}/swagger>.

            """.ReplaceLineEndings("\n");
    }

    private static string TheSession(AboutTheTool tool) => $$"""
        ## The PIUGame session

        This tool gets no scores in a delivery. Each time a connected player imports from piugame.com, it gets the session they’re signed in with, once:

        ```json
        {
          "deliveryId": "s-4f819c0e21ab",
          "schemaVersion": 1,
          "sentAt": "2026-12-26T14:21:55+00:00",
          "mix": "{{tool.Values.Mix}}",
          "userId": "3f6e8a1b-0040-4a7b-9d20-5c1e00000040",
          "gameTag": "NIGHTJAR#7",
          "sid": "…"
        }
        ```

        - `sid` is control of the player’s PIUGame account. Use it for this one import. Never store it, never log it.
        - It’s sent once and waits 10 seconds. Answer first, then import. If your server was down, there’s nothing until the player’s next import.
        """;

    private static string ADeliveryAndWhatToDoWithIt(AboutTheTool tool) => $$"""
        **What arrives** has `X-PIU-Delivery-Id` and `X-PIU-Scores-Token` in its headers. Turn away whatever comes without the right token.

        ```json
        {{ADelivery(tool)}}
        ```

        The schema doesn’t cover deliveries, so this is all there is. `gameTag`, `sessionId`, `oldScore`, `newScore`, `plate` and `next` can be null. The two letter grades always are.

        What to do with it, in this order:

        1. Check the token. If it’s wrong, answer 401.
        2. If it’s the verification call, answer with the secret.
        3. If you’ve already handled this `deliveryId`, answer 200 and stop. Keep the ids in your database, not in memory.
        4. If `test` is true, answer 200 and save nothing. Its scores are made up.
        5. Save each change by player, mix and chart.
        6. If `next` isn’t null, there’s more than what arrived. Note down that you have to ask the API for it.
        7. Save the `deliveryId` last. If anything before that fails, answer 500, and the delivery comes again.
        8. Answer 2xx within 10 seconds. Longer work comes after the answer.

        - **Only the first 100 changes arrive.** `next` is then a path, such as `/api/v2/players/{userId}/scores?mix={{tool.Values.Mix}}`. Put the address in front of it, and sign in with the key.
        - **A failure is tried five times:** at once, then after at least 1, 5, 15 and 40 minutes. After that it’s given up, and only the API still has its scores.
        - **It can arrive twice,** with the same `deliveryId` when it’s tried again, and now and then with a new one. Saved by player, mix and chart, neither does any harm.
        - **An older one can arrive after a newer one,** when it had to be tried again. `sentAt` says when it was first made.
        - **Never sent:** scores on any mix but `Phoenix`, `Phoenix2`, `Rise` and `RiseArcade`, scores that were removed, a better plate at the same score, and a failed stage on a chart the player had no score on.
        """;

    private static string TheOtherDirection(AboutTheTool tool, SampleLanguage language) => $$"""

        The other direction, on the tool’s server:

        ```{{language.Key()}}
        {{CodeSamples.ThatReceives(language, tool.Values)}}
        ```

        """;

    private static bool IsASessionTool(AboutTheTool tool) => tool.Mode == WebhookMode.PiuGameSession;

    private static string WhoTheyAre(AboutTheTool tool) => IsASessionTool(tool) ? "those who connected to it and agreed to hand over their PIUGame session"
        : tool.TakesEverybody ? "those who connected to it, and everybody who shares with all tools"
        : "those who connected to it";

    private static string KeysOf(AboutTheTool tool) => tool.Keys.Count == 0 ? "none yet" : string.Join(", ", tool.Keys.Select(key => $"{Plain(key.Name)} (…{key.Last4}, {HowLongItLives(key)})"));

    private static string HowLongItLives(AboutTheTool.NamedKey key) => key.IsExpired ? "expired" : key.ExpiresAt is { } end ? $"expires {Day(end)}" : "never expires";

    private static string WhatItGets(AboutTheTool tool)
    {
        if (tool.Mode == WebhookMode.None) return "none yet. Its maker turns them on under “Deliveries”, on the tool’s page.";
        var name = tool.Mode switch { WebhookMode.ScorePush => "Score Push", WebhookMode.PlayerPing => "Player ping", _ => "PIUGame session" };
        var mixes = tool.Mixes.Count == 0 ? "every mix that sends any" : string.Join(", ", tool.Mixes.Select(mix => $"`{mix}`"));
        return $"{name} to `{tool.SendsTo}`, {(tool.IsVerified ? "verified" : "not verified yet, so nothing is sent")}, for {mixes}.";
    }

    private static string HowLongItTakes(AboutTheTool tool)
    {
        if (tool.Players == 0) return "";
        var requests = PagesOf(tool.Players, RowsAPage) + tool.Players;
        return $"With {HowMany(tool.Players, "player")} that’s at least {Number(requests)} requests, about {HowMany(PagesOf(requests, RequestsAMinute), "minute")} at the limit. ";
    }

    private static string ADelivery(AboutTheTool tool) => JsonSerializer.Serialize(new DeliveryPayload("d-4f819c0e21ab", DeliveryPayload.CurrentSchemaVersion, new DateTimeOffset(2026, 12, 26, 14, 21, 55, TimeSpan.Zero), false,
        new DeliveryPayload.PlayerBlock(tool.Values.Mix, "phoenix", Guid.Parse("3f6e8a1b-0040-4a7b-9d20-5c1e00000040"), "NIGHTJAR", "NIGHTJAR#7"), Guid.Parse("9f2d6c11-7a34-4e0b-8c55-1b2a3c4d5e6f"),
        tool.Mode == WebhookMode.PlayerPing ? [] : [new DeliveryPayload.Change(Guid.Parse("b1c0a6de-52f7-4c1e-9a86-0d7e4f3b2a19"), false, 912000, 951300, null, null, "SuperbGame", false)], null), AsADeliveryIsSent);

    private static int PagesOf(int all, int onOne) => (all + onOne - 1) / onOne;

    private static string HowMany(int count, string what) => $"{Number(count)} {what}{(count == 1 ? "" : "s")}";

    private static string Number(int number) => number.ToString("N0", CultureInfo.InvariantCulture);

    private static string Day(DateTimeOffset at) => at.UtcDateTime.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    private static string Plain(string typed)
    {
        var onOneLine = string.Concat(typed.Select(letter => char.IsControl(letter) || char.IsWhiteSpace(letter) ? ' ' : letter)).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Concat(string.Join(' ', onOneLine).Select(letter => MarksOfMarkdown.Contains(letter) ? $"\\{letter}" : $"{letter}"));
    }
}
