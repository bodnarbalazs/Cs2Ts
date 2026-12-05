namespace Version124;

[ConvertToTs]
public sealed record SetTextAction(string? OriginalText) : RecordAction
{
    public override ActionKind Type => ActionKind.SetText;
    public string? Text { get; init; }
}
