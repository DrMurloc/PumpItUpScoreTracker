using ApexCharts;
using ScoreTracker.Components.Theming;

namespace ScoreTracker.Web.Services.Theming;

public static class ApexChartTheming
{
    public const string WrapperClass = "themed-apex";

    public static ApexChartOptions<TItem> BaseOptions<TItem>(MixPalette palette) where TItem : class
    {
        return new ApexChartOptions<TItem>
        {
            Chart = new Chart
            {
                Toolbar = new Toolbar { Show = false },
                Zoom = new Zoom { Enabled = false },
                Selection = new Selection { Enabled = false },
                Background = "transparent",
                FontFamily = "Barlow Condensed, Bahnschrift, Arial Narrow, sans-serif",
                ForeColor = palette.InkMuted
            },
            Grid = new Grid { BorderColor = "rgba(255,255,255,.08)" },
            Theme = new Theme { Mode = Mode.Dark }
        };
    }
}
