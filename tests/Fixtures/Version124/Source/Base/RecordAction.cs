namespace Version124;

[ConvertToTs]
public abstract record RecordAction : IAction
{
    public abstract ActionKind Type { get; }
    public string Id { get; init; }
}
