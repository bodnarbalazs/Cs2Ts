namespace ClosedFixture;

[ConvertToTs]
public closed record TeaseAction : IAction
{
    public string Id { get; init; }
    public abstract TeaseActionType Type { get; }

    [ConvertToTs]
    public sealed record ShowImageAction : TeaseAction
    {
        public override TeaseActionType Type => TeaseActionType.ShowImage;
        public string? ImageUrl { get; init; }
    }
}
