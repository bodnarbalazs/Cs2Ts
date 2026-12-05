namespace ClosedImportFixture;

[ConvertToTs]
public closed class Item
{
    public ItemBase Shared { get; init; }
}

[ConvertToTs]
public closed class LocalItem { }

[ConvertToTs]
public sealed class LocalEntry : LocalItem { }

[ConvertToTs]
public sealed class LocalItemBase { }
