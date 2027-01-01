namespace CelloManager.Core.Logic.Https;

/// <summary>
///     The folder „Https“ beside the databases with the certificates, their private keys and the settings of the options. Only
///     the user who runs the server and administrators can read it.
/// </summary>
#pragma warning disable CS9113
public sealed class HttpsFiles(string databaseDirectory);
#pragma warning restore CS9113
