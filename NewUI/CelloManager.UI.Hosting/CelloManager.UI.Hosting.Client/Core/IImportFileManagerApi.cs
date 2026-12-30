using ColloManager.Services.Logic.Foil.ImportFiles;
using Observables.RestAPI;

namespace CelloManager.UI.Hosting.Client.Core;

[RestApi]
public interface IImportFileManagerApi
{
    [Get("/content")]
    Task<ImportFolderContent?> GetContent([Query("path")] string? path);
}
