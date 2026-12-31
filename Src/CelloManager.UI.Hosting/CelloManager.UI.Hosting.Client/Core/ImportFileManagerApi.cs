using System.Reactive;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.ImportFiles;

namespace CelloManager.UI.Hosting.Client.Core;

public sealed class ImportFileManagerApi(IImportFileManagerApi api) : IImportFileManager
{
    public async Task<Maybe<ImportFolderContent>> GetContent(string? path)
    {
        ImportFolderContent? content = await api.GetContent(path).ConfigureAwait(false);
        if(content is null)
        {
            return Unit.Default;
        }

        return content;
    }
}
