using ColloManager.Services.Logic.Foil.SpoolManager;
using ColloManager.Services.Logic.Updates;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class UpdateManagerApi(IEventApi events, IUpdateManagerApi api) : IUpdateManager
{
    public IObservable<UpdateStatus> Status => throw new NotImplementedException();

    public Task Check() => throw new NotImplementedException();

    public Task<ErrorMessage?> Install() => throw new NotImplementedException();
}
