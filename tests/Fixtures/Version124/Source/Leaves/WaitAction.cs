namespace Version124;

[ConvertToTs]
public sealed record WaitAction : RecordAction, IAction
{
    public override ActionKind Type => ActionKind.Wait;
    public int Milliseconds { get; init; }
}
