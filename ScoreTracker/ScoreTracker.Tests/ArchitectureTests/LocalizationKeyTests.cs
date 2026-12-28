using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ScoreTracker.Domain.Models;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     The resx files are the localization contract, and MSBuild's GenerateResource enforces two
///     rules on them that are invisible at runtime until a player switches language.
///     <para>
///         First: duplicate names are deduplicated <em>case-insensitively</em>, first-wins, and the
///         loser is dropped from the compiled satellite entirely (MSB3568, "ignored"). Two keys
///         differing only by case therefore cannot coexist — the second one resolves to nothing, the
///         localizer falls back to the key text, and every non-English locale silently renders
///         English. English looks perfect the whole time, because the key text <em>is</em> the
///         English copy, which is why this survived a full QC pass.
///     </para>
///     <para>
///         Second: a key present in en-US but missing from a translated locale has the same
///         effect for that locale alone.
///     </para>
///     <para>
///         Third: a text the code looks up with no entry in any locale shows its English wording in
///         all nine, and the two rules above only compare the files with each other.
///     </para>
///     All three are ratchets: a text that goes live lands in every locale at once (docs/LOCALIZATION.md),
///     and its key never differs from an existing one by case alone.
/// </summary>
public sealed class LocalizationKeyTests
{
    private const string BaseLocale = "en-US";

    /// <summary>The Murloc joke locale. At full key parity since 2026-07-28 — see MurlocLocale below.</summary>
    private const string MurlocLocale = "en-ZW";

    private const string Literal = @"""(?:[^""\\]|\\.)*""(?:\s*\+\s*""(?:[^""\\]|\\.)*"")*";

    /// <summary>
    ///     A lookup whose text is written at the call site: <c>L["…"]</c>, <c>L["…" + "…", x]</c>,
    ///     <c>L[one ? "…" : "…"]</c>, <c>L.GetString("…")</c> and <c>_localizer.Get(culture, "…")</c>.
    /// </summary>
    private static readonly Regex TextLookup = new(
        @"(?<!\w)_?(?:L|l|[Ll]ocalizer)(?:\[|\.GetString\(|\.Get\([^,""]+,)\s*(?:[^""\[\]();]*\?\s*)?" +
        $@"(?<text>{Literal})(?:\s*:\s*(?<text>{Literal}))?\s*[\],)]", RegexOptions.Compiled);

    /// <summary>
    ///     While a feature is hidden behind its toggle, its texts may wait for their languages: the epic's first ticket
    ///     lists the folders its new pages and components go in, and going live deletes the line. Deleting it is
    ///     what prints the list of texts to translate, and deleting the toggle without it fails the build here.
    /// </summary>
    private static readonly Dictionary<FeatureToggle, string[]> WaitingForLanguages = new()
    {
        [FeatureToggle.ComponentLibrary] = new[]
        {
            "ScoreTracker/ScoreTracker.Components/Lights/",
            "ScoreTracker/ScoreTracker.Components/Boards/EarlierScores.razor",
            "ScoreTracker/ScoreTracker.Components/Boards/NewsRow.razor",
            "ScoreTracker/ScoreTracker.Components/Boards/OpenBoard.razor",
            "ScoreTracker/ScoreTracker.Components/Decks/Month",
            "ScoreTracker/ScoreTracker.Components/Players/CountrySign.razor",
            "ScoreTracker/ScoreTracker.Components/Players/KeyedSign.cs",
            "ScoreTracker/ScoreTracker.Components/Sessions/",
            "ScoreTracker/ScoreTracker.Components/Text/Time.razor"
        },
        [FeatureToggle.CommunityToolsPages] = new[]
        {
            "ScoreTracker/ScoreTracker/Components/CommunityTools/Wires/"
        },
        [FeatureToggle.CommunityMap] = new[]
        {
            "ScoreTracker/ScoreTracker/Components/CommunityMap/",
            "ScoreTracker/ScoreTracker/Pages/CommunityMap/"
        },
        [FeatureToggle.OpenBoard] = new[]
        {
            "ScoreTracker/ScoreTracker/Components/Weekly/"
        },
        [FeatureToggle.Skyline] = new[]
        {
            "ScoreTracker/ScoreTracker/Components/SessionsPage/"
        },
        [FeatureToggle.Randomizer] = new[]
        {
            "ScoreTracker/ScoreTracker.Components/Draws/",
            "ScoreTracker/ScoreTracker.Components/Filters/",
            "ScoreTracker/ScoreTracker.Components/Levels/",
            "ScoreTracker/ScoreTracker/Components/Pql/",
            "ScoreTracker/ScoreTracker/Components/Randomizer/",
            "ScoreTracker/ScoreTracker/Pages/Randomizer/"
        }
    };

    private static readonly Regex ShippedSource = new(
        @"^ScoreTracker/(?!ScoreTracker\.(?:Tests|ExplorationTests|AppHost)).*\.(?:cs|razor|cshtml)$",
        RegexOptions.Compiled);

    /// <summary>
    ///     Every resx opens with a schema comment that contains four example
    ///     <c>&lt;data&gt;</c> elements. A tool inserting a key alphabetically can anchor on one
    ///     of those examples and drop the new key <em>inside the comment</em>, where
    ///     GenerateResource never sees it — and neither does any other check here, because
    ///     XDocument does not treat commented-out markup as an element. The key is in the file,
    ///     referenced by <c>L["…"]</c>, absent from every locale, and nothing goes red: the UI
    ///     just renders the key name. That happened to 38 keys in the qualifiers overhaul.
    /// </summary>
    [Fact]
    public void NoResxDataElementsHideInsideTheSchemaComment()
    {
        var allowed = new HashSet<string> { "Name1", "Color1", "Bitmap1", "Icon1" };
        var violations = new List<string>();

        var dir = Path.Combine(SourceTree.SolutionRoot, "ScoreTracker", "Resources");
        foreach (var file in Directory.EnumerateFiles(dir, "App.*.resx").OrderBy(f => f, StringComparer.Ordinal))
        {
            var text = File.ReadAllText(file);
            foreach (Match comment in Regex.Matches(text, "<!--.*?-->", RegexOptions.Singleline))
            foreach (Match data in Regex.Matches(comment.Value, "<data name=\"([^\"]+)\""))
            {
                var name = data.Groups[1].Value;
                if (allowed.Contains(name)) continue;
                violations.Add(
                    $"{Path.GetFileName(file)}: '{name}' is inside an XML comment — it will never reach the compiled resources, and the UI will render the key name instead of the translation. Move it out to a real <data> element.");
            }
        }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void NoResxKeysCollideOnlyByCase()
    {
        var violations = new List<string>();
        foreach (var (locale, keys) in ReadAllLocales())
            foreach (var group in keys.GroupBy(k => k, StringComparer.OrdinalIgnoreCase)
                         .Where(g => g.Count() > 1))
            {
                var casings = string.Join(", ", group.Select(k => $"'{k}'"));
                violations.Add(
                    $"App.{locale}.resx: {casings} differ only by case — GenerateResource keeps the first and drops the rest, so the dropped call sites render untranslated English. Pick one canonical key and update the call sites.");
            }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void EveryLocaleCoversTheSameKeysAsEnUs()
    {
        var locales = ReadAllLocales().ToDictionary(x => x.Locale, x => x.Keys);
        var baseKeys = new HashSet<string>(locales[BaseLocale], StringComparer.Ordinal);

        var violations = new List<string>();
        foreach (var (locale, keys) in locales.Select(kv => (kv.Key, kv.Value)))
        {
            if (locale == BaseLocale) continue;

            var present = new HashSet<string>(keys, StringComparer.Ordinal);
            var missing = baseKeys.Except(present).OrderBy(k => k, StringComparer.Ordinal).ToList();
            var extra = present.Except(baseKeys).OrderBy(k => k, StringComparer.Ordinal).ToList();

            if (missing.Count > 0)
                violations.Add(
                    $"App.{locale}.resx is missing {missing.Count} key(s) present in {BaseLocale} — these render English for {locale}: {Preview(missing)}");
            if (extra.Count > 0)
                violations.Add(
                    $"App.{locale}.resx has {extra.Count} key(s) absent from {BaseLocale} — either the key is dead and should go, or {BaseLocale} needs it: {Preview(extra)}");
        }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    /// <summary>
    ///     A text with no entry looks fine in English, because the key is the English wording, so a
    ///     forgotten one reaches every other language unseen. 129 had by December 2026, most of the
    ///     Chart Randomizer's among them.
    ///     <para>
    ///         A key built while the app runs (<c>L[widget.NameKey]</c>, <c>L[$"…"]</c>) is outside its
    ///         sight: whoever adds one adds its entries by hand.
    ///     </para>
    /// </summary>
    [Fact]
    [Trait("Verifies", "RAND-017")]
    [Trait("Verifies", "SPECTATE-010")]
    public void EveryTextInTheCodeHasAnEntry()
    {
        var entries = new HashSet<string>(ReadAllLocales().Single(x => x.Locale == BaseLocale).Keys,
            StringComparer.Ordinal);
        var lookups = 0;
        var violations = new List<string>();
        var waiting = WaitingForLanguages.Values.SelectMany(folders => folders).ToArray();
        foreach (var file in SourceTree.Files().Where(f => ShippedSource.IsMatch(f))
                     .Where(f => !waiting.Any(folder => f.StartsWith(folder, StringComparison.Ordinal)))
                     .OrderBy(f => f, StringComparer.Ordinal))
        {
            var source = SourceTree.ReadAllText(file);
            foreach (Match lookup in TextLookup.Matches(source))
            foreach (Capture text in lookup.Groups["text"].Captures)
            {
                lookups++;
                var key = Regex.Unescape(string.Concat(Regex.Matches(text.Value, @"""((?:[^""\\]|\\.)*)""")
                    .Select(m => m.Groups[1].Value)));
                if (entries.Contains(key)) continue;

                var line = source.AsSpan(0, text.Index).Count('\n') + 1;
                violations.Add($"{file}:{line}: '{key}'");
            }
        }

        Assert.True(lookups > 5000, $"Only {lookups} lookups found: the scan no longer sees the code.");
        Assert.True(violations.Count == 0,
            $"{violations.Count} text(s) have no entry in App.{BaseLocale}.resx, so every language shows them in English. Add each one to all nine files:{Environment.NewLine}{string.Join(Environment.NewLine, violations)}");
    }

    /// <summary>
    ///     Keys are stored alphabetically so that concurrent branches touching localization edit
    ///     different parts of the file. Appending at the end put every branch's new keys on the same
    ///     handful of lines, which made a conflict near-certain — and resx conflicts resolve badly:
    ///     both sides append before <c>&lt;/root&gt;</c> and each side's last element is closed by the
    ///     <em>shared</em> <c>&lt;/data&gt;</c> after the conflict, so naively keeping both halves
    ///     leaves an element unterminated.
    ///     <para>
    ///         The comparer is <see cref="StringComparer.OrdinalIgnoreCase" />, which keeps
    ///         same-word-different-register keys adjacent ("Min" next to "{0} min") rather than
    ///         separating them by the whole uppercase range as an ordinal sort would. It is a strict
    ///         total order here precisely because case-only collisions are banned above, so there are
    ///         no ties and the order is deterministic.
    ///     </para>
    /// </summary>
    [Fact]
    public void ResxKeysAreStoredAlphabetically()
    {
        var violations = new List<string>();
        foreach (var (locale, keys) in ReadAllLocales())
            for (var i = 1; i < keys.Count; i++)
            {
                if (StringComparer.OrdinalIgnoreCase.Compare(keys[i - 1], keys[i]) <= 0) continue;

                violations.Add(
                    $"App.{locale}.resx: '{keys[i]}' follows '{keys[i - 1]}' — keys are stored alphabetically (OrdinalIgnoreCase) so branches touching localization edit different lines. Insert the entry in sorted position rather than appending at the end.");
                break;
            }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    /// <summary>
    ///     Murloc is a joke locale, and the joke only works if it is committed to. Every batch that
    ///     wrote en-ZW without a rule reached for the same shortcut — mangle the vowels out of the
    ///     English ("Search" to "Srglrch", "Back" to "Blrrgk") or just leave the English alone — which
    ///     reads as a speech impediment rather than a language and left 297 values in plain English.
    ///     <para>
    ///         The alphabet below is what the locale's original hand-written entries used, plus 'b'
    ///         and 'a'. Letters outside it are exactly where English creeps back in, so the letter set
    ///         is the ratchet. Acronyms, bracketed placeholders and the protected proper nouns are
    ///         excluded — a Murloc still has to be able to find piugame.com.
    ///     </para>
    ///     The syllables to build a word from are in docs/LOCALIZATION.md, under Murloc.
    /// </summary>
    [Fact]
    public void MurlocValuesUseOnlyTheMurlocAlphabet()
    {
        const string alphabet = "abglmopru";
        string[] protectedNouns =
        [
            "Pump It Up", "PIUGame.com", "PIUGAME.com", "piugame.com", "PIU Center", "piucenter",
            "Iolite Sky",
            "Start.GG", "SkillAttack", "DrMurloc", "PUMBILITY", "Pumbility", "piuscores", "PIUGAME",
            "PIUGame", "YouTube", "Youtube", "Discord", "Google", "Phoenix", "Murloc", "BITE",
            "Swagger",
            "PIU Tracker",
            "GitHub", "GitLab", "Codeberg",
            "Claude",
            "scores.csv",
            "Don't Be An Asshole",
            "MR_WEQ", "daryen",
            "Windows", "Word", "Excel", "Warm Up"
        ];

        var violations = new List<string>();
        foreach (var (key, value) in ReadValues(MurlocLocale))
        {
            var stripped = value;
            foreach (var noun in protectedNouns.OrderByDescending(n => n.Length))
                stripped = stripped.Replace(noun, " ", StringComparison.Ordinal);
            stripped = Regex.Replace(stripped, @"\{[^}]*\}", " ");
            stripped = Regex.Replace(stripped, @"\b[A-Z][A-Z0-9]+\b", " ");

            var offending = Regex.Matches(stripped, "[A-Za-z]+")
                .Select(m => m.Value)
                .FirstOrDefault(w => w.ToLowerInvariant().Any(c => !alphabet.Contains(c)));

            if (offending != null)
                violations.Add(
                    $"'{key}' = '{value}' — '{offending}' uses letters outside the Murloc alphabet '{alphabet}'. Build the word from the syllables in docs/LOCALIZATION.md, under Murloc, instead of mangling the English.");
        }

        Assert.True(violations.Count == 0,
            $"{violations.Count} Murloc value(s) leak English:{Environment.NewLine}{string.Join(Environment.NewLine, violations.Take(20))}");
    }

    private static IEnumerable<(string Key, string Value)> ReadValues(string locale)
    {
        var file = Path.Combine(SourceTree.SolutionRoot, "ScoreTracker", "Resources", $"App.{locale}.resx");
        return XDocument.Load(file).Root!
            .Elements("data")
            .Select(d => ((string?)d.Attribute("name"), d.Element("value")?.Value))
            .Where(x => x.Item1 != null && x.Item2 != null)
            .Select(x => (x.Item1!, x.Item2!))
            .ToList();
    }

    private static string Preview(IReadOnlyCollection<string> keys) =>
        string.Join(", ", keys.Take(10).Select(k => $"'{k}'")) + (keys.Count > 10 ? ", …" : string.Empty);

    private static IEnumerable<(string Locale, List<string> Keys)> ReadAllLocales()
    {
        var dir = Path.Combine(SourceTree.SolutionRoot, "ScoreTracker", "Resources");
        foreach (var file in Directory.EnumerateFiles(dir, "App.*.resx").OrderBy(f => f, StringComparer.Ordinal))
        {
            var locale = Path.GetFileNameWithoutExtension(file)["App.".Length..];
            var keys = XDocument.Load(file).Root!
                .Elements("data")
                .Select(d => (string?)d.Attribute("name"))
                .Where(n => n != null)
                .Select(n => n!)
                .ToList();
            yield return (locale, keys);
        }
    }
}
