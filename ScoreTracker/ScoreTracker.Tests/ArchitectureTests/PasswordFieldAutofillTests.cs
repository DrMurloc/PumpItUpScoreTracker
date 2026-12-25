using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     Password-manager posture ratchet (import-fields fix, 2026-08-24): every masked
///     MudTextField declares what a password manager should do with it, via one of the
///     <c>PasswordManagerHints</c> bundles in its <c>UserAttributes</c>. MudBlazor emits no
///     <c>name</c> or <c>autocomplete</c> on its own, and a bare masked input fails in one of
///     two directions: a credential field managers cannot find (so nothing fills), or a
///     secret field they guess at (offering to fill a piugame password into a webhook
///     header). The shared bundles also pin the attribute values identical across surfaces,
///     so the entry a manager saves from the login page is offered on every credential
///     surface — managers key on our domain, not the field.
///     <para>
///         A library has no MudBlazor in it, so there a masked field is a plain
///         <c>&lt;input type="password"&gt;</c>, and it carries an <c>autocomplete</c> of its own. So does one
///         whose type is only known while it runs (<c>type="@…"</c>), as the box in the library's TextField.
///     </para>
///     <para>
///         TextField tells managers to leave a <c>TextType.Secret</c> alone, which is right for a token and
///         wrong for a login. So one that's called a password says for itself what it is, and a piugame login
///         is asked for with LoginFields, which tells them the same names and values as the bundles here
///         (<c>LoginFieldsTests</c>).
///     </para>
/// </summary>
public sealed class PasswordFieldAutofillTests
{
    private static readonly Regex MaskedInput = new(@"\stype\s*=\s*(?:[""']password[""']|""?@)", RegexOptions.Compiled);

    private static readonly Regex Autocomplete = new(@"\sautocomplete\s*=", RegexOptions.Compiled);

    [Fact]
    public void MaskedFieldsDeclareTheirPasswordManagerPosture()
    {
        var violations = UiSource.Files(".razor").SelectMany(file => ViolationsIn(file, SourceTree.ReadAllText(file))).ToList();

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Theory]
    [InlineData("<input type=\"password\" @bind=\"_text\" />", false)]
    [InlineData("<input type=\"password\" autocomplete=\"off\" @bind=\"_text\" />", true)]
    [InlineData("<input type=\"@Kind\" @bind=\"_text\" />", false)]
    [InlineData("<input type=\"@Kind\" autocomplete=\"off\" @bind=\"_text\" />", true)]
    [InlineData("<input type=\"search\" @bind=\"_text\" />", true)]
    [InlineData("<TextField Label=\"@L[\"PIUGame.com Password\"]\" InputType=\"TextType.Secret\" @bind-Value=\"_text\" />", false)]
    [InlineData("<TextField Label=\"@L[\"PIUGame.com Password\"]\" InputType=\"TextType.Secret\" autocomplete=\"current-password\" @bind-Value=\"_text\" />", true)]
    [InlineData("<TextField Label=\"@L[\"Webhook secret\"]\" InputType=\"TextType.Secret\" @bind-Value=\"_text\" />", true)]
    [InlineData("<MudTextField T=\"string\" InputType=\"InputType.Password\"></MudTextField>", false)]
    public void AMaskedFieldThatSaysNothingIsFound(string razor, bool isFine)
    {
        Assert.Equal(isFine, !ViolationsIn("Some.razor", razor).Any());
    }

    private static IEnumerable<string> ViolationsIn(string file, string text)
    {
        foreach (var (tag, line) in UiSource.OpenTags(text, "<MudTextField"))
        {
            if (!tag.Contains("InputType.Password", StringComparison.Ordinal)) continue;
            if (tag.Contains("PasswordManagerHints.", StringComparison.Ordinal)) continue;
            yield return
                $"{file}:{line}: " +
                "a password-type MudTextField says what a password manager should do with it — " +
                "UserAttributes=\"@PasswordManagerHints.PiuGamePassword\" for a real piugame credential " +
                "(its username field takes PiuGameUsername), or \"@PasswordManagerHints.NotALogin\" for a " +
                "masked secret or token that managers must leave alone";
        }

        foreach (var (tag, line) in UiSource.OpenTags(text, "<input"))
            if (MaskedInput.IsMatch(tag) && !Autocomplete.IsMatch(tag))
                yield return $"{file}:{line}: a password-type input says what a password manager should do " +
                             "with it — autocomplete=\"current-password\" for a real piugame credential, or " +
                             "autocomplete=\"off\" for a masked secret or token that managers must leave alone";

        foreach (var (tag, line) in UiSource.OpenTags(text, "<TextField"))
            if (tag.Contains("TextType.Secret", StringComparison.Ordinal) && tag.Contains("password", StringComparison.OrdinalIgnoreCase) && !Autocomplete.IsMatch(tag))
                yield return $"{file}:{line}: a TextField tells password managers to leave its secret alone, and this " +
                             "one is a password — LoginFields asks for a piugame login, and any other password " +
                             "says autocomplete itself";
    }
}
