using ScoreTracker.Catalog.Domain.Pql;

namespace ScoreTracker.Catalog.Domain.Search;

internal sealed record FinishedFilter(string Written, bool IsWhole, PqlNode? Tree)
{
    public static FinishedFilter In(PqlContext context, string filter)
    {
        var read = context.Read(filter);
        var written = read.IsFine ? read.Kept : PqlWriter.Write(PqlTree.WithoutTheUnread(read.Tree));
        return new FinishedFilter(written, read.IsFine, context.Read(written).Tree);
    }

    public PqlChartSet Find(PqlContext context)
    {
        return IsWhole || Tree != null ? context.Find(Tree) : context.All.Without(context.All);
    }
}
