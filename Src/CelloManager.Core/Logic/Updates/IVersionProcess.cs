namespace CelloManager.Core.Logic.Updates;

public interface IVersionProcess : IDisposable
{
    /// <summary>Completes with the exit code when the program has ended.</summary>
    Task<int> Exit { get; }

    /// <summary>Asks the program for an orderly end if the system does not do so itself; <see cref="Exit" /> completes afterwards.</summary>
    void Stop();

    /// <summary>Ends the program; <see cref="Exit" /> completes afterwards.</summary>
    void Kill();
}
