namespace ColloManager.Services.Logic.Https;

/// <summary>A certificate that expires soon and is not renewed by itself.</summary>
/// <param name="Date">End of the validity in UTC.</param>
/// <param name="IsExpired">Whether this time has passed.</param>
/// <param name="IsRoot">Whether it is the root certificate; otherwise that of the server.</param>
public sealed record HttpsExpiry(DateTimeOffset Date, bool IsExpired, bool IsRoot);
