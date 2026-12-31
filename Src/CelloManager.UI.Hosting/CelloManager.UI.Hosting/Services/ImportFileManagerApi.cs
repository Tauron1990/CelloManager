using ColloManager.Services;
using ColloManager.Services.Logic.Foil.ImportFiles;
using Microsoft.AspNetCore.Mvc;

namespace CelloManager.UI.Hosting.Services;

public static class ImportFileManagerApi
{
    public static void RegisterEndpoints(WebApplication application)
    {
        application.Map(
            "/api/import-file-manager",
            app =>
            {
                app.UseRouting();
                app.UseEndpoints(api => api.MapGet("/content", GetContent));
            });
    }

    private static async Task<ImportFolderContent?> GetContent([FromServices] IImportFileManager manager, [FromQuery] string? path)
    {
        Maybe<ImportFolderContent> result = await manager.GetContent(path).ConfigureAwait(false);
        return result is ImportFolderContent content ? content : null;
    }
}
