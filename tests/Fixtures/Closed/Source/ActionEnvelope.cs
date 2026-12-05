namespace ClosedFixture;

[ConvertToTs]
public record ActionEnvelope
{
    public TeaseAction? Action { get; init; }
}
