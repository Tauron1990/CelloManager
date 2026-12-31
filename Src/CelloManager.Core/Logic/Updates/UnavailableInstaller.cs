using ColloManager.Services.Logic.Updates;

namespace CelloManager.Core.Logic.Updates;

/// <summary>Used outside of an installation, for example during development.</summary>
public sealed class UnavailableInstaller : IUpdateInstaller
{
    public UpdateResult? LastUpdate => null;

    public Task Prepare(ReleaseInfo release, Action<UpdateStep, int> progress, CancellationToken cancellationToken)
        => throw new UpdateException("CelloManager läuft nicht in einem Programmordner mit Versionen und kann sich deshalb nicht aktualisieren.");
}
