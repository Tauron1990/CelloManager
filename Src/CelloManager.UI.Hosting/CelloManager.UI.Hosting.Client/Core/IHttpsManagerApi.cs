using ColloManager.Services.Logic.Https;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

[RestApi]
public interface IHttpsManagerApi
{
    [Put("/turn-on")]
    Task TurnOn([Body] HttpsInput input);

    [Put("/turn-off")]
    Task TurnOff();

    [Put("/allow-http/{isAllowed}")]
    Task SetAllowHttp(bool isAllowed);

    [Post("/create-root-certificate")]
    Task CreateRootCertificate();
}
