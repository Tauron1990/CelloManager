namespace CelloManager.UI.Pages;

public partial class Emails
{
    protected override void OnInitialized()
    {
        ViewModel?.Reset();
        base.OnInitialized();
    }
}
