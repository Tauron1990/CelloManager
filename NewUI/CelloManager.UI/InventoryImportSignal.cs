using System.Reactive;
using System.Reactive.Subjects;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.UI;

/// <summary>Tells the views without a live stream that an import may have changed the stored data.</summary>
[Disposable]
public sealed partial class InventoryImportSignal
{
    [Dispose] private readonly Subject<Unit> _imports = new();

    public IObservable<Unit> Imports => _imports;

    public void Send() => _imports.OnNext(Unit.Default);
}
