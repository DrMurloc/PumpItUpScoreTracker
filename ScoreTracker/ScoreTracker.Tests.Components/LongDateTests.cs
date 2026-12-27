using System;
using System.Globalization;
using ScoreTracker.Web.Services.Localization;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class LongDateTests
{
    [Theory]
    [InlineData("en-US", "Friday, 1 January 2027")]
    [InlineData("en-ZW", "Friday, 1 January 2027")]
    [InlineData("es-ES", "viernes, 1 de enero de 2027")]
    [InlineData("es-MX", "viernes, 1 de enero de 2027")]
    [InlineData("fr-FR", "vendredi 1 janvier 2027")]
    [InlineData("it-IT", "venerdì 1 gennaio 2027")]
    [InlineData("ja-JP", "2027年1月1日金曜日")]
    [InlineData("ko-KR", "2027년 1월 1일 금요일")]
    [InlineData("pt-BR", "sexta-feira, 1 de janeiro de 2027")]
    [Trait("Verifies", "LANG-010")]
    public void ADateIsWrittenOutWithItsWeekdayAsItsLanguageWritesIt(string culture, string day)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);

            Assert.Equal(day, LongDate.WithTheWeekday(new DateOnly(2027, 1, 1)));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [InlineData("en-US", "5 July 2026", "July 2026")]
    [InlineData("en-ZW", "5 July 2026", "July 2026")]
    [InlineData("es-ES", "5 de julio de 2026", "julio de 2026")]
    [InlineData("es-MX", "5 de julio de 2026", "julio de 2026")]
    [InlineData("fr-FR", "5 juillet 2026", "juillet 2026")]
    [InlineData("it-IT", "5 luglio 2026", "luglio 2026")]
    [InlineData("ja-JP", "2026年7月5日", "2026年7月")]
    [InlineData("ko-KR", "2026년 7월 5일", "2026년 7월")]
    [InlineData("pt-BR", "5 de julho de 2026", "julho de 2026")]
    [Trait("Verifies", "LANG-010")]
    public void ADateIsWrittenOutAsItsLanguageWritesItWithoutTheWeekday(string culture, string day, string month)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);

            Assert.Equal(day, LongDate.Of(new DateOnly(2026, 7, 5)));
            Assert.Equal(month, LongDate.MonthOf(new DateOnly(2026, 7, 5)));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }
}
