using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components.Theming;

internal static class GameMarks
{
    private static readonly IReadOnlyDictionary<string, object> Lazily = new Dictionary<string, object> { ["loading"] = "lazy" };

    public static RenderFragment Letter(PhoenixLetterGrade grade, MixEnum mix, bool isBroken = false, bool isRead = true, string? style = null, bool isLazy = false) =>
        new GamePicture("piu-grade", GamePictures.Letter(grade, isBroken, mix), PictureShapes.Of(mix, grade, isBroken), PictureShapes.Letter)
        {
            Says = isRead ? grade.GetName() : "", Words = grade.GetName(), Style = style, More = isLazy ? Lazily : null
        }.Drawn;

    public static RenderFragment Plate(PhoenixPlate plate, MixEnum mix, bool isRead = true, string? style = null, bool isLazy = false) =>
        new GamePicture("piu-plate", GamePictures.Plate(plate, mix), PictureShapes.Of(mix, plate), PictureShapes.Plate)
        {
            Says = isRead ? plate.GetName(mix) : "", Words = plate.GetShorthand(mix), Style = style, More = isLazy ? Lazily : null
        }.Drawn;

    public static RenderFragment Jacket(Song song, string? style = null, string? shape = null, bool isOff = false, bool isEager = false, IReadOnlyDictionary<string, object>? more = null) => builder =>
    {
        builder.OpenElement(0, "img");
        builder.AddMultipleAttributes(1, more!);
        builder.AddAttribute(2, "class", "piu-jacket");
        Load(builder, song, isEager);
        builder.AddAttribute(7, "data-shape", shape);
        builder.AddAttribute(8, "data-off", isOff.When());
        builder.AddAttribute(9, "style", style);
        builder.CloseElement();
        FirstLetter(builder, song, style, shape, isOff, false);
    };

    public static RenderFragment Cover(Song song) => builder =>
    {
        builder.OpenElement(0, "img");
        builder.AddAttribute(2, "class", "art");
        Load(builder, song, false);
        builder.CloseElement();
    };

    public static RenderFragment FadedJacket(Song song, bool isEager) => builder =>
    {
        builder.OpenElement(0, "img");
        builder.AddAttribute(2, "class", "art");
        Load(builder, song, isEager);
        builder.CloseElement();
        FirstLetter(builder, song, null, "cover", false, true);
    };

    public static RenderFragment Slice(Song song, bool isEager) => builder =>
    {
        builder.OpenElement(0, "img");
        builder.AddAttribute(1, "class", "art");
        builder.AddAttribute(2, "draggable", "false");
        Load(builder, song, isEager, "sync");
        builder.CloseElement();
        FirstLetter(builder, song, null, "cover", false, false);
    };

    private static void Load(RenderTreeBuilder builder, Song song, bool isEager, string decoding = "async")
    {
        builder.AddAttribute(3, "loading", isEager ? "eager" : "lazy");
        builder.AddAttribute(4, "decoding", decoding);
        builder.AddAttribute(5, "src", song.ImagePath.ToString());
        builder.AddAttribute(6, "alt", "");
    }

    private static void FirstLetter(RenderTreeBuilder builder, Song song, string? style, string? shape, bool isOff, bool fades)
    {
        builder.OpenElement(10, "span");
        builder.AddAttribute(11, "class", "piu-jacket");
        builder.AddAttribute(12, "data-none", "");
        builder.AddAttribute(13, "data-instead", "");
        builder.AddAttribute(14, "data-fade", fades.When());
        builder.AddAttribute(15, "data-shape", shape);
        builder.AddAttribute(16, "data-off", isOff.When());
        builder.AddAttribute(17, "data-first", Letters.FirstOf(song.Name));
        builder.AddAttribute(18, "style", style);
        builder.CloseElement();
    }
}
