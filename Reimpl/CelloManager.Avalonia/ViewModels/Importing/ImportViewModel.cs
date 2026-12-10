using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Concurrency;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using Avalonia.Platform.Storage;
using CelloManager.Core.Logic;
using CelloManager.Views;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive;
using ReactiveUI.SourceGenerators;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.ViewModels.Importing;

[Disposable]
public sealed partial class ImportViewModel : ViewModelBase, ITabInfoProvider
{
    private readonly SpoolManager _manager;
    private readonly IStorageProvider _storageProvider;
    
    [Dispose] private readonly CompositeDisposable _disposable = new();

    public ImportViewModel(SpoolManager manager, MainWindowProvider provider)
    {
        _storageProvider = provider.StorageProvider;
        _manager = manager;

        _errorHelper = ImportCommand.Select(e => e?.Message).ToProperty(this, m => m.Error, scheduler: RxSchedulers.MainThreadScheduler).DisposeWith(_disposable);
        _canCloseHelper = ImportCommand.IsExecuting.Select(e => !e).ToProperty(this, m => m.CanClose, scheduler: RxSchedulers.MainThreadScheduler).DisposeWith(_disposable);
        _isRunningHelper = ImportCommand.IsExecuting.ToProperty(this, m => m.IsRunning, scheduler: RxSchedulers.MainThreadScheduler).DisposeWith(_disposable);
    }

    [ObservableAsProperty]
    public partial bool IsRunning { get; }

    [ObservableAsProperty]
    public partial string? Error { get; }

    public string Title => "Importieren";

    [ObservableAsProperty]
    public partial bool CanClose { get; }

    [ReactiveCommand]
    private IObservable<Exception?> Import(string? path)
        => Observable.Return(path)
                     .SelectMany<string?, IStorageFile?>(
                          async p =>
                          {
                              if (!string.IsNullOrWhiteSpace(p))
                              {
                                  IStorageFile? provided = await _storageProvider
                                                                .TryGetFileFromPathAsync(p)
                                                                .ConfigureAwait(false);
                                  if (provided is not null)
                                  {
                                      return provided;
                                  }
                              }

                              IStorageFolder? folder = await _storageProvider
                                                            .TryGetFolderFromPathAsync(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments))
                                                            .ConfigureAwait(false);

                              IReadOnlyList<IStorageFile> list = await _storageProvider
                                                                      .OpenFilePickerAsync(new FilePickerOpenOptions { SuggestedStartLocation = folder })
                                                                      .ConfigureAwait(false);

                              #pragma warning disable CA1826
                              return list.FirstOrDefault();
                              #pragma warning restore CA1826
                          })
                     .Where(sel => sel is not null)
                     .ObserveOn(Scheduler.Default)
                     .SelectMany(s => s!.Name.EndsWith(".json", StringComparison.Ordinal)
                                     ? _manager.ImportFromJson(s)
                                     : _manager.ImportFromLegacy(s));
}