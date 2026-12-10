using System;
using System.Collections.Generic;
using CelloManager.ViewModels.Orders;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive;

namespace CelloManager.Views.Orders;

public partial class SelectDocumentTypeWindow : ReactiveWindow<SelectDocumentTypeViewMiodel>
{
    public SelectDocumentTypeWindow()
    {
        InitializeComponent();

        ViewModel = new SelectDocumentTypeViewMiodel(d => Close(d));

        this.WhenActivated(Init);
    }

    private IEnumerable<IDisposable> Init()
    {
        if (ViewModel is null)
        {
            yield break;
        }

        yield return this.BindCommand(ViewModel, m => m.NewPdfCommand, v => v.NewPdF);
        yield return this.BindCommand(ViewModel, m => m.NewImageCommand, v => v.NewImage);
        yield return this.BindCommand(ViewModel, m => m.NewPrintCommand, v => v.NewPrint);
        yield return this.BindCommand(ViewModel, m => m.NewTextCommand, v => v.NewText);
        yield return this.BindCommand(ViewModel, m => m.NewMailCommand, v => v.NewEmail);
        yield return this.BindCommand(ViewModel, m => m.NewNoneCommand, v => v.Cancel);
    }
}