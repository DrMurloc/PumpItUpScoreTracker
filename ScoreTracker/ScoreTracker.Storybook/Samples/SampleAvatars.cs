namespace ScoreTracker.Storybook;

public sealed record SampleAvatar(string Name, string Picture, string? Second = null, bool IsInXX = false);

public static class SampleAvatars
{
    private const string Pictures = "https://piuimages.arroweclip.se/avatars/";

    public static readonly IReadOnlyList<SampleAvatar> All =
    [
        Of("Arca", "p2/6992859b696b2a0e4bd5b607454a5906") with { IsInXX = true }, Of("Azura", "p2/066f504c65fd3611e081b2a70c39c147", "4f617606e7751b2dc2559d80f09c40bf"), Of("CanCan Rangers", "p2/3b1f557fa939dbb0443dcaa8748ae11b") with { IsInXX = true },
        Of("Detective Jupin", "p2/0015ee3f24b5766ad193eee77d6e2a4e"), Of("Devit", "p2/0ca2fb923c7f6d173feb8ae38996053f") with { IsInXX = true }, Of("Devit's Despair", "p2/a3b9583104258d96d9b163d03e749eec"),
        Of("Devit's Hope", "p2/59cee2e0df4c4be1d318e986d491cc47", "1df54cb299773ae8dfda2959e76e5009"), Of("Human Faced Being", "p2/0f5cbf9469906bbdb4a07deb62d02b4a") with { IsInXX = true }, Of("Lightning Green", "p2/38be9d13894a90c796c6dba77a72c49d") with { IsInXX = true },
        Of("Michael", "p2/7e48efd1edbffa7926364726dd92fb01"), Of("Pale Rider", "p2/5e72ea75748c6c3f010ed856d1614105"), Of("Pincho", "p2/759bb6007aa0a3a771c4424f1151a0a6"),
        Of("PIU-NX-01 Phenix", "p2/4c8827d805d35224ee1651ded58c24e1"), Of("Rae A", "p2/3dbd4b75cc14a338e2253a708c77a5b8") with { IsInXX = true }
    ];

    private static SampleAvatar Of(string name, string picture, string? second = null) => new(name, $"{Pictures}{picture}.png", second == null ? null : $"{Pictures}{second}.png");
}
