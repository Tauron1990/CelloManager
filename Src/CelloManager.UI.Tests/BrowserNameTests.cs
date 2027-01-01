// ReSharper disable All

using CelloManager.UI.ViewModels.Feedback;
using ColloManager.Services.Logic.Feedback;
using Xunit;

namespace CelloManager.UI.Tests;

public sealed class BrowserNameTests
{
    private const string Chromium = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/143.0.0.0 Safari/537.36";

    [Theory]
    [InlineData(Chromium, "Chrome 143 unter Windows")]
    [InlineData($"{Chromium} Edg/142.0.0.0", "Edge 142 unter Windows")]
    [InlineData($"{Chromium} OPR/120.0.0.0", "Opera 120 unter Windows")]
    [InlineData("Mozilla/5.0 (X11; Linux x86_64; rv:146.0) Gecko/20100101 Firefox/146.0", "Firefox 146 unter Linux")]
    [InlineData("Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/143.0.0.0 Mobile Safari/537.36", "Chrome 143 unter Android")]
    [InlineData("Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.1 Safari/605.1.15", "Safari 18 unter macOS")]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 18_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.1 Mobile/15E148 Safari/604.1", "Safari 18 unter iOS")]
    [InlineData("", "Unbekannter Browser")]
    [InlineData("Eigenbau", "Eigenbau")]
    public void BrowserAndSystemAreRecognized(string userAgent, string expected) => Assert.Equal(expected, BrowserName.Describe(userAgent));

    [Fact]
    public void UnknownBrowserStaysWithinTheLimit() => Assert.Equal(FeedbackRules.MaxDetailLength, BrowserName.Describe(new string('x', 5000)).Length);
}
