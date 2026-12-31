using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

[RestApi]
public interface IUpdateManagerApi
{
    [Post("/check")]
    Task Check();

    [Post("/install")]
    Task Install();
}
