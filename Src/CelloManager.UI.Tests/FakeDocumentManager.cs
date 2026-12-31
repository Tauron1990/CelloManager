// ReSharper disable All

using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Documents;

namespace CelloManager.UI.Tests;

/// <summary>Answers every request with the same result and records it.</summary>
internal sealed class FakeDocumentManager : IDocumentManager
{
    public static PdfFile File { get; } = new("Datei-2026-12-31.pdf", [37, 80, 68, 70, 255]);

    public PdfFileResult Result { get; set; } = File;

    /// <summary>Lets every request fail like an unreachable server.</summary>
    public Exception? RequestError { get; set; }

    /// <summary>Keeps requests open until the test finishes them.</summary>
    public TaskCompletionSource? Gate { get; set; }

    /// <summary>The names of the called methods, for a single order with its id.</summary>
    public List<string> Requested { get; } = [];

    public Task<PdfFileResult> CreateStockList() => Answer(nameof(CreateStockList));

    public Task<PdfFileResult> CreateCountList() => Answer(nameof(CreateCountList));

    public Task<PdfFileResult> CreateOrder(EntityId orderId) => Answer($"{nameof(CreateOrder)} {orderId}");

    public Task<PdfFileResult> CreateOrders() => Answer(nameof(CreateOrders));

    private async Task<PdfFileResult> Answer(string request)
    {
        Requested.Add(request);
        if(Gate is not null)
        {
            await Gate.Task;
        }

        return RequestError is not null ? throw RequestError : Result;
    }
}
