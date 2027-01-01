using System.Collections.Immutable;
using System.Reactive;
using System.Reactive.Linq;
using ColloManager.Services;
using ColloManager.Services.Logic.Mails;
using ReactiveUI.SourceGenerators;

namespace CelloManager.UI.ViewModels.Mails;

/// <summary>The general fields or the fields of each position in the editor.</summary>
public sealed partial class MailFieldListViewModel : ViewModelBase
{
    private readonly int _maxFields;

    public MailFieldListViewModel(string title, ImmutableList<MailField> fields, int maxFields, ErrorDispatcher errorDispatcher)
        : base(errorDispatcher)
    {
        Title = title;
        _maxFields = maxFields;
        Fields = [.. fields.Select(field => MailFieldViewModel.CreateExisting(field, errorDispatcher))];

        _ = AddCommand.DisposeWith(CompositeDisposable);
        _ = RemoveCommand.DisposeWith(CompositeDisposable);
        _ = MoveUpCommand.DisposeWith(CompositeDisposable);
        _ = MoveDownCommand.DisposeWith(CompositeDisposable);
    }

    public string Title { get; }

    [Reactive]
    public partial ImmutableList<MailFieldViewModel> Fields { get; private set; } = [];

    /// <summary>Names the removed fields that the texts still use. Set by the editor, which knows the texts.</summary>
    [Reactive]
    public partial string? Warning { get; set; }

    /// <summary>The labels of the removed fields by their placeholders.</summary>
    public ImmutableSortedDictionary<string, string> Removed { get; private set; } = ImmutableSortedDictionary.Create<string, string>(StringComparer.Ordinal);

    public ImmutableList<MailField> ToFields() => [.. Fields.Select(field => field.ToField())];

    public bool CanMoveUp(MailFieldViewModel field) => Fields.IndexOf(field) > 0;

    public bool CanMoveDown(MailFieldViewModel field) => Fields.IndexOf(field) < Fields.Count - 1;

    /// <summary>Also emits when a field is added, removed or moved.</summary>
    public IObservable<Unit> ChangedInput()
        => Observable.Switch(
            this.WhenAnyValue(m => m.Fields)
                .Select(fields => fields.Select(field => field.ChangedInput()).Merge().StartWith(Unit.Default)));

    /// <summary>Emits when the user leaves the label or the placeholder of a field.</summary>
    public IObservable<Unit> FinishedInput()
        => Observable.Switch(this.WhenAnyValue(m => m.Fields).Select(fields => fields.Select(field => field.FinishInputCommand.Select(_ => Unit.Default)).Merge()));

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if(!disposing)
        {
            return;
        }

        foreach (MailFieldViewModel field in Fields)
        {
            field.Dispose();
        }
    }

    [ReactiveCommand(CanExecute = nameof(CanAdd))]
    private void Add() => Fields = Fields.Add(MailFieldViewModel.CreateNew(ErrorDispatcher));

    [ReactiveCommand]
    private void Remove(MailFieldViewModel field)
    {
        if(field.UsedPlaceholder.Length > 0)
        {
            Removed = Removed.SetItem(field.UsedPlaceholder, field.Label?.Trim() ?? string.Empty);
        }

        Fields = Fields.Remove(field);
        field.Dispose();
    }

    [ReactiveCommand]
    private void MoveUp(MailFieldViewModel field) => Move(field, -1);

    [ReactiveCommand]
    private void MoveDown(MailFieldViewModel field) => Move(field, 1);

    private void Move(MailFieldViewModel field, int offset)
    {
        int index = Fields.IndexOf(field);
        int target = index + offset;
        if(index < 0 || target < 0 || target >= Fields.Count)
        {
            return;
        }

        Fields = Fields.RemoveAt(index).Insert(target, field);
    }

    private IObservable<bool> CanAdd() => this.WhenAnyValue(m => m.Fields).Select(fields => fields.Count < _maxFields);
}
