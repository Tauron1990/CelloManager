using System.Reactive;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.ImportFiles;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class ImportFileManagerApi(IImportFileManagerApi api) : IImportFileManager
{
    public Task<Maybe<ImportFolderContent>> GetContent(string? path) => throw new NotImplementedException();
}
