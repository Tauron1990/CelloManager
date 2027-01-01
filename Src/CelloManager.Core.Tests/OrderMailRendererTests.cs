// ReSharper disable All

using System.Globalization;
using CelloManager.Core.Logic.Foil;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using Xunit;

namespace CelloManager.Core.Tests;

public sealed class OrderMailRendererTests
{
    private static readonly OrderMailSettings Settings = OrderMailSettings.Default with { Recipient = "bestellung@example.com" };

    private static readonly PendingOrder Order = PendingOrder.New(
        [
            SpoolData.New("50", "Matt", 0, 3), SpoolData.New("60", "Glanz", 0, 1), SpoolData.New("70", "Matt", 0, 4),
        ],
        spool => spool.NeedAmount) with { Time = new DateTimeOffset(2026, 3, 4, 12, 0, 0, TimeSpan.Zero) };

    [Fact]
    public void DefaultTemplateListsTheFoilsLikeTheCard()
    {
        const string expected = "Guten Tag,\n\nbitte liefern Sie:\n\nGlanz\n  60: 1\n\nMatt\n  70: 4\n  50: 3\n\nMit freundlichen Grüßen";

        Assert.Equal(expected, Mail(Settings).Body);
    }

    [Fact]
    public void EveryVariableIsAvailableIndependentOfTheServerCulture()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        try
        {
            string body = Body("{{ anrede }}|{{ datum }}|{{ gesamt }}|{{ kategorien.size }}|{{ kategorien[1].name }}|{{ kategorien[1].folien[0].menge }}");

            Assert.Equal("Guten Tag,|04.03.2026|8|2|Matt|4", body);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void LinkContainsRecipientSubjectAndEncodedText()
    {
        OrderMail mail = Mail(Settings with { Subject = "Größe & Menge", Salutation = "Grüße & mehr?", Template = "{{ anrede }}\n50%" });

        Assert.Equal("mailto:bestellung@example.com?subject=Gr%C3%B6%C3%9Fe%20%26%20Menge&body=Gr%C3%BC%C3%9Fe%20%26%20mehr%3F%0D%0A50%25", mail.Link);
        Assert.True(mail.IsBodyInLink);
        Assert.Equal(("bestellung@example.com", "Größe & Menge", "Grüße & mehr?\n50%"), (mail.Recipient, mail.Subject, mail.Body));
    }

    [Fact]
    public void RecipientMayBeMissing()
        => Assert.Equal("mailto:?subject=Folienbestellung&body=x", Mail(Settings with { Recipient = "", Template = "x" }).Link);

    [Theory]
    [InlineData(2000, true)]
    [InlineData(2001, false)]
    public void TooLongLinkOmitsTheText(int length, bool isBodyInLink)
    {
        const string withoutBody = "mailto:bestellung@example.com?subject=Folienbestellung";
        string text = new('x', length - withoutBody.Length - "&body=".Length);

        OrderMail mail = Mail(Settings with { Template = text });

        Assert.Equal(isBodyInLink, mail.IsBodyInLink);
        Assert.Equal(isBodyInLink ? $"{withoutBody}&body={text}" : withoutBody, mail.Link);
        Assert.Equal(text, mail.Body);
    }

    [Theory]
    [InlineData("{{ unbekannt }}", "Zeile 1, Spalte 4: Den Platzhalter „unbekannt“ gibt es hier nicht. Möglich sind: anrede, datum, gesamt, kategorien.")]
    [InlineData("{{ for k in kategorien }}{{ k.nmae }}{{ end }}", "Zeile 1, Spalte 31: Den Platzhalter „nmae“ gibt es hier nicht. Möglich sind: name, folien.")]
    public void UnknownPlaceholderIsExplainedWithThePossibleOnes(string template, string message)
        => Assert.Equal(message, Error(template).Message);

    [Theory]
    [InlineData("ok\n{{ for }}", "Zeile 2")]
    [InlineData("ok\n{{ unbekannt }}", "Zeile 2")]
    [InlineData("{{ for k in kategorien }}{{ k.nmae }}{{ end }}", "Zeile 1")]
    [InlineData("{{ include 'datei' }}", "Zeile 1")]
    public void MistakeIsReportedWithItsPosition(string template, string position)
    {
        ErrorMessage error = Error(template);

        Assert.Contains(position, error.Message, StringComparison.Ordinal);
        Assert.Contains("Spalte", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{{ while true }}x{{ end }}")]
    [InlineData("{{ func f(n); if n > 0; f(n - 1); f(n - 1); end; end; f 60 }}")]
    [InlineData("{{ for i in 1..9000 }}{{ 'xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx' }}{{ end }}")]
    public async Task ExcessiveTemplateIsStopped(string template)
    {
        ErrorMessage error = await Task.Run(() => Error(template), TestContext.Current.CancellationToken)
                                       .WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);

        Assert.NotEmpty(error.Message);
    }

    [Fact]
    public void LargeOrderIsRendered()
    {
        PendingOrder large = PendingOrder.New(Enumerable.Range(1, 2000).Select(number => SpoolData.New($"F{number}", "Matt", 0, 1)), spool => spool.NeedAmount);

        OrderMail mail = Assert.IsType<OrderMail>(OrderMailRenderer.Render(Settings, large).Value);

        Assert.Contains("F2000: 1", mail.Body, StringComparison.Ordinal);
        Assert.False(mail.IsBodyInLink);
    }

    private static string Body(string template) => Mail(Settings with { Template = template }).Body;

    private static OrderMail Mail(OrderMailSettings settings) => Assert.IsType<OrderMail>(OrderMailRenderer.Render(settings, Order).Value);

    private static ErrorMessage Error(string template)
        => Assert.IsType<ErrorMessage>(OrderMailRenderer.Render(Settings with { Template = template }, Order).Value);
}
