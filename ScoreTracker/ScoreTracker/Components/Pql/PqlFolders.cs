using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.Pql;

public static class PqlFolders
{
    public static Folder FolderOn(this FilterLevel level, MixEnum mix)
    {
        return new Folder(level.Side.TypeOn(mix), level.Number);
    }

    public static FilterLevel AsLevel(this Folder folder)
    {
        return new FilterLevel(folder.Type.Category(), folder.Level!.Value);
    }
}
