using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.Documents;
using ColloManager.Services.Logic.Foil.Orders;
using ColloManager.Services.Logic.Foil.SpoolManager;
using DynamicData;
using Flare.Abstractions;
using Flare.Components;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Foil;

/// <summary>
///     Shows PDFs of the foils and of open orders in a new tab or saves them. All its buttons are locked while one file is
///     created.
/// </summary>
public sealed partial class PdfDownloadViewModel : ViewModelBase
{
    private readonly IDocumentManager _documentManager;
    private readonly IFlareDownload _download;
    private readonly IBrowserFeatures _browser;
    private readonly ISnackbarService _snackbar;

    public PdfDownloadViewModel(
        ErrorDispatcher errorDispatcher,
        IDocumentManager documentManager,
        ISpoolManager spoolManager,
        IOrderManager orderManager,
        IFlareDownload download,
        IBrowserFeatures browser,
        ISnackbarService snackbar)
        : base(errorDispatcher)
    {
        _documentManager = documentManager;
        _download = download;
        _browser = browser;
        _snackbar = snackbar;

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

        DisposeCommands();
    }

    [ObservableAsProperty]
    public partial bool HasFoils { get; }

    [ObservableAsProperty]
    public partial int OpenOrderCount { get; }

    [Reactive]
    public partial bool IsBusy { get; private set; }

    private void DisposeCommands()
    {
        _ = ShowStockListCommand.DisposeWith(CompositeDisposable);
        _ = SaveStockListCommand.DisposeWith(CompositeDisposable);
        _ = ShowCountListCommand.DisposeWith(CompositeDisposable);
        _ = SaveCountListCommand.DisposeWith(CompositeDisposable);
        _ = ShowOrdersCommand.DisposeWith(CompositeDisposable);
        _ = SaveOrdersCommand.DisposeWith(CompositeDisposable);
        _ = ShowOrderCommand.DisposeWith(CompositeDisposable);
        _ = SaveOrderCommand.DisposeWith(CompositeDisposable);
    }

    [ReactiveCommand(CanExecute = nameof(CanDownloadFoils))]
    private Task ShowStockList() => Use(_documentManager.CreateStockList, file => Show(file, "stock-list"));

    [ReactiveCommand(CanExecute = nameof(CanDownloadFoils))]
    private Task SaveStockList() => Use(_documentManager.CreateStockList, Save);

    [ReactiveCommand(CanExecute = nameof(CanDownloadFoils))]
    private Task ShowCountList() => Use(_documentManager.CreateCountList, file => Show(file, "count-list"));

    [ReactiveCommand(CanExecute = nameof(CanDownloadFoils))]
    private Task SaveCountList() => Use(_documentManager.CreateCountList, Save);

    [ReactiveCommand(CanExecute = nameof(CanDownloadOrders))]
    private Task ShowOrders() => Use(_documentManager.CreateOrders, file => Show(file, "orders"));

    [ReactiveCommand(CanExecute = nameof(CanDownloadOrders))]
    private Task SaveOrders() => Use(_documentManager.CreateOrders, Save);

    [ReactiveCommand(CanExecute = nameof(IsIdle))]
    private Task ShowOrder(EntityId orderId) => Use(() => _documentManager.CreateOrder(orderId), file => Show(file, $"order/{orderId}"));

    [ReactiveCommand(CanExecute = nameof(IsIdle))]
    private Task SaveOrder(EntityId orderId) => Use(() => _documentManager.CreateOrder(orderId), Save);

    private Task Save(PdfFile file) => _download.DownloadBytesAsync(file.Name, file.Content, "application/pdf").AsTask();

    // The tab loads the PDF again. It is only opened after the server has created the file without an error.
    private async Task Show(PdfFile file, string path)
    {
        switch (await _browser.OpenTab($"api/document-manager/view/{path}").ConfigureAwait(true))
        {
            case TabResult.Opened:
                break;
            case TabResult.Blocked:
                await Save(file).ConfigureAwait(true);
                _snackbar.Show("Der Browser hat den neuen Tab blockiert. Das PDF wurde stattdessen als Datei gespeichert.", SnackbarSeverity.Info, 15000);
                break;
            default:
                ErrorDispatcher.Send(new ErrorMessage("PDF", "Das PDF ließ sich nicht in einem neuen Tab öffnen. Über den Pfeil neben dem Knopf lässt es sich als Datei speichern."));
                break;
        }
    }

    // CommandHelper awaits the command, so an escaping exception would end in Blazor's unhandled error UI.
    private async Task Use(Func<Task<PdfFileResult>> create, Func<PdfFile, Task> use)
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
                    await use(file).ConfigureAwait(true);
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
