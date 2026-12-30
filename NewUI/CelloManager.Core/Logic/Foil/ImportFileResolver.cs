namespace CelloManager.Core.Logic.Foil;

/// <summary>Restricts import paths supplied by clients to a list of permitted directories.</summary>
public sealed class ImportFileResolver
{
    /// <param name="allowedDirectories">Permitted directories; <see cref="DefaultDirectory" /> is used when none is given.</param>
    public ImportFileResolver(IEnumerable<string?>? allowedDirectories = null)
    {
        string[] configured = [.. (allowedDirectories ?? []).Where(d => !string.IsNullOrWhiteSpace(d)).Select(d => Normalize(d!))];
        AllowedDirectories = configured.Length > 0 ? configured : GetDefaultDirectories();
    }

    public IReadOnlyList<string> AllowedDirectories { get; }

    /// <summary>The import directory below the user's documents, or null when the account has no documents directory.</summary>
    public static string? DefaultDirectory
    {
        get
        {
            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            return string.IsNullOrEmpty(documents) ? null : Path.Combine(documents, "CelloManager", "Import");
        }
    }

    /// <summary>
    ///     Resolves an absolute path, or searches a relative path in all permitted directories in their configured order.
    /// </summary>
    public ImportFileResult Resolve(string input, string extension)
    {
        try
        {
            string path = input.Trim();
            if(!string.Equals(Path.GetExtension(path), extension, StringComparison.OrdinalIgnoreCase))
            {
                return Reject("unexpected file extension");
            }

            return Search(path);
        }
        catch (Exception e) when (e is ArgumentException or IOException or NotSupportedException or UnauthorizedAccessException)
        {
            return Reject($"path could not be evaluated ({e.GetType().Name})");
        }
    }

    /// <summary>Lists a folder below the permitted directories, or these directories themselves if the path is null.</summary>
    public ImportFolderResult ListFolder(string? path) => throw new NotImplementedException();

    private ImportFileResult Search(string path)
    {
        var reason = "outside of the permitted directories";

        foreach (string directory in AllowedDirectories)
        {
            // Purely lexical: the file system must not be touched before the path is known to be permitted,
            // because probing a UNC path already connects to the remote host.
            string fullPath = Path.GetFullPath(path, directory);
            if(!IsBelow(fullPath, directory))
            {
                continue;
            }

            if(ContainsLink(fullPath, directory))
            {
                reason = "path contains a link";
                continue;
            }

            if(File.Exists(fullPath))
            {
                return new ImportFileResult(fullPath, null);
            }

            reason = "file is missing";
        }

        return Reject(reason);
    }

    private static bool IsBelow(string fullPath, string directory)
    {
        string prefix = Path.EndsInDirectorySeparator(directory) ? directory : directory + Path.DirectorySeparatorChar;
        StringComparison comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return fullPath.StartsWith(prefix, comparison);
    }

    // Walks from the permitted directory downwards, so that no link is followed before it has been checked.
    // LinkTarget is used instead of the ReparsePoint attribute, which OneDrive placeholders may carry as well.
    private static bool ContainsLink(string fullPath, string directory)
    {
        string current = directory;
        foreach (string segment in Path.GetRelativePath(directory, fullPath).Split(Path.DirectorySeparatorChar))
        {
            current = Path.Combine(current, segment);
            if(new FileInfo(current).LinkTarget is not null)
            {
                return true;
            }
        }

        return false;
    }

    private static string Normalize(string directory)
    {
        string expanded = Environment.ExpandEnvironmentVariables(directory.Trim());
        return Path.IsPathFullyQualified(expanded)
            ? Path.TrimEndingDirectorySeparator(Path.GetFullPath(expanded))
            : throw new ArgumentException($"The import directory '{directory}' must be an absolute path.", nameof(directory));
    }

    private static string[] GetDefaultDirectories() => DefaultDirectory is { } directory ? [Path.GetFullPath(directory)] : [];

    private static ImportFileResult Reject(string reason) => new(null, reason);
}