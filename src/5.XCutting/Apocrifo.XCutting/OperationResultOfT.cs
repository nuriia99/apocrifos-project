namespace Apocrifo.XCutting;

public sealed class OperationResult<T> : OperationResult
{
    private OperationResult(T? value)
        : base(true, null)
    {
        Value = value;
    }

    private OperationResult(OperationError error)
        : base(false, error)
    {
        Value = default;
    }

    public T? Value { get; }

    public static OperationResult<T> Success(T value)
    {
        return new OperationResult<T>(value);
    }

    public static new OperationResult<T> Failure(OperationError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new OperationResult<T>(error);
    }

    public static new OperationResult<T> Failure(string code, string message)
    {
        return new OperationResult<T>(new OperationError(code, message));
    }
}
