using System;
using System.Collections.Generic;
using System.Reactive.Linq;
using Avalonia.Controls;
using Avalonia.Data;
using CelloManager.ViewModels;
using CelloManager.Views.Controls;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Primitives.ObservableEvents;
using ReactiveUI.Reactive;

namespace CelloManager.Views;

public partial class MainWindow : ReactiveWindow<MainWindowViewModel>
{
    private readonly AutoSelectTabControl _autoSelectTabControl = new();

    public MainWindow()
    {
        InitializeComponent();

        _autoSelectTabControl.Init(MainContentTabs);
        this.Events().Opened
            .Take(1)
            .Subscribe(WhenOpened);

        this.WhenActivated(Init);

        IEnumerable<IDisposable> Init()
        {
            if (ViewModel is null)
            {
                yield break;
            }

            yield return this.Events().Closing
                             .CombineLatest(ViewModel.WhenAnyValue(m => m.CanClose))
                             .Subscribe(evtData =>
                                        {
                                            if (evtData.First.IsProgrammatic || evtData.Second)
                                            {
                                                return;
                                            }

                                            evtData.First.Cancel = true;
                                            Hide();
                                        });
            
            yield return this.OneWayBind(ViewModel, m => m.Tabs, v => v.MainContentTabs.ItemsSource);
            yield return this.Bind(ViewModel, m => m.CurrentTab, v => v.MainContentTabs.SelectedIndex);

            yield return this.OneWayBind(ViewModel, m => m.EnableEdit, v => v.MainContentGrid.IsEnabled);
            yield return this.OneWayBind(ViewModel, m => m.ErrorSimple, v => v.ErrorDisplay.Content);
            yield return ErrorDisplay.Bind(
                ToolTip.TipProperty,
                ViewModel.WhenAny(m => m.ErrorFull, c => c.Value).Select(e => new BindingValue<object?>(e)));

            yield return this.OneWayBind(ViewModel, m => m.PriceValue, v => v.PriceDisplay.Text);

            yield return this.BindCommand(ViewModel, m => m.ShutDownCommand, v => v.ShutdownApp);
            yield return this.BindCommand(ViewModel, m => m.Edit, v => v.EditSpools);
            yield return this.BindCommand(ViewModel, m => m.Import, v => v.ImportOld);
            yield return this.BindCommand(ViewModel, m => m.Order, v => v.StartOrder);
            yield return this.BindCommand(ViewModel, m => m.Orders, v => v.DisplayOrders);
            yield return this.BindCommand(ViewModel, m => m.PrintAll, v => v.PrintAll);
            yield return this.BindCommand(ViewModel, m => m.Export, v => v.ExportData);
            yield return this.BindCommand(ViewModel, m => m.Options, v => v.OptionsMenu);
        }
    }

    private void WhenOpened(EventArgs e)
    {
        ViewModel?.ShowLoadingDialog(this);
    }
}