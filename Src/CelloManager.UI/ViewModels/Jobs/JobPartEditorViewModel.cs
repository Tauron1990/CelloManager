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
        => this.WhenAnyValue(p => p.Label, p => p.Foil, p => p.Sides, p => p.Width, p => p.Length, p => p.Sheets, (_, _, _, _, _, _) => Unit.Default);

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
            _completed);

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
