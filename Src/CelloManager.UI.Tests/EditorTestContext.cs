// ReSharper disable All
using System.Globalization;
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Databases;
using ColloManager.Services.Logic.Feedback;
using ColloManager.Services.Logic.Foil.Documents;
using ColloManager.Services.Logic.Foil.ImportFiles;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Foil.SpoolPriceManager;
using ColloManager.Services.Logic.Foil.StockHistory;
using ColloManager.Services.Logic.Https;
using ColloManager.Services.Logic.Jobs;
using ColloManager.Services.Logic.Logging;
using ColloManager.Services.Logic.Mails;
using ColloManager.Services.Logic.Updates;
using DynamicData;
using Flare.Extensions;
using Flare.Theme.MaterialDesign3Expressive;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using TestContext = Xunit.TestContext;

namespace CelloManager.UI.Tests;

/// <summary>Shared setup of the editor tests with in-memory managers and German number formats.</summary>
public abstract class EditorTestContext : BunitContext
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private readonly CultureInfo _previousCulture = CultureInfo.CurrentCulture;

    // Rendering a table with a hundred rows can take longer than the default of one second while other tests run.
    static EditorTestContext() => DefaultWaitTimeout = Timeout;

    protected EditorTestContext()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddFlare(options => options.DefaultTheme = new MaterialDesign3ExpressiveTheme());
        Services.AddSingleton<ErrorDispatcher>();
        Services.AddSingleton<ISpoolManager>(Spools);
        Services.AddSingleton<ISpoolPriceManager>(Prices);
        Services.AddSingleton<IServerLogManager>(ServerLog);
        Services.AddSingleton<IImportFileManager>(ImportFiles);
        Services.AddSingleton<IOrderManager>(Orders);
        Services.AddSingleton<IOrderMailManager>(Mails);
        Services.AddSingleton<IOrderLevelManager>(Levels);
        Services.AddSingleton<IStockHistoryManager>(StockHistory);
        Services.AddSingleton<IMailTemplateManager>(MailTemplates);
        Services.AddSingleton<IDocumentManager>(new FakeDocumentManager());
        Services.AddSingleton<IUpdateManager>(Updates);
        Services.AddSingleton<IFeedbackManager>(Feedback);
        Services.AddSingleton<IJobManager>(Jobs);
        Services.AddSingleton<IDatabaseCareManager>(Care);
        Services.AddSingleton<IHttpsManager>(Https);
        CelloManagerUI.Register(Services);
        Services.AddSingleton<IPageReloader>(Reloader);
        Services.AddSingleton<IBrowserTimeZone>(new FakeBrowserTimeZone());
        Services.AddSingleton<IBrowserFeatures>(Browser);
    }

    private protected FakeSpoolManager Spools { get; } = new();

    private protected FakeSpoolPriceManager Prices { get; } = new();

    private protected FakeServerLogManager ServerLog { get; } = new();

    private protected FakeImportFileManager ImportFiles { get; } = new();

    private protected FakeOrderManager Orders { get; } = new();

    private protected FakeOrderMailManager Mails { get; } = new();

    private protected FakeOrderLevelManager Levels { get; } = new();

    private protected FakeStockHistoryManager StockHistory { get; } = new();

    private protected FakeMailTemplateManager MailTemplates { get; } = new();

    private protected FakeUpdateManager Updates { get; } = new();

    private protected FakeDatabaseCareManager Care { get; } = new();

    private protected FakeHttpsManager Https { get; } = new();

    private protected FakePageReloader Reloader { get; } = new();

    private protected FakeFeedbackManager Feedback { get; } = new();

    private protected FakeJobManager Jobs { get; } = new();

    private protected FakeBrowserFeatures Browser { get; } = new();

    protected ErrorDispatcher Dispatcher => Services.GetRequiredService<ErrorDispatcher>();

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Spools.Dispose();
        Prices.Dispose();
        ServerLog.Dispose();
        Orders.Dispose();
        Mails.Dispose();
        Levels.Dispose();
        StockHistory.Dispose();
        MailTemplates.Dispose();
        Updates.Dispose();
        Feedback.Dispose();
        Jobs.Dispose();
        Care.Dispose();
        Https.Dispose();
        CultureInfo.CurrentCulture = _previousCulture;
    }

    protected static SpoolData Foil(string name, string category, int amount = 3, int needAmount = 5)
        => SpoolData.New(name, category, amount, needAmount == -1 ? SpoolAmount.NotSet : needAmount);

    protected void AddFoils(params SpoolData[] foils) => Spools.Spools.AddOrUpdate(foils);

    protected static async Task WaitUntil(Func<bool> condition)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(Timeout);
        while (!condition())
        {
            await Task.Delay(10, timeout.Token);
        }
    }

    /// <summary>Waits briefly so that late notifications have arrived, then compares the latest state.</summary>
    protected static async Task AssertCanExecute(IObservable<bool> canExecute, bool expected)
    {
        bool? latest = null;
        using IDisposable subscription = canExecute.Subscribe(value => latest = value);
        await Task.Delay(50, TestContext.Current.CancellationToken);
        Assert.Equal(expected, latest);
    }

    /// <summary>Runs the action and returns the error that it reports.</summary>
    protected async Task<ErrorMessage> ReportedError(Func<Task> action)
    {
        Task<ErrorMessage> reported = Dispatcher.Errors.FirstAsync().ToTask(TestContext.Current.CancellationToken);
        await action();
        return await reported.WaitAsync(Timeout, TestContext.Current.CancellationToken);
    }

    protected static IElement Tab(IRenderedComponent<FoilEditor> page, string label)
        => Assert.Single(page.FindAll("[role=tab]"), tab => string.Equals(tab.TextContent.Trim(), label, StringComparison.Ordinal));

    /// <summary>Finds a button within the area of the tab; both areas stay mounted and have equally named buttons.</summary>
    protected static IElement Button(IRenderedComponent<FoilEditor> page, string tab, string text)
        => Button(Panel(page, tab), text);

    protected static IElement Button(IElement parent, string text)
        => Assert.Single(parent.QuerySelectorAll("button"), button => string.Equals(button.TextContent.Trim(), text, StringComparison.Ordinal));

    /// <summary>Finds the control of the label; a required field may append a marker to the label.</summary>
    protected static IElement Field(IRenderedComponent<FoilEditor> page, string tab, string label)
    {
        IElement element = Assert.Single(
            Panel(page, tab).QuerySelectorAll("label[for]"),
            candidate => string.Equals(candidate.TextContent.Trim().TrimEnd('*').Trim(), label, StringComparison.Ordinal));
        return page.Find($"[id='{element.GetAttribute("for")}']");
    }

    protected static IElement Panel(IRenderedComponent<FoilEditor> page, string tab)
        => page.Find($"[role=tabpanel][aria-labelledby='{Tab(page, tab).Id}']");
}