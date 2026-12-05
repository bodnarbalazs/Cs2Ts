namespace ClosedFixture;

[ConvertToTs]
public sealed record StartTimerAction : TimerAction, IAction
{
    public override TeaseActionType Type => TeaseActionType.StartTimer;
    public int Milliseconds { get; init; }
}

[ConvertToTs]
public sealed record StopTimerAction : TimerAction
{
    public override TeaseActionType Type => TeaseActionType.StopTimer;
}
