namespace CelloManager.Data;

public sealed record DatabaseWorkitem(Func<SpoolDataBase, Task> Worker, Action<Exception> ErrorReporter);