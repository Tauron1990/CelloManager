using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Logic.Jobs;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Jobs;

/// <summary>One row of the list of the types of finishing.</summary>
public sealed partial class JobFinishingEntryViewModel : ViewModelBase
{
    public JobFinishingEntryViewModel(string text, ErrorDispatcher errorDispatcher)
        : base(errorDispatcher)
    {
        Text = text;
        _errorHelper = this.WhenAnyValue(e => e.Text, e => e.IsDuplicate, GetError)
                           .ToProperty(this, t => t.Error)
                           .DisposeWith(CompositeDisposable);
        _nameHelper = this.WhenAnyValue(e => e.Text)
                          .Select(GetName)
                          .ToProperty(this, t => t.Name, GetName(text))
                          .DisposeWith(CompositeDisposable);
    }

    [Reactive]
    public partial string? Text { get; set; }

    /// <summary>Set by the list, because one row cannot see the others.</summary>
    [Reactive]
    public partial bool IsDuplicate { get; set; }

    [ObservableAsProperty]
    public partial string? Error { get; }

    /// <summary>Names the row in the accessible names of its buttons.</summary>
    [ObservableAsProperty]
    public partial string Name { get; }

    // An empty entry only locks saving.
    private static string? GetError(string? text, bool isDuplicate)
        => JobRules.CheckFinishing(text) ?? (isDuplicate ? "Diesen Eintrag gibt es schon." : null);

    private static string GetName(string? text) => string.IsNullOrWhiteSpace(text) ? "Neuen Eintrag" : text.Trim();
}
