using ColloManager.Services;
using ColloManager.Services.Data;
using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Logging;
using DynamicData;
using ReflectionIT.DisposeGenerator.Attributes;

namespace CelloManager.UI;

/// <summary>Collects everything that this browser reports. <see cref="Layout.MainLayout" /> creates it at the start of the application.</summary>
[Disposable]
public sealed partial class ClientMessageLog
{
    private readonly LogBuffer _entries = new();

    [Dispose] private readonly IDisposable _subscription;

    public ClientMessageLog(ErrorDispatcher errorDispatcher) => _subscription = errorDispatcher.Errors.Subscribe(Add);

    public IObservable<IChangeSet<LogEntry, EntityId>> Entries => _entries.Connect();

    private void Add(ErrorMessage error)
        => _entries.Add(new LogEntry(EntityId.CreateNew(), DateTimeOffset.UtcNow, error.Severity, error.Name, error.Message));
}
