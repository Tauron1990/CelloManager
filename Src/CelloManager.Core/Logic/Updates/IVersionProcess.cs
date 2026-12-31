namespace CelloManager.Core.Logic.Updates;

public interface IVersionProcess : IDisposable
{
    /// <summary>Completes with the exit code when the program has ended.</summary>
    Task<int> Exit { get; }

    /// <summary>Ends the program; <see cref="Exit" /> completes afterwards.</summary>
    void Kill();
}
