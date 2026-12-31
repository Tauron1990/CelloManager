namespace CelloManager.Core.Logic.Updates;

/// <summary>Repeats file operations, because virus scanners open new files for a short time.</summary>
internal static class FileRetry
{
    private const int Attempts = 20;
    private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(250);

    public static void Run(Action action)
        => Run(() =>
               {
                   action();
                   return true;
               });

    public static TResult Run<TResult>(Func<TResult> function)
    {
        int attempt = 1;
        while (true)
        {
            try
            {
                return function();
            }
            catch (Exception exception) when (attempt < Attempts && exception is (IOException or UnauthorizedAccessException))
            {
                attempt++;
                Thread.Sleep(Delay);
            }
        }
    }
}
