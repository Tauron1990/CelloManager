// ReSharper disable All

using AngleSharp.Dom;
using Bunit;
using CelloManager.UI.Pages;
using ColloManager.Services.Data;
using DynamicData;
using Flare.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CelloManager.UI.Tests;

/// <summary>Shared setup of the tests for the split buttons of PDFs: the button shows the PDF, its menu saves it.</summary>
public abstract class PdfTestContext : OrderTestContext
{
    protected const string StockList = "Bestandsliste";
    protected const string CountList = "Inventurliste";
    protected const string OrderList = "Bestellungen";
    protected const string AllOrders = "Alle als PDF";
    protected const string OneOrder = "PDF";
    protected const string FoilView = "Bestand als PDF";

    private protected static readonly SpoolData Matt50 = SpoolData.New("50", "Matt", 2, 5);

    private const string SaveItem = "Als Datei speichern";

    protected PdfTestContext()
    {
        Services.AddSingleton<IFlareDownload>(Download);
        Services.AddSingleton<IBrowserFeatures>(Browser);
    }

    private protected FakeDownload Download { get; } = new();

    private protected FakeBrowserFeatures Browser { get; } = new();

    private protected void AddData()
    {
        Spools.Spools.AddOrUpdate(Matt50);
        AddOrder(0);
    }

    private protected PendingOrder AddOrder(int day)
    {
        PendingOrder order = PendingOrder.New([Matt50], spool => spool.NeedAmount) with { Time = new DateTimeOffset(2026, 12, 29, 13, 30, 0, TimeSpan.Zero).AddDays(day) };
        Orders.Pending.AddOrUpdate(order);
        return order;
    }

    protected void AssertSaved(int files)
    {
        Assert.Equal(files, Download.Files.Count);
        Assert.All(
            Download.Files,
            file =>
            {
                Assert.Equal(FakeDocumentManager.File.Name, file.Name);
                Assert.Equal(FakeDocumentManager.File.Content, file.Content);
                Assert.Equal("application/pdf", file.Type);
            });
    }

    /// <summary>Checks both parts of every button on the dashboard.</summary>
    protected static void AssertEnabled(IRenderedComponent<Dashboard> page, params string[] enabled)
    {
        string[] all = [StockList, CountList, OrderList];
        Assert.Equal(enabled, all.Where(text => !Button(page, text).HasAttribute("disabled")));
        Assert.Equal(enabled, all.Where(text => !Arrow(Button(page, text)).HasAttribute("disabled")));
    }

    protected static void AssertLocked<TComponent>(IRenderedComponent<TComponent> page, string text, bool isLocked)
        where TComponent : IComponent
    {
        Assert.Equal(isLocked, Button(page, text).HasAttribute("disabled"));
        Assert.Equal(isLocked, Arrow(Button(page, text)).HasAttribute("disabled"));
    }

    /// <summary>Finds the arrow that opens the menu of the button.</summary>
    protected static IElement Arrow(IElement button)
        => Assert.Single(button.ParentElement!.QuerySelectorAll("button"), other => string.Equals(other.GetAttribute("aria-haspopup"), "menu", StringComparison.Ordinal));

    /// <summary>Opens the menu of the button and returns its only entry.</summary>
    protected static async Task<IElement> OpenMenu<TComponent>(IRenderedComponent<TComponent> page, string text, int index = 0)
        where TComponent : IComponent
    {
        await Arrow(page.FindAll("button").Where(button => HasText(button, text)).ElementAt(index)).ClickAsync();
        IElement item = page.WaitForElement("[role=menuitem]");
        Assert.Equal(SaveItem, item.TextContent.Trim());
        Assert.Single(page.FindAll("[role=menuitem]"));
        return item;
    }

    protected static async Task Save<TComponent>(IRenderedComponent<TComponent> page, string text, int index = 0)
        where TComponent : IComponent
        => await (await OpenMenu(page, text, index)).ClickAsync();

    /// <summary>Shows the PDF or saves it through the menu.</summary>
    protected static Task Use<TComponent>(IRenderedComponent<TComponent> page, string text, bool save)
        where TComponent : IComponent
        => save ? Save(page, text) : Button(page, text).ClickAsync();

    private protected sealed class FakeDownload : IFlareDownload
    {
        public List<(string Name, byte[] Content, string? Type)> Files { get; } = [];

        /// <summary>Lets saving fail, for example because the connection to the browser was lost.</summary>
        public Exception? Error { get; set; }

        public ValueTask DownloadAsync(string filename, string content, string? mimeType = null, bool withBom = false) => throw new NotSupportedException();

        public ValueTask DownloadCsvAsync(string filename, string csv) => throw new NotSupportedException();

        public ValueTask DownloadBytesAsync(string filename, byte[] bytes, string? mimeType = null)
        {
            if(Error is not null)
            {
                return ValueTask.FromException(Error);
            }

            Files.Add((filename, bytes, mimeType));
            return ValueTask.CompletedTask;
        }
    }
}
