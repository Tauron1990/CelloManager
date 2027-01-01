using System.Collections.Immutable;
using System.Reactive;
using System.Reactive.Linq;
using CelloManager.UI.ViewModels.Foil;
using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Jobs;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Jobs;

/// <summary>The input of one part.</summary>
public sealed partial class JobPartEditorViewModel : ViewModelBase
{
    private readonly EntityId _id;
    private readonly DateTimeOffset? _completed;

    public JobPartEditorViewModel(ErrorDispatcher errorDispatcher, JobPart? part)
        : base(errorDispatcher)
    {
        _id = part?.Id ?? EntityId.CreateNew();
        _completed = part?.Completed;
        if(part is not null)
        {
            Label = part.Label;
            Foil = new FoilOption(part.FoilName, part.FoilCategory);
            Sides = part.Sides;
            Width = part.Width;
            Length = part.Length;
            Sheets = part.Sheets;
            Finishing = part.Finishing.Entries;
        }

        ExplainInput();
    }

    [Reactive]
    public partial string Title { get; set; } = string.Empty;

    [Reactive]
    public partial string? Label { get; set; }

    [Reactive]
    public partial FoilOption? Foil { get; set; }

    [Reactive]
    public partial int Sides { get; set; } = 1;

    [Reactive]
    public partial decimal? Width { get; set; }

    [Reactive]
    public partial decimal? Length { get; set; }

    [Reactive]
    public partial int? Sheets { get; set; }

    [Reactive]
    public partial bool IsFoilMissing { get; private set; }

    /// <summary>The selected types of finishing.</summary>
    [Reactive]
    public partial ImmutableList<string> Finishing { get; private set; } = [];

    [Reactive]
    public partial string? FinishingNote { get; private set; }

    [ObservableAsProperty]
    public partial string? LabelError { get; }

    [ObservableAsProperty]
    public partial string? WidthError { get; }

    [ObservableAsProperty]
    public partial string? LengthError { get; }

    [ObservableAsProperty]
    public partial string? SheetsError { get; }

    /// <summary>Completed parts cannot be changed.</summary>
    public bool IsLocked => _completed is not null;

    /// <summary>Sends whenever an input changes.</summary>
    public IObservable<Unit> Changes
        => this.WhenAnyValue(p => p.Label, p => p.Foil, p => p.Sides, p => p.Width, p => p.Length, p => p.Sheets, p => p.Finishing, (_, _, _, _, _, _, _) => Unit.Default);

    // Uses the input itself, because the errors are updated by separate subscriptions.
    public bool IsValid
        => JobRules.CheckLabel(Label) is null
        && Foil is not null
        && Sides is 1 or 2
        && Width is { } width && JobRules.CheckSize(width) is null
        && Length is { } length && JobRules.CheckSize(length) is null
        && Sheets is { } sheets && JobRules.CheckSheets(sheets) is null;

    public void CheckFoil(IReadOnlyCollection<FoilOption>? foils)
        => IsFoilMissing = !IsLocked && Foil is not null && foils is not null && !foils.Contains(Foil);

    /// <summary>Explains the selection; the list is null until it is loaded.</summary>
    public void CheckFinishing(FinishingList? list)
    {
        List<string> notes = [];
        string[] missing = IsLocked || list is null ? [] : [.. Finishing.Where(entry => !list.Entries.Contains(entry))];
        if(missing.Length > 0)
        {
            notes.Add($"Nicht mehr in der Liste: {string.Join(", ", missing)}");
        }

        if(!IsLocked && Finishing.Count >= FinishingList.MaxSelected)
        {
            notes.Add($"Mehr als {FinishingList.MaxSelected} Einträge sind nicht möglich.");
        }

        if(list is { Entries.IsEmpty: true })
        {
            notes.Add("Die Einträge werden in den Optionen angelegt.");
        }

        FinishingNote = notes.Count == 0 ? null : string.Join(" ", notes);
    }

    /// <summary>Takes over a selection and orders it like the list; entries that the list does not have stand behind.</summary>
    public void SelectFinishing(IEnumerable<string> selection, FinishingList? list)
    {
        ImmutableList<string> selected = [.. selection];
        if(IsLocked || selected.Count > FinishingList.MaxSelected || selected.ToHashSet(StringComparer.Ordinal).SetEquals(Finishing))
        {
            return;
        }

        ImmutableList<string> offered = list?.Entries ?? [];
        Finishing = [.. offered.Where(selected.Contains), .. selected.Where(entry => !offered.Contains(entry))];
    }

    public JobPart ToPart()
        => new(
            _id,
            Label,
            Foil?.Name ?? SpoolName.Empty,
            Foil?.Category ?? SpoolCategory.Empty,
            Sides,
            Width.GetValueOrDefault(),
            Length.GetValueOrDefault(),
            Sheets.GetValueOrDefault(),
            _completed)
           {
               Finishing = new FinishingList(Finishing),
           };

    private void ExplainInput()
    {
        _labelErrorHelper = this.WhenAnyValue(p => p.Label)
                                .Select(JobRules.CheckLabel)
                                .ToProperty(this, t => t.LabelError)
                                .DisposeWith(CompositeDisposable);
        _widthErrorHelper = this.WhenAnyValue(p => p.Width)
                                .Select(GetSizeError)
                                .ToProperty(this, t => t.WidthError)
                                .DisposeWith(CompositeDisposable);
        _lengthErrorHelper = this.WhenAnyValue(p => p.Length)
                                 .Select(GetSizeError)
                                 .ToProperty(this, t => t.LengthError)
                                 .DisposeWith(CompositeDisposable);
        _sheetsErrorHelper = this.WhenAnyValue(p => p.Sheets)
                                 .Select(sheets => sheets is { } value ? JobRules.CheckSheets(value) : null)
                                 .ToProperty(this, t => t.SheetsError)
                                 .DisposeWith(CompositeDisposable);
    }

    // An empty required field only locks saving.
    private static string? GetSizeError(decimal? size) => size is { } value ? JobRules.CheckSize(value) : null;
}
