using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

internal static class Faces
{
    public static string HeightOf(ArtSize size) => size switch
    {
        ArtSize.Tile => "2rem",
        ArtSize.Card => "2.5rem",
        ArtSize.Page => "3.5rem",
        _ => "1.5rem"
    };

    public static RenderFragment Of(PlayerCard player, string? readAs = null, string? style = null, IReadOnlyDictionary<string, object>? more = null) => builder =>
    {
        builder.OpenElement(0, "span");
        builder.AddMultipleAttributes(1, more!);
        builder.AddAttribute(2, "class", "piu-face");
        builder.AddAttribute(3, "data-letter", player.HasLeft ? null : Letters.FirstReadableOf(player.Name));
        builder.AddAttribute(4, "role", readAs == null ? null : "img");
        builder.AddAttribute(5, "aria-label", readAs);
        builder.AddAttribute(6, "aria-hidden", readAs == null ? "true" : null);
        builder.AddAttribute(7, "style", style);
        if (player.HasLeft)
        {
            builder.AddContent(8, IconArt.Draw("person"));
        }
        else if (player.Picture != null)
        {
            builder.OpenElement(9, "img");
            builder.AddAttribute(10, "src", player.Picture);
            builder.AddAttribute(11, "alt", "");
            builder.CloseElement();
        }

        builder.CloseElement();
    };
}
