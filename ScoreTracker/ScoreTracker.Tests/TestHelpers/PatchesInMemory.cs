using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ScoreTracker.Catalog.Domain.Patches;

namespace ScoreTracker.Tests.TestHelpers;

internal sealed class PatchesInMemory : IPatchRepository
{
    private readonly HashSet<string> _asked = [];

    public List<KeptPatch> Patches { get; private set; } = [];

    public DateTimeOffset? AskedAt { get; private set; }

    public Task<IReadOnlyList<KeptPatch>> GetAll(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<KeptPatch>>(Patches.Select(patch => PatchJson.Read<KeptPatch>(PatchJson.Write(patch))).ToArray());

    public Task<(int NamesWithoutAChart, IReadOnlyList<(string Version, KeptSong Song)> Left)> GetUpkeep(string aliases, CancellationToken cancellationToken) =>
        Task.FromResult<(int, IReadOnlyList<(string, KeptSong)>)>((0, Patches.SelectMany(patch => patch.Songs.Where(song => !song.IsIn).Select(song => (patch.Version, song))).ToArray()));

    public Task Keep(KeptPatch patch, CancellationToken cancellationToken)
    {
        Patches = [patch, .. Patches.Where(each => each.Version != patch.Version).Select(each => each with { Songs = each.Songs.Where(song => !song.IsIn).ToArray() }).Where(each => each.Songs.Count > 0)];
        return Task.CompletedTask;
    }

    public Task Keep(string version, KeptSong song, CancellationToken cancellationToken)
    {
        Patches = Patches.Select(patch => patch.Version == version ? patch with { Songs = patch.Songs.Select(each => each.Place == song.Place ? song : each).ToArray() } : patch).ToList();
        return Task.CompletedTask;
    }

    public Task<bool> MayAsk(string version, DateTimeOffset now, CancellationToken cancellationToken)
    {
        AskedAt = now;
        return Task.FromResult(_asked.Add(version));
    }
}
