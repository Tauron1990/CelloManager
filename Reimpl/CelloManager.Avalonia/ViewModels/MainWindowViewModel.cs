using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CelloManager.Core.Data;
using CelloManager.Core.Logic;
using CelloManager.Core.Printing;
using CelloManager.ViewModels.Editing;
using CelloManager.ViewModels.Importing;
using CelloManager.ViewModels.Orders;
using CelloManager.ViewModels.SpoolDisplay;
using CelloManager.Views;
using DynamicData;
using DynamicData.Alias;
using DynamicData.Binding;
using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Primitives.Extensions;
using ReactiveUI.Reactive;
using ReactiveUI.SourceGenerators;
using ThingLing.Controls;
using LoadingDialog = CelloManager.Views.Controls.LoadingDialog;

namespace CelloManager.ViewModels;

public sealed partial class MainWindowViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly ObservableAsPropertyHelper<string> _errorFull;
    private readonly ErrorDispatcher _errors;
    private readonly ILogger<MainWindowViewModel> _logger;
    private readonly StartUpTask _startUpTask;
    private readonly OrdinaryErrorDialogCoordinator _errorDialogCoordinator;
    private readonly ObservableAsPropertyHelper<string> _errorSimple;
    private readonly IServiceScope _modelScope;

    private readonly ObservableAsPropertyHelper<string> _priceValue;

    private readonly SpoolManager _spoolManager;
    private readonly CompositeDisposable _subscriptions = new();
    private readonly SourceList<ViewModelBase> _tabs = new();

    public MainWindowProvider WindowProvider { get; }
    
    public MainWindowViewModel(ErrorDispatcher errors, ILogger<MainWindowViewModel> logger, MainWindowProvider mainWindowProvider, IServiceScopeFactory scopeFactory, StartUpTask startUpTask)
    {
        _modelScope = scopeFactory.CreateScope();
        _errors = errors;
        _logger = logger;
        _startUpTask = startUpTask;
        WindowProvider = mainWindowProvider;
        _errorDialogCoordinator = new(exception => MessageBox.ShowAsync(WindowProvider.MainWindow, exception.Message, "Fehler", MessageBoxButton.Ok));

        _ = errors.FatalError.ContinueWith(
            _ => _errorDialogCoordinator.Stop(),
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
        
        EnableEdit = false;
        
        SpoolPriceManager priceManager = _modelScope.ServiceProvider.GetRequiredService<SpoolPriceManager>();
        _spoolManager = _modelScope.ServiceProvider.GetRequiredService<SpoolManager>();
        Dispatcher dispatcher = Dispatcher.UIThread;

        IObservable<string> temp = priceManager.CompledPrice
                                               .Select(p => (double)p)
                                               .StartWith(0)
                                                #pragma warning disable MA0076
                                               .Select(p => p > 0 ? $"{p:N} Euro" : "")
                                                #pragma warning restore MA0076
                                               .ObserveOn(RxSchedulers.MainThreadScheduler)
                                               .OnErrorRetry<string, Exception>(errors.Send);
        
        _priceValue = temp.ToProperty(this, m => m.PriceValue);

        IObservable<IReadOnlyCollection<ViewModelBase>> currentTabs = _tabs.Connect().QueryWhenChanged().Publish().RefCount();
        OrderManager orderManager = _modelScope.ServiceProvider.GetRequiredService<OrderManager>();

        SetCommands(errors, scopeFactory, orderManager, dispatcher, currentTabs);

        _errorFull = errors.Errors
                           .Select(e => e.ToString())
                           .ObserveOn(RxSchedulers.MainThreadScheduler)
                           .ToProperty(this, m => m.ErrorFull)
                           .DisposeWith(_subscriptions);

        _errorSimple = errors.Errors
                             .Select(e => e.Message)
                             .ObserveOn(RxSchedulers.MainThreadScheduler)
                             .ToProperty(this, m => m.ErrorSimple)
                             .DisposeWith(_subscriptions);

        _tabs.Connect()
             .Select(t => TabViewModel.Create(t, _tabs))
             .DisposeMany()
             .ObserveOn(RxSchedulers.MainThreadScheduler)
             .Bind(Tabs)
             .DurableSubscribe(_errors)
             .DisposeWith(_subscriptions);

        _tabs.Add(_modelScope.ServiceProvider.GetRequiredService<SpoolDisplayViewModel>());

        ConfigureErrorDialogHandling(errors, dispatcher);
    }

    [MemberNotNull(nameof(Options), nameof(Edit), nameof(Import), nameof(Order), nameof(Orders), nameof(PrintAll), nameof(Export))]
    private void SetCommands(ErrorDispatcher errors, IServiceScopeFactory scopeFactory, OrderManager orderManager, Dispatcher dispatcher, IObservable<IReadOnlyCollection<ViewModelBase>> currentTabs)
    {
        Options = ReactiveCommand.CreateFromTask(async () => { await MessageBox.ShowAsync("Noch nicht implementiert").ConfigureAwait(true); });
        
        Export = ReactiveCommand.CreateFromTask(ExportToJson, _spoolManager.Count.Select(i => i != 0).ObserveOn(RxSchedulers.MainThreadScheduler));

        PrintAll = ReactiveCommand.CreateFromTask(
            async () =>
            {
                try
                {
                    using IServiceScope scope = scopeFactory.CreateScope();
                    await PrintBuilder.PrintPendingOrder(orderManager.GetAll(), dispatcher, scope.ServiceProvider, end: null).ConfigureAwait(false);
                }
                catch (Exception e)
                {
                    _logger.LogError(new EventId(5000, "PrintAllFailed"), e, "Printing the inventory failed before the print workflow handled the error");
                    errors.Send(e);
                }
            });

        Edit = ReactiveCommand.Create
                               (
                                   () => _tabs.Add(_modelScope.ServiceProvider.GetRequiredService<EditTabViewModel>()),
                                   ContainsViewModel<EditTabViewModel>(currentTabs)
                               )
                              .DisposeWith(_subscriptions);

        Orders = ReactiveCommand.Create(
                                     DisplayTab<OrderDisplayViewModel>,
                                     ContainsViewModel<OrderDisplayViewModel>(currentTabs))
                                .DisposeWith(_subscriptions);

        Import = ReactiveCommand.Create(
            () => _tabs.Add(_modelScope.ServiceProvider.GetRequiredService<ImportViewModel>()),
            ContainsViewModel<ImportViewModel>(currentTabs)).DisposeWith(_subscriptions);

        Order = ReactiveCommand.CreateFromObservable(
                                    () => Observable.Return(orderManager.PlaceOrder())
                                                    .Where(isPlaced => isPlaced)
                                                    .SelectMany(_ => Orders.Execute()),
                                    orderManager.CanOrder.ObserveOn(RxSchedulers.MainThreadScheduler))
                               .DisposeWith(_subscriptions);
    }

    private void ConfigureErrorDialogHandling(ErrorDispatcher errors, Dispatcher dispatcher)
    {
        _subscriptions.Add(errors.Errors.SelectMany(
                                       ex => dispatcher.InvokeAsync(
                                           async () =>
                                           {
                                               await _errorDialogCoordinator.DisplayAsync(ex).ConfigureAwait(true);
                                               return Unit.Default;
                                           }))
                                  .DurableSubscribe(_errors));
    }

    [Reactive]
    public partial bool CanClose { get; private set; }
    
    public string ErrorSimple => _errorSimple.Value;

    public string ErrorFull => _errorFull.Value;

    internal Task StopOrdinaryErrorDialogsAsync() => _errorDialogCoordinator.StopAndWaitAsync();

    [Reactive]
    public partial int CurrentTab { get; set; }

    [UsedImplicitly] 
    public string PriceValue => _priceValue.Value;

    [Reactive]
    public partial bool EnableEdit { get; private set; }
    
    public IObservableCollection<TabViewModel> Tabs { get; } = new ObservableCollectionExtended<TabViewModel>();

    [ReactiveCommand]
    private void ShutDown()
    {
        CanClose = true;
        WindowProvider.MainWindow.Close();
    }
    
    public ReactiveCommand<Unit, Unit> Options { get; private set; }

    public ReactiveCommand<Unit, Unit> Edit { get; private set; }

    public ReactiveCommand<Unit, Unit> Import { get; private set; }

    public ReactiveCommand<Unit, Unit> Order { get; private set; }

    public ReactiveCommand<Unit, Unit> Orders { get; private set; }

    public ReactiveCommand<Unit, Unit> PrintAll { get; private set; }

    public ReactiveCommand<Unit, Unit> Export { get; private set; }

    #pragma warning disable S3168 //Called from Window EventHandler
    public async void ShowLoadingDialog(MainWindow mainWindow)
        #pragma warning restore S3168
    {
        try
        {
            await LoadingDialog.ShowLoadingDialogAsync(mainWindow, _startUpTask).ConfigureAwait(false);
            EnableEdit = true;
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error showing loading dialog");
        }
    }
    
    public ValueTask DisposeAsync()
    {
        _priceValue.Dispose();
        _subscriptions.Dispose();
        _tabs.Clear();
        _tabs.Dispose();
        _modelScope.Dispose();

        return ValueTask.CompletedTask;
    }

    public void DisplayTab<TTab>()
        where TTab : ViewModelBase
    {
        int index = -1;

        for (var i = 0; i < _tabs.Count; i++)
        {
            if (_tabs.Items[i] is not TTab)
            {
                continue;
            }

            index = i;
            break;
        }

        if (index == -1)
        {
            _tabs.Add(_modelScope.ServiceProvider.GetRequiredService<TTab>());
        }
        else
        {
            CurrentTab = index;
        }
    }

    private async Task ExportToJson()
    {
        try
        {
            IStorageFile? file = await WindowProvider
                                      .StorageProvider
                                      .SaveFilePickerAsync(
                                           new FilePickerSaveOptions
                                           {
                                               Title = "Daten Exportieren",
                                               SuggestedFileName = "Spulen.json",
                                               DefaultExtension = "json",
                                               FileTypeChoices =
                                               [
                                                   new FilePickerFileType("Json Daten")
                                                   {
                                                       Patterns = ["json"],
                                                   },
                                               ],
                                           })
                                      .ConfigureAwait(false);

            if (file is null)
            {
                return;
            }

            Exception? error = await _spoolManager.ExportToJson(file).ConfigureAwait(false);

            if (error is null)
            {
                return;
            }

            _errors.Send(error);
        }
        catch (Exception e)
        {
            _logger.LogError(new EventId(5001, "ExportCommandFailed"), e, "Inventory export command failed");
            _errors.Send(e);
        }
    }

    private static IObservable<bool> ContainsViewModel<TModel>(IObservable<IReadOnlyCollection<ViewModelBase>> query)
        => query.Select(l => l.All(vm => vm.GetType() != typeof(TModel))).ObserveOn(RxSchedulers.MainThreadScheduler);
}