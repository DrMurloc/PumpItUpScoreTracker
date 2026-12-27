using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Web.Components.Account.Settings;

public sealed record AvatarPicture(AvatarRecord Avatar, int Version)
{
    public Uri Address => Avatar.Pictures[Version].ImageUrl;

    public static AvatarPicture? At(Uri address, IEnumerable<AvatarRecord> avatars)
    {
        var file = FileOf(address);
        return avatars.SelectMany(avatar => avatar.Pictures.Select((picture, version) => (Picture: picture, Mine: new AvatarPicture(avatar, version))))
            .Where(each => each.Picture.AllUrls.Any(url => FileOf(url) == file)).Select(each => each.Mine).FirstOrDefault();
    }

    private static string FileOf(Uri address) => string.Join('/', Uri.UnescapeDataString(address.AbsolutePath).Split('/', StringSplitOptions.RemoveEmptyEntries));
}
