using System.Reactive;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.ImportFiles;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Foil;

public sealed class ImportFileManager(ImportFileResolver importFiles, ILogger<ImportFileManager> logger) : IImportFileManager
{
    public Task<Maybe<ImportFolderContent>> GetContent(string? path)
    {
        ImportFolderResult folder = importFiles.ListFolder(path);
        Maybe<ImportFolderContent> result = Unit.Default;
        if(folder.Content is not null)
        {
            result = folder.Content;
        }
        else
        {
            // Not a warning: it would appear in every browser, although a missing import directory is a normal state.
            logger.LogInformation(new EventId(5000, "ImportFolderRejected"), "Import folder is not available: {Reason}", folder.RejectionReason);
        }

        return Task.FromResult(result);
    }
}
