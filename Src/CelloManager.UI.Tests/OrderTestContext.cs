// ReSharper disable All
using System.Globalization;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using AngleSharp.Dom;
using Bunit;
using ColloManager.Services;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.Documents;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using ColloManager.Services.Logic.Https;
using ColloManager.Services.Logic.Logging;
using ColloManager.Services.Logic.Updates;
using Flare.Extensions;
using Flare.Theme.MaterialDesign3Expressive;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

/// <summary>Shared setup of the order tests with in-memory managers and German number formats.</summary>
public abstract class OrderTestContext : BunitContext
{
    private readonly CultureInfo _previousCulture = CultureInfo.CurrentCulture;
    private readonly FakeSpoolPriceManager _prices = new();
    private readonly FakeStockHistoryManager _stockHistory = new();
    private readonly FakeUpdateManager _updates = new();
    private readonly FakeFeedbackManager _feedback = new();
    private readonly FakeServerLogManager _serverLog = new();
    private readonly FakeHttpsManager _https = new();

    protected OrderTestContext()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddFlare(options => options.DefaultTheme = new MaterialDesign3ExpressiveTheme());
        Services.AddSingleton<ErrorDispatcher>();
        Services.AddSingleton<ISpoolManager>(Spools);
        Services.AddSingleton<ISpoolPriceManager>(_prices);
        Services.AddSingleton<IOrderManager>(Orders);
        Services.AddSingleton<IOrderMailManager>(Mails);
        Services.AddSingleton<IStockHistoryManager>(_stockHistory);
        Services.AddSingleton<IDocumentManager>(Documents);
        Services.AddSingleton<IUpdateManager>(_updates);
        Services.AddSingleton<IFeedbackManager>(_feedback);
        Services.AddSingleton<IServerLogManager>(_serverLog);
        Services.AddSingleton<IHttpsManager>(_https);
        CelloManagerUI.Register(Services);
        Services.AddSingleton<IPageReloader>(new FakePageReloader());
    }

    private protected FakeSpoolManager Spools { get; } = new();

    private protected FakeOrderManager Orders { get; } = new();

    private protected FakeOrderMailManager Mails { get; } = new();

    private protected FakeDocumentManager Documents { get; } = new();

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Spools.Dispose();
        Orders.Dispose();
        Mails.Dispose();
        _prices.Dispose();
        _stockHistory.Dispose();
        _updates.Dispose();
        _feedback.Dispose();
        _serverLog.Dispose();
        _https.Dispose();
        CultureInfo.CurrentCulture = _previousCulture;
    }

    /// <summary>Runs the action and returns the error that it reports.</summary>
    protected async Task<ErrorMessage> ReportedError(Func<Task> action)
    {
        Task<ErrorMessage> reported = Services.GetRequiredService<ErrorDispatcher>().Errors.FirstAsync().ToTask(TestContext.Current.CancellationToken);
        await action();
        return await reported.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
    }

    protected static IElement Button<TComponent>(IRenderedComponent<TComponent> page, string text)
        where TComponent : IComponent
        => Assert.Single(page.FindAll("button"), button => HasText(button, text));

    protected static bool HasText(IElement element, string text) => string.Equals(element.TextContent.Trim(), text, StringComparison.Ordinal);
}
