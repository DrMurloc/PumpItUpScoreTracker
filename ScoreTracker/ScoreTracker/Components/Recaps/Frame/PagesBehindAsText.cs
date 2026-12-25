using System.Globalization;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;

namespace ScoreTracker.Web.Components.Recaps.Frame;

public sealed class PagesBehindAsText(IHtmlContent recap) : IHtmlAsyncContent
{
    public async ValueTask WriteToAsync(TextWriter writer)
    {
        await using var page = new StringWriter(CultureInfo.InvariantCulture);
        if (recap is IHtmlAsyncContent component) await component.WriteToAsync(page);
        else recap.WriteTo(page, HtmlEncoder.Default);
        Send(page, writer);
    }

    public void WriteTo(TextWriter writer, HtmlEncoder encoder)
    {
        using var page = new StringWriter(CultureInfo.InvariantCulture);
        recap.WriteTo(page, encoder);
        Send(page, writer);
    }

    private static void Send(StringWriter page, TextWriter writer)
    {
        var html = page.GetStringBuilder().Replace("<template data-", "<script type=\"text/html\" data-")
            .Replace("</template>", "</script>");
        foreach (var part in html.GetChunks()) writer.Write(part.Span);
    }
}
