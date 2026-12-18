namespace CelloManager.UI.Hosting.Services;

public static class SpoolManagerApi
{
    public static void RegisterEndpoints(WebApplication application)
    {
        application.Map(
            "/api/spoolmanager",
            builder =>
            {
            });
    }
}