namespace Version124;

[ConvertToTs]
public sealed class ShowImageAction : Action
{
    public override ActionKind Type => ActionKind.ShowImage;
    public string? ImageUrl { get; init; }
}
