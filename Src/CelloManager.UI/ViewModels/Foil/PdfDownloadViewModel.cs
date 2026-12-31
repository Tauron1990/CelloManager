using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Documents;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Flare.Components;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

/// <summary>Saves PDFs of the foils and of open orders. All its buttons are locked while one file is created.</summary>
public sealed partial class PdfDownloadViewModel : ViewModelBase
{
    private readonly IDocumentManager _documentManager;
    private readonly IFlareDownload _download;

    public PdfDownloadViewModel(
        ErrorDispatcher errorDispatcher,
        IDocumentManager documentManager,
        ISpoolManager spoolManager,
        IOrderManager orderManager,
        IFlareDownload download)
        : base(errorDispatcher)
    {
        _documentManager = documentManager;
        _download = download;

        _hasFoilsHelper = spoolManager
                         .Count
                         .ObserveOnUserInterface()
                         .Select(count => count.Value > 0)
                         .ToProperty(this, t => t.HasFoils)
                         .DisposeWith(CompositeDisposable);

        _openOrderCountHelper = orderManager
                               .Orders
                               .ObserveOnUserInterface()
                               .ToCollection()
                               .Select(orders => orders.Count)
                               .ToProperty(this, t => t.OpenOrderCount)
                               .DisposeWith(CompositeDisposable);

        _ = DownloadStockListCommand.DisposeWith(CompositeDisposable);
        _ = DownloadCountListCommand.DisposeWith(CompositeDisposable);
        _ = DownloadOrdersCommand.DisposeWith(CompositeDisposable);
        _ = DownloadOrderCommand.DisposeWith(CompositeDisposable);
    }

    [ObservableAsProperty]
    public partial bool HasFoils { get; }

    [ObservableAsProperty]
    public partial int OpenOrderCount { get; }

    [Reactive]
    public partial bool IsBusy { get; private set; }

    [ReactiveCommand(CanExecute = nameof(CanDownloadFoils))]
    private Task DownloadStockList() => Download(_documentManager.CreateStockList);

    [ReactiveCommand(CanExecute = nameof(CanDownloadFoils))]
    private Task DownloadCountList() => Download(_documentManager.CreateCountList);

    [ReactiveCommand(CanExecute = nameof(CanDownloadOrders))]
    private Task DownloadOrders() => Download(_documentManager.CreateOrders);

    [ReactiveCommand(CanExecute = nameof(IsIdle))]
    private Task DownloadOrder(EntityId orderId) => Download(() => _documentManager.CreateOrder(orderId));

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    private async Task Download(Func<Task<PdfFileResult>> create)
    {
        // A second click can arrive before the buttons are shown as locked.
        if(IsBusy)
        {
            return;
        }

        IsBusy = true;
        try
        {
            switch (await create().ConfigureAwait(true))
            {
                case PdfFile file:
                    await _download.DownloadBytesAsync(file.Name, file.Content, "application/pdf").ConfigureAwait(true);
                    break;
                case ErrorMessage error:
                    ErrorDispatcher.Send(error);
                    break;
            }
        }
        catch (Exception error)
        {
            ErrorDispatcher.Send(error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private IObservable<bool> IsIdle() => this.WhenAnyValue(m => m.IsBusy).Select(isBusy => !isBusy);

    private IObservable<bool> CanDownloadFoils() => IsIdle().CombineLatest(this.WhenAnyValue(m => m.HasFoils), (isIdle, hasFoils) => isIdle && hasFoils);

    private IObservable<bool> CanDownloadOrders() => IsIdle().CombineLatest(this.WhenAnyValue(m => m.OpenOrderCount), (isIdle, count) => isIdle && count > 0);
}
