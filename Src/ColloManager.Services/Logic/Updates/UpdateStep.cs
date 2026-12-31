namespace ColloManager.Services.Logic.Updates;

public enum UpdateStep
{
    None = 0,
    Downloading = 1,
    Verifying = 2,
    Extracting = 3,
    Restarting = 4,
}
