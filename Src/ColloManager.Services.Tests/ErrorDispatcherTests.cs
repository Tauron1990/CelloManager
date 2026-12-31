// ReSharper disable All

using ColloManager.Services.Logic.Foil.SpoolManager;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ColloManager.Services.Tests;

public sealed class ErrorDispatcherTests
{
    [Fact]
    public async Task Errors_AreDeliveredInOrderWithoutADedicatedThread()
    {
        ErrorDispatcher dispatcher = new(NullLoggerFactory.Instance);
        List<(string Message, bool IsPoolThread)> received = [];
        TaskCompletionSource completed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using IDisposable subscription = dispatcher.Errors.Subscribe(error =>
                                                                     {
                                                                         received.Add((error.Message, Thread.CurrentThread.IsThreadPoolThread));
                                                                         if(received.Count == 3)
                                                                         {
                                                                             completed.SetResult();
                                                                         }
                                                                     });

        dispatcher.Send(new ErrorMessage("Test", "1"));
        dispatcher.Send(new InvalidOperationException("2"));
        dispatcher.Send(new ErrorMessage("Test", "3"));
        await completed.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        // The browser has no other threads: starting one throws PlatformNotSupportedException there.
        Assert.Equal([("1", true), ("2", true), ("3", true)], received);
    }
}
