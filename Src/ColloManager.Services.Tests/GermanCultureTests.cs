// ReSharper disable All

using System.Globalization;
using ColloManager.Services;
using ColloManager.Services.Data;
using Xunit;

namespace ColloManager.Services.Tests;

public sealed class GermanCultureTests
{
    public static TheoryData<string> Cultures => ["de-DE", "en-US", "fr-FR", "de-CH", "sv-SE", "tr-TR", ""];

    [Theory]
    [MemberData(nameof(Cultures))]
    public void FoilsAreSortedByTheirGermanNumberInEveryCulture(string culture)
        => RunIn(
            culture,
            () => Assert.Equal(
                ["100", "63,5 matt", "32", "12,75", "7,5"],
                Names("7,5", "100", "12,75", "63,5 matt", "32").Order(ReadySpoolSorter.NameSorter).Select(name => name.Value)));

    [Theory]
    [MemberData(nameof(Cultures))]
    public void NamesAndCategoriesAreSortedInGermanInEveryCulture(string culture)
        => RunIn(
            culture,
            () =>
            {
                string[] expected = ["Ilse", "irma", "matt", "Matt", "Ölig", "Orange", "Zebra"];

                // Names with further digits have no recognizable width and are sorted as text.
                Assert.Equal(
                    expected.Select(text => $"1 {text} 234"),
                    Names([.. new[] { "Zebra", "Matt", "Orange", "irma", "Ölig", "matt", "Ilse" }.Select(text => $"1 {text} 234")]).Order(ReadySpoolSorter.NameSorter).Select(name => name.Value));
                Assert.Equal(
                    expected,
                    new[] { "Zebra", "Matt", "Orange", "irma", "Ölig", "matt", "Ilse" }.Select(SpoolCategory.From).Order(ReadySpoolSorter.CategorySorter).Select(category => category.Value));
            });

    [Fact]
    public void GermanBecomesTheCultureOfAllThreads()
    {
        CultureInfo? defaultCulture = CultureInfo.DefaultThreadCurrentCulture;
        CultureInfo? defaultUICulture = CultureInfo.DefaultThreadCurrentUICulture;
        try
        {
            RunIn(
                "en-US",
                () =>
                {
                    GermanCulture.UseEverywhere();

                    Assert.Equal("1.234,50 15.01.2027 14:30", Format());
                    Assert.Equal("de-DE", CultureInfo.CurrentUICulture.Name);
                });

            // A thread without the context of the caller, like one of the server or of a timer.
            string? other = null;
            Thread thread = new(() => other = Format());
            thread.UnsafeStart();
            thread.Join();
            Assert.Equal("1.234,50 15.01.2027 14:30", other);
        }
        finally
        {
            CultureInfo.DefaultThreadCurrentCulture = defaultCulture;
            CultureInfo.DefaultThreadCurrentUICulture = defaultUICulture;
        }
    }

    private static string Format() => $"{1234.5:N2} {new DateTime(2027, 1, 15, 14, 30, 0):g}";

    private static IEnumerable<SpoolName> Names(params string[] names) => names.Select(SpoolName.From);

    private static void RunIn(string culture, Action action)
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        CultureInfo previousUI = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            action();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
            CultureInfo.CurrentUICulture = previousUI;
        }
    }
}
