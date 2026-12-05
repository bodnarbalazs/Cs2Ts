namespace Version124;

[ConvertToTs]
public sealed record WaitAction(string LegacyLabel) : RecordAction(LegacyLabel), IAction
{
    public override ActionKind Type => ActionKind.Wait;
    public int Milliseconds { get; init; }
}
