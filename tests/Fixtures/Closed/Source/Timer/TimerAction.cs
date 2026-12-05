namespace ClosedFixture;

[ConvertToTs]
public closed record TimerAction : ClosedFixture.TeaseAction
{
    public int TimerId { get; init; }
}
