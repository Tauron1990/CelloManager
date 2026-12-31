// ReSharper disable All

using CelloManager.Data;
using Xunit;

namespace CelloManager.Core.Tests.Updates;

public sealed class DataFolderTests
{
    // Without the folder .config the data would end up in the program folder. Only the disposable folder is used.
    [Fact]
    public void DataOfANewLinuxUserIsStoredInTheHomeFolder()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "Windows always has the folder");
        using UpdateTestDirectory directory = new();
        string? home = Environment.GetEnvironmentVariable("HOME");
        string? config = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        try
        {
            Environment.SetEnvironmentVariable("HOME", directory.Root);
            Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", null);

            Assert.Equal(Path.Combine(directory.Root, ".config", "Tauron", "CelloManager"), DataOperationManager.DatabaseDic);
        }
        finally
        {
            Environment.SetEnvironmentVariable("HOME", home);
            Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", config);
        }
    }
}
