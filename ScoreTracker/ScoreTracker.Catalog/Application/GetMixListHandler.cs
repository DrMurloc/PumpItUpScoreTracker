using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetMixListHandler(MixReader mixes, CatalogMemory memory) : IRequestHandler<GetMixListQuery, IReadOnlyList<MixInAList>>
{
    private const int Pictures = 5;

    public async Task<IReadOnlyList<MixInAList>> Handle(GetMixListQuery request, CancellationToken cancellationToken)
    {
        var onFile = await mixes.Read(cancellationToken);
        return await memory.Get(onFile.Catalog, "Mixes__List", () => Task.FromResult<IReadOnlyList<MixInAList>>(
            Enum.GetValues<MixEnum>().OrderByDescending(mix => mix.DisplayOrder()).Select(mix => InAList(onFile, mix)).ToArray()));
    }

    private static MixInAList InAList(MixesOnFile onFile, MixEnum mix)
    {
        var there = onFile.On(mix);
        var fresh = there.NewSongs.ToArray();
        return new MixInAList(mix, onFile.Known.Years[mix], there.Songs.Count, there.Charts.Count, fresh.Length,
            (fresh.Length > 0 ? fresh : there.Songs).Select(song => song.Song).OrderBy(song => song.Name).Take(Pictures).ToArray());
    }
}
