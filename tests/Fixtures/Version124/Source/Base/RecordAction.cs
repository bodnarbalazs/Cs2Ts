namespace Version124;

[ConvertToTs]
public abstract record RecordAction(string LegacyLabel) : IAction
{
    public abstract ActionKind Type { get; }
    public string Id { get; init; }
}
