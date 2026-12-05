using System.Text.Json.Serialization;

namespace ClosedPositionalFixture;

public sealed class ConvertToTsAttribute : System.Attribute { }
public sealed class HtmlElementAttribute : System.Attribute { }

[ConvertToTs]
public closed record Shape(string Label)
{
    [JsonPropertyName("legs-count")]
    public int Legs { get; init; }
}

[ConvertToTs]
public sealed record Circle(
    double Radius,
    [property: JsonPropertyName("display-label")] string? DisplayLabel,
    [property: HtmlElement] object Element,
    string Label,
    int Count) : Shape(Label)
{
    public int Count { get; init; } = Count;
}

[ConvertToTs]
public record PlainShape
{
    [JsonPropertyName("legs-count")]
    public int Legs { get; init; }
}
