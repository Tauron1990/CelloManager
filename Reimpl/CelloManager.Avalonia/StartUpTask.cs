using System;
using System.Threading.Tasks;

namespace CelloManager;

public sealed class StartUpTask
{
    public Task HostStartUpTask { get; set; } = Task.CompletedTask;
    
    public Func<Exception, Task>? StartupFailureHandler { get; set; }
}