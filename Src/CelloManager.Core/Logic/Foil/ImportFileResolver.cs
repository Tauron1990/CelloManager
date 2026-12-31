using ColloManager.Services.Logic.Foil.ImportFiles;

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

    private static StringComparison PathComparison => OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>The import directory below the user's documents, or null when the account has no documents directory.</summary>
    public static string? DefaultDirectory
    {
        get
        {
            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments, Environment.SpecialFolderOption.DoNotVerify);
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
    /// <remarks>Permitted directories are listed even if they do not exist, so that the user learns where to put files.</remarks>
    public ImportFolderResult ListFolder(string? path)
    {
        if(path is null)
        {
            return new ImportFolderResult(new ImportFolderContent(null, null, [.. AllowedDirectories.Select(CreateRoot)]), null);
        }

        try
        {
            // Unlike files, folders are not searched, so relative paths have no meaning.
            return Path.IsPathFullyQualified(path)
                ? OpenFolder(Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)))
                : RejectFolder("path is not absolute");
        }
        catch (Exception e) when (e is ArgumentException or IOException or NotSupportedException or UnauthorizedAccessException)
        {
            return RejectFolder($"folder could not be read ({e.GetType().Name})");
        }
    }

    // The order matters: the file system must not be touched before the path is known to be permitted, see Search.
    private ImportFolderResult OpenFolder(string fullPath)
    {
        var reason = "outside of the permitted directories";

        foreach (string directory in AllowedDirectories)
        {
            bool isRoot = string.Equals(fullPath, directory, PathComparison);
            if(!isRoot && !IsBelow(fullPath, directory))
            {
                continue;
            }

            if(!isRoot && ContainsLink(fullPath, directory))
            {
                reason = "path contains a link";
                continue;
            }

            if(Directory.Exists(fullPath))
            {
                return new ImportFolderResult(new ImportFolderContent(fullPath, isRoot ? null : Path.GetDirectoryName(fullPath), ListEntries(fullPath)), null);
            }

            reason = "folder is missing";
        }

        return RejectFolder(reason);
    }

    private static ImportFileEntry[] ListEntries(string folder)
        => [.. new DirectoryInfo(folder).EnumerateFileSystemInfos("*", new EnumerationOptions { IgnoreInaccessible = true }).Select(CreateEntry).OfType<ImportFileEntry>()];

    // Returns null for entries that cannot be imported or opened.
    private static ImportFileEntry? CreateEntry(FileSystemInfo info)
    {
        ImportEntryKind? kind = info is DirectoryInfo
            ? ImportEntryKind.Folder
            : info.Extension.ToUpperInvariant() switch
            {
                ".JSON" => ImportEntryKind.Json,
                ".DB" => ImportEntryKind.LegacyDatabase,
                _ => null,
            };
        if(kind is null || info.LinkTarget is not null)
        {
            return null;
        }

        return info is FileInfo file
            ? new ImportFileEntry(file.FullName, file.Name, kind.Value, file.Length, new DateTimeOffset(file.LastWriteTimeUtc))
            : new ImportFileEntry(info.FullName, info.Name, kind.Value, 0, null);
    }

    private static ImportFileEntry CreateRoot(string directory) => new(directory, directory, ImportEntryKind.Folder, 0, null);

    private static ImportFolderResult RejectFolder(string reason) => new(null, reason);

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
        return fullPath.StartsWith(prefix, PathComparison);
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