namespace Apocrifo.XCutting;

public class OperationResult
{
    protected OperationResult(bool isSuccess, OperationError? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public OperationError? Error { get; }

    public static OperationResult Success()
    {
        return new OperationResult(true, null);
    }

    public static OperationResult Failure(OperationError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new OperationResult(false, error);
    }

    public static OperationResult Failure(string code, string message)
    {
        return new OperationResult(false, new OperationError(code, message));
    }
}
