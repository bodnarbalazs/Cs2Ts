namespace ClosedMissingLeafFixture;

public sealed class ConvertToTsAttribute : System.Attribute { }

[ConvertToTs]
public closed class Operation { }

[ConvertToTs]
public sealed class Completed : Operation { }

public sealed class Unexported : Operation { }

[ConvertToTs]
public abstract class FailedOperation : Operation { }

public sealed class UnexportedIndirect : FailedOperation { }
