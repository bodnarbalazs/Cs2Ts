namespace ClosedFixture;

[ConvertToTs]
public closed class Operation
{
    public abstract string Type { get; }
}

[ConvertToTs]
public sealed class Completed : Operation
{
    public override string Type => "completed";
}

[ConvertToTs]
public abstract class FailedOperation : Operation
{
    public string? Reason { get; init; }
}

[ConvertToTs]
public sealed class Rejected : FailedOperation
{
    public override string Type => "rejected";
}
