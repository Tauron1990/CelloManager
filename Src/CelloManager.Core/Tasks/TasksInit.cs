using EverTask.Abstractions;

namespace CelloManager.Core.Tasks;

public static class TasksInit
{
    public static async Task DispatchTasks(ITaskDispatcher dispatcher)
    {
        await dispatcher.Dispatch(
                             new CleanUpDatabaseTask(),
                             taskBuilder =>
                                 taskBuilder.Schedule()
                                            .Every(12)
                                            .Months()
                                            .ExceptWeekends()
                                            .OnDay(3)
                                            .OnMisfire(policyBuilder => policyBuilder.FireOnce())
                                            .AtTime(new TimeOnly(6, 0, 0)),
                             taskKey: "Clean-Up-SpoolDatabase")
                        .ConfigureAwait(false);

        await dispatcher.Dispatch(
                             new CleanUpExpiredDataTask(),
                             taskBuilder =>
                                 taskBuilder.Schedule()
                                            .EveryDay()
                                            .AtTime(new TimeOnly(3, 0, 0))
                                            .OnMisfire(policyBuilder => policyBuilder.FireOnce()),
                             taskKey: "Clean-Up-Expired-Data")
                        .ConfigureAwait(false);
    }
}