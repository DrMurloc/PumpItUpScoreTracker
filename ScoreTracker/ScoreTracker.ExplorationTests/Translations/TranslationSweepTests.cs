using MediatR;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.ChartComments.Domain;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ExplorationTests.Translations.Evaluation;
using ScoreTracker.Translations.Contracts;
using ScoreTracker.Translations.Contracts.Commands;
using Xunit.Abstractions;

namespace ScoreTracker.ExplorationTests.Translations;

public sealed class TranslationSweepTests(ITestOutputHelper output)
{
    private const int Concurrency = 4;

    private static IMediator BuildMediator()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMediatR(o =>
            o.RegisterServicesFromAssemblies(typeof(TranslateCommentHandler).Assembly));
        services.AddSingleton<ILanguageModelClient>(AnthropicLanguageModelClient.Create());

        return services.BuildServiceProvider().GetRequiredService<IMediator>();
    }

    [TranslationProbeFact]
    public async Task SmokeOneCommentOnSonnet()
    {
        var comment = TranslationCorpus.All.First(c => c.Id == "spartan7919");
        var mediator = BuildMediator();

        var outcome = await mediator.Send(
            new TranslateCommentCommand(comment.Text, ModelArm.Sonnet.ModelId));

        output.WriteLine($"source: {outcome.Pivot.SourceLanguage}  register: {outcome.Pivot.Register}  " +
                         $"formality marked: {outcome.Pivot.FormalityMarked}");
        output.WriteLine($"tone: {outcome.Pivot.Tone}");
        output.WriteLine($"en-US: {outcome.Pivot.English}");
        foreach (var (locale, text) in outcome.Translations) output.WriteLine($"{locale}: {text}");

        var cost = outcome.Calls.Sum(c => ModelArm.Sonnet.Cost(c.Usage));
        foreach (var call in outcome.Calls)
            output.WriteLine($"{call.Stage}: in {call.Usage.InputTokens} out {call.Usage.OutputTokens}");
        output.WriteLine($"cost: ${cost:F5}");

        Assert.Equal("ko", outcome.Pivot.SourceLanguage);

        var expected = TranslationTarget.ForSource(outcome.Pivot.SourceLanguage);
        Assert.DoesNotContain("ko-KR", expected);
        Assert.Equal(expected.Count, outcome.Translations.Count);
        Assert.All(expected, locale => Assert.True(
            !string.IsNullOrWhiteSpace(outcome.Translations.GetValueOrDefault(locale)),
            $"{locale} came back empty."));
    }

    [TranslationProbeFact]
    public async Task SweepThreeArmsOverTheCorpus()
    {
        await Sweep(ModelArm.All);
    }

    [TranslationProbeFact]
    public async Task SweepSonnetOverTheCorpus()
    {
        await Sweep([ModelArm.Sonnet]);
    }

    private async Task Sweep(IReadOnlyList<ModelArm> arms)
    {
        var mediator = BuildMediator();
        var gate = new SemaphoreSlim(Concurrency);

        async Task<SweepResult> Translate(ModelArm arm, CorpusComment comment)
        {
            await gate.WaitAsync();
            try
            {
                var marked = CommentText.ExtractLinks(comment.Text);
                var outcome = await mediator.Send(new TranslateCommentCommand(marked.Text, arm.ModelId));

                return new SweepResult(arm, comment, outcome, null);
            }
            catch (Exception exception)
            {
                return new SweepResult(arm, comment, null, exception.Message);
            }
            finally
            {
                gate.Release();
            }
        }

        var results = (await Task.WhenAll(arms
            .SelectMany(arm => TranslationCorpus.All.Select(comment => (arm, comment)))
            .Select(pair => Translate(pair.arm, pair.comment)))).ToArray();

        var retried = await Task.WhenAll(results
            .Where(r => r.Outcome == null)
            .Select(r => Translate(r.Arm, r.Comment)));

        foreach (var attempt in retried.Where(r => r.Outcome != null))
            results[Array.FindIndex(results,
                r => r.Arm == attempt.Arm && r.Comment.Id == attempt.Comment.Id)] = attempt;

        if (retried.Length > 0)
            output.WriteLine($"retried {retried.Length}, recovered {retried.Count(r => r.Outcome != null)}");

        Directory.CreateDirectory(TranslationProbeConfiguration.ReportDirectory);
        var name = arms.Count == ModelArm.All.Count ? "sweep" : $"sweep-{arms[0].ModelId}";
        var path = Path.Combine(TranslationProbeConfiguration.ReportDirectory, $"{name}.md");
        await File.WriteAllTextAsync(path,
            SweepReport.Write(results, string.Join(", ", arms.Select(a => a.Name))));

        foreach (var arm in arms)
        {
            var forArm = results.Where(r => r.Arm == arm).ToArray();
            var findings = forArm.SelectMany(r => r.Entities).ToArray();
            output.WriteLine(
                $"{arm.Name}: ${forArm.Sum(r => r.Cost):F4}  " +
                $"failures {forArm.Count(r => r.Outcome == null)}  " +
                $"entities {findings.Count(f => f.Survived)}/{findings.Length}  " +
                $"language {forArm.Count(r => r.DetectedLanguageCorrectly)}/{forArm.Length}");

            var gateChecks = forArm
                .Where(r => r.Outcome != null)
                .Select(r => (Result: r, Marked: CommentText.ExtractLinks(r.Comment.Text)))
                .Where(x => x.Marked.Links.Count > 0)
                .SelectMany(x => x.Result.Outcome!.Translations.Select(t => (
                    x.Result.Comment.Id, Locale: t.Key,
                    Passes: CommentText.LinkSetsMatch(x.Result.Comment.Text, x.Marked.Substitute(t.Value)))))
                .ToArray();
            if (gateChecks.Length > 0)
            {
                output.WriteLine(
                    $"{arm.Name}: link gate {gateChecks.Count(c => c.Passes)}/{gateChecks.Length} " +
                    "renderings survive substitute + set-equality");
                foreach (var failed in gateChecks.Where(c => !c.Passes))
                    output.WriteLine($"  DISCARDED in production: {failed.Id} {failed.Locale}");
            }
        }

        output.WriteLine($"report: {path}");
        output.WriteLine($"total spend: ${results.Sum(r => r.Cost):F4}");

        Assert.True(results.Count(r => r.Outcome != null) > results.Length / 2,
            "More than half the sweep failed — the harness is broken, not the models.");
    }
}
