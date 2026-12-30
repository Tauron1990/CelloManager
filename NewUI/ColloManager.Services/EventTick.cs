namespace ColloManager.Services;

public sealed record EventTick(TimeSpan TimerTime, DateTimeOffset TimeOnTick);