using Microsoft.Extensions.Localization;
using ScoreTracker.Components;
using ScoreTracker.Domain.Records;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Parts;
using ScoreTracker.Web.Components.Recaps.Words;
using ScoreTracker.Web.Components.Recaps.Year2026.Words;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Cards;

public static class CardInAPicture
{
    private const string Address = "url(#";

    public static RecapShareCard? Of(OpenedRecap recap, IStringLocalizer<App> L, GlowingCharts glows)
    {
        if (recap.Deck is not { Card: { } card, Year: { } year }) return null;

        var lead = CardLead.Of(year, recap.Deck.Type, L);
        var rows = card.Proofs.Select(proof => RowOf(proof, recap, L, glows)).OfType<RecapShareCard.Row>();
        if (lead.Other is { } other)
            rows = rows.Prepend(new RecapShareCard.Row(Plain(new Sentence(L.NameOf(other.Kind)), recap), Plain(L.OnTheCard(other), recap))
                { Sign = Drawn(SignArt.KindsOfYear[other.Kind]) });
        var backingItUp = rows.Take(2).ToArray();
        return new RecapShareCard(recap.Player.Name, new RecapShareCard.Face(PictureOf(recap.Player.Picture),
            Face.InitialOf(recap.Player).ToUpperInvariant(), Face.HueOf(recap.Player)), recap.Edition.Key, lead.Name, Drawn(lead.Sign))
        {
            IsOnTheStage = lead.IsTheDebut,
            First = backingItUp.ElementAtOrDefault(0),
            Second = backingItUp.ElementAtOrDefault(1)
        };
    }

    private static RecapShareCard.Row? RowOf(Proof proof, OpenedRecap recap, IStringLocalizer<App> L, GlowingCharts glows)
    {
        if (ProofOnTheCard.Of(proof, L, recap) is not { } told) return null;

        var isAPlaceInTheWorld = proof is PlainProof.PlaceInTheWorld;
        var ball = !isAPlaceInTheWorld && told.Chart is { } chart ? ShareCardImages.DifficultyBubble(chart, glows) : null;
        return new RecapShareCard.Row(Plain(told.Name, recap),
            string.Join(recap.Words.BetweenSentences, told.Line.Select(sentence => Plain(sentence, recap))))
        {
            IsInGold = isAPlaceInTheWorld,
            Badge = told.Badge is { } badge ? Framed(BadgePictures.Of(badge)) : null,
            Sign = isAPlaceInTheWorld ? Drawn(DoorSigns.All[typeof(MoreDoor.WorldFamous)]) : told.Sign is { } sign ? Drawn(sign) : null,
            Ball = ball == null ? null : new RecapShareCard.Picture(ball.Address),
            BallGlowHex = ball?.Hex,
            Number = told.Count is { } count ? recap.Words.Count(count) : null
        };
    }

    private static string Plain(Sentence sentence, OpenedRecap recap)
    {
        return recap.Words.Plain(sentence.Text, sentence.With);
    }

    private static RecapShareCard.Badge Framed(BadgePicture badge)
    {
        var (left, top, width, height) = badge.InItsFrame();
        return new RecapShareCard.Badge(PictureOf(badge.Address)!, left, top, width, height);
    }

    private static RecapShareCard.Picture? PictureOf(Uri? address)
    {
        return address != null && SmallCopies.Of(address) is { } small ? new RecapShareCard.Picture(small, address.ToString()) : null;
    }

    public static RecapShareCard.Sign Drawn(Sign sign)
    {
        var art = sign.LiesOnACoin
            ? $"<path d=\"{SignArt.Coin}\"/><g style=\"fill:var(--k)\" transform=\"translate(15.2 15.2) scale(1.05)\">{sign.Art}</g>"
            : sign.Art;
        var masks = SignArt.Masks.Where(mask => art.Contains($"{Address}{mask.Key})"))
            .Select(mask => $"<mask id=\"{mask.Key}\">{mask.Value}</mask>");
        return new RecapShareCard.Sign(string.Concat(masks) + art, sign.Reach.Left, sign.Reach.Top, sign.Reach.Right, sign.Reach.Bottom);
    }
}
