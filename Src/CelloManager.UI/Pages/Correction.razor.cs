namespace CelloManager.UI.Pages;

public partial class Correction
{
    protected override void OnInitialized()
    {
        ViewModel?.Start();
        base.OnInitialized();
    }
}
