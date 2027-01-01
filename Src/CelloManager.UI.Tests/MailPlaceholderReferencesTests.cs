// ReSharper disable All

using CelloManager.UI.ViewModels.Mails;
using Xunit;

namespace CelloManager.UI.Tests;

public sealed class MailPlaceholderReferencesTests
{
    private static readonly Dictionary<string, string> None = [];
    private static readonly Dictionary<string, string> Renames = new() { ["ort"] = "stadt", ["menge"] = "anzahl" };

    [Theory]
    [InlineData("{{ ort }} {{ort}} {{- ort -}}", "{{ stadt }} {{stadt}} {{- stadt -}}")]
    [InlineData("ort {{ ort }} ort }} ort", "ort {{ stadt }} ort }} ort")]
    [InlineData("{{ orte }} {{ mein_ort }} {{ $ort }} {{ Ort }}", "{{ orte }} {{ mein_ort }} {{ $ort }} {{ Ort }}")]
    [InlineData("{{ if ort != \"\" }}{{ ort | string.upcase }}{{ end }}", "{{ if stadt != \"\" }}{{ stadt | string.upcase }}{{ end }}")]
    [InlineData("{{ if ort == \"ort }} \\\" ort\" }}{{ ort }}", "{{ if stadt == \"ort }} \\\" ort\" }}{{ stadt }}")]
    [InlineData("{{ 'ort' + ort + `ort` }}", "{{ 'ort' + stadt + `ort` }}")]
    [InlineData("{{ # ort\n ort }}{{ ## ort ## ort }}{{ # ort }}{{ ort }}", "{{ # ort\n stadt }}{{ ## ort ## stadt }}{{ # ort }}{{ stadt }}")]
    [InlineData("{%{ {{ ort }} }%}{{ ort }}", "{%{ {{ ort }} }%}{{ stadt }}")]
    [InlineData("{{ p.ort }}{{ 1..ort }}", "{{ p.ort }}{{ 1..stadt }}")]
    [InlineData("{{ menge }}\r\n{{ ort }}", "{{ anzahl }}\r\n{{ stadt }}")]
    [InlineData("{{ ort", "{{ stadt")]
    [InlineData("{{ \"ort", "{{ \"ort")]
    [InlineData("", "")]
    public void PlaceholderIsRenamedOnlyWhereItIsUsed(string text, string expected)
        => Assert.Equal(expected, MailPlaceholderReferences.Rename(text, Renames, None));

    [Theory]
    [InlineData("{{ for p in positionsliste }}{{ p.menge }} {{ p?.menge }}{{ end }}", "{{ for p in positionsliste }}{{ p.anzahl }} {{ p?.anzahl }}{{ end }}")]
    [InlineData("{{ positionsliste[0].menge }}{{ positionsliste.first.menge }}", "{{ positionsliste[0].anzahl }}{{ positionsliste.first.anzahl }}")]
    [InlineData("{{ menge }}", "{{ menge }}")]
    [InlineData("{{ positionsliste.menge }}{{ string.menge }}", "{{ positionsliste.menge }}{{ string.menge }}")]
    public void FieldOfAPositionIsRenamedAsMember(string text, string expected)
        => Assert.Equal(expected, MailPlaceholderReferences.Rename(text, None, Renames));

    [Fact]
    public void ExchangedPlaceholdersAreRenamedTogether()
        => Assert.Equal("{{ b }} {{ a }}", MailPlaceholderReferences.Rename("{{ a }} {{ b }}", new Dictionary<string, string> { ["a"] = "b", ["b"] = "a" }, None));
}
