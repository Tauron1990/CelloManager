using System.Reactive.Linq;
using ColloManager.Services.Logic.Foil.ImportFiles;
using Flare.Icons;

namespace CelloManager.UI.Components.Foil;

public partial class ImportFileBrowser
{
    // The view model outlives the page, so every visit has to look for new files.
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender).ConfigureAwait(true);
        if(firstRender && ViewModel is not null)
        {
            await ViewModel.RefreshCommand.Execute();
        }
    }

    private static FlareIcon GetIcon(ImportEntryKind kind)
        => kind switch
        {
            ImportEntryKind.Folder => FlareIcons.Folder,
            ImportEntryKind.LegacyDatabase => FlareIcons.Table,
            _ => FlareIcons.Description,
        };
}
