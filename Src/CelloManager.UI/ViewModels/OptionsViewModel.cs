using ColloManager.Services;
using Microsoft.AspNetCore.Components;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels;

public sealed partial class OptionsViewModel : ViewModelBase
{
    public const string GeneralTab = "general";
    public const string CelloManagerTab = "cellomanager";
    public const string ThemeTab = "theme";
    public const string HttpsTab = "https";
    public const string UpdateTab = "update";
    public const string MessagesTab = "messages";

    private static readonly string[] Tabs = [GeneralTab, CelloManagerTab, ThemeTab, HttpsTab, UpdateTab, MessagesTab];

    private readonly NavigationManager _navigationManager;

    public OptionsViewModel(ErrorDispatcher errorDispatcher, NavigationManager navigationManager)
        : base(errorDispatcher)
    {
        _navigationManager = navigationManager;
        SelectedTab = GeneralTab;
    }

    [Reactive]
    public partial string SelectedTab { get; private set; } 

    /// <summary>Shows the tab named in the address; a missing or unknown name shows the first tab.</summary>
    public void ShowTab(string? tab)
        => SelectedTab = Array.Find(Tabs, key => string.Equals(key, tab, StringComparison.OrdinalIgnoreCase)) ?? GeneralTab;

    /// <summary>Selects a tab and keeps the address in step, without a history entry for every switch.</summary>
    public void SelectTab(string? tab)
    {
        if(string.Equals(tab, SelectedTab, StringComparison.Ordinal)) return;

        ShowTab(tab);
        _navigationManager.NavigateTo($"options/{SelectedTab}", replace: true);
    }
}
