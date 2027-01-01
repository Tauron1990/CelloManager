using EverTask.Abstractions;

namespace CelloManager.Core.Tasks;

public static class TasksInit
{
    public static async Task DispatchTasks(ITaskDispatcher dispatcher)
    {
        await dispatcher.Dispatch(
                             new CleanUpExpiredDataTask(),
                             taskBuilder =>
                                 taskBuilder.Schedule()
                                            .InTimeZone(GetTimeZone())
                                            .EveryDay()
                                            .AtTime(new TimeOnly(3, 0, 0))
                                            .OnMisfire(policyBuilder => policyBuilder.FireOnce()),
                             taskKey: "Clean-Up-Expired-Data")
                        .ConfigureAwait(false);
    }

    // EverTask stores the id. Linux can have a local time zone without a known one, which could not be loaded again.
    private static TimeZoneInfo GetTimeZone()
        => TimeZoneInfo.TryFindSystemTimeZoneById(TimeZoneInfo.Local.Id, out TimeZoneInfo? local) ? local : TimeZoneInfo.Utc;
}