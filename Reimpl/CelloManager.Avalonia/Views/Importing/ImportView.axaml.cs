using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reactive.Linq;
using CelloManager.Core.Comp;
using CelloManager.ViewModels.Importing;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive;

namespace CelloManager.Views.Importing;

public sealed partial class ImportView : ReactiveUserControl<ImportViewModel>
{
    [RequiresUnreferencedCode("Database (EF Core)")]
    public ImportView()
    {
        InitializeComponent();

        this.WhenActivated(Init);
    }

    [RequiresUnreferencedCode("Database (EF Core)")]
    private IEnumerable<IDisposable> Init()
    {
        if (ViewModel is null)
        {
            yield break;
        }

        yield return this.OneWayBind(ViewModel, m => m.IsRunning, v => v.ProgressBarControl.IsVisible);
        yield return this.OneWayBind(ViewModel, m => m.Error, v => v.ErrorText.Text);

        yield return this.BindCommand(ViewModel, m => m.ImportCommand, v => v.ImportDefault, Observable.Return(CoreDatabase.DefaultPath()));
        yield return this.BindCommand(ViewModel, m => m.ImportCommand, v => v.ImportFrom, Observable.Return((string)null!));
    }
}