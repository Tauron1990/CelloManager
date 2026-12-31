namespace CelloManager.Core.Logic.Updates;

public interface IServerRestart
{
    /// <summary>Ends the server in an orderly way, so that the start script starts the active version.</summary>
    void Restart();
}
