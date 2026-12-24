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
///         <c>&lt;input type="password"&gt;</c>, and it carries an <c>autocomplete</c> of its own.
///     </para>
/// </summary>
public sealed class PasswordFieldAutofillTests
{
    private static readonly Regex MaskedInput = new(@"\stype\s*=\s*[""']password[""']", RegexOptions.Compiled);

    private static readonly Regex Autocomplete = new(@"\sautocomplete\s*=", RegexOptions.Compiled);

    [Fact]
    public void MaskedFieldsDeclareTheirPasswordManagerPosture()
    {
        var violations = new List<string>();

        foreach (var file in UiSource.Files(".razor"))
        {
            var text = SourceTree.ReadAllText(file);
            foreach (var (tag, line) in UiSource.OpenTags(text, "<MudTextField"))
            {
                if (!tag.Contains("InputType.Password", StringComparison.Ordinal)) continue;
                if (tag.Contains("PasswordManagerHints.", StringComparison.Ordinal)) continue;
                violations.Add(
                    $"{file}:{line}: " +
                    "a password-type MudTextField says what a password manager should do with it — " +
                    "UserAttributes=\"@PasswordManagerHints.PiuGamePassword\" for a real piugame credential " +
                    "(its username field takes PiuGameUsername), or \"@PasswordManagerHints.NotALogin\" for a " +
                    "masked secret or token that managers must leave alone");
            }

            violations.AddRange(UiSource.OpenTags(text, "<input")
                .Where(input => MaskedInput.IsMatch(input.Tag) && !Autocomplete.IsMatch(input.Tag))
                .Select(input => $"{file}:{input.Line}: a password-type input says what a password manager should do " +
                                 "with it — autocomplete=\"current-password\" for a real piugame credential, or " +
                                 "autocomplete=\"off\" for a masked secret or token that managers must leave alone"));
        }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }
}
