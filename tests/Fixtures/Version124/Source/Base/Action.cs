namespace Version124;

[ConvertToTs]
public abstract class Action : IAction
{
    public abstract ActionKind Type { get; }
    public string Id { get; init; }
}
