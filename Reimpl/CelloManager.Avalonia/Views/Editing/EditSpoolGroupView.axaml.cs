using System;
using System.Collections.Generic;
using CelloManager.ViewModels.Editing;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive;

namespace CelloManager.Views.Editing;

public partial class EditSpoolGroupView : ReactiveUserControl<EditSpoolGroupViewModel>
{
    public EditSpoolGroupView()
    {
        InitializeComponent();

        this.WhenActivated(Init);
    }

    private IEnumerable<IDisposable> Init()
    {
        if (ViewModel is null)
        {
            yield break;
        }

        yield return this.OneWayBindUnsafe(ViewModel, m => m.Spools, v => v.SpoolDataGrid.ItemsSource);
        yield return this.BindUnsafe(ViewModel, m => m.Selected, v => v.SpoolDataGrid.SelectedItem);

        yield return this.Bind(ViewModel, m => m.Price, v => v.PriceQm.Text);
        yield return this.Bind(ViewModel, m => m.Lenght, v => v.LenghtM.Text);

        yield return this.BindCommand(ViewModel, m => m.DeleteAllImplCommand, v => v.DeleteAllButton);
    }
}