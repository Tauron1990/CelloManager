using Avalonia.Controls;
using Avalonia.Controls.Templates;
using CelloManager.ViewModels;
using ReactiveUI.Binding.Reactive;

namespace CelloManager;

public class ViewTemplateLocator : IDataTemplate
{
    public Control Build(object? data)
    {
        return ViewLocator.GetCurrent().ResolveView(data) as Control
            ?? new ContentControl { Content = "Keine ansicht gefunden"};
    }

    public bool Match(object? data) => data is ViewModelBase;
}