using System.Reactive;
using ColloManager.Services;
using ColloManager.Services.Logic.Foil.ImportFiles;
using Microsoft.Extensions.Logging;

namespace CelloManager.Core.Logic.Foil;

public sealed class ImportFileManager(ImportFileResolver importFiles, ILogger<ImportFileManager> logger) : IImportFileManager
{
    public Task<Maybe<ImportFolderContent>> GetContent(string? path) => throw new NotImplementedException();
}
