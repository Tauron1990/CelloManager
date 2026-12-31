// ReSharper disable All

namespace CelloManager.Core.Tests.Updates;

/// <summary>Finds files of the repository from the output folder of the tests.</summary>
internal static class RepositoryFile
{
    public static string Root
    {
        get
        {
            DirectoryInfo? directory = new(AppContext.BaseDirectory);
            while (!File.Exists(Path.Combine(directory!.FullName, "CelloManager.slnx")))
            {
                directory = directory.Parent;
            }

            return directory.FullName;
        }
    }

    public static string ReadDeployment(string name) => File.ReadAllText(Path.Combine(Root, "scripts", "deployment", name));
}
