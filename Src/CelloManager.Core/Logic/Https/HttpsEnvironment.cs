using System.Net;

namespace CelloManager.Core.Logic.Https;

/// <param name="Names">Names under which the server may be addressed, beginning with that of the computer.</param>
/// <param name="GetAddresses">Returns the current IP addresses of the computer.</param>
/// <param name="HttpPorts">Ports that are already used for HTTP.</param>
/// <param name="CanRestart">Whether the start script starts the server again.</param>
public sealed record HttpsEnvironment(IReadOnlyList<string> Names, Func<IReadOnlyList<IPAddress>> GetAddresses, IReadOnlyCollection<int> HttpPorts, bool CanRestart);
