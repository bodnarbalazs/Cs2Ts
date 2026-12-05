namespace ClosedImportFixture;

public sealed class ConvertToTsAttribute : System.Attribute { }

[ConvertToTs]
public sealed class ItemBase
{
    public string LegacyId { get; init; }
}
