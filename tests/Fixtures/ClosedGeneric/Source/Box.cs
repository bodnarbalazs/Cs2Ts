namespace ClosedGenericFixture;

public sealed class ConvertToTsAttribute : System.Attribute { }

[ConvertToTs]
public closed class Box<T>
{
    public T Value { get; init; }
}

[ConvertToTs]
public sealed class StringBox : Box<string> { }
