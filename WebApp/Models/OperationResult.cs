namespace WebApp.Models;

/// <summary>The outcome of a service operation: success, a broken rule with its message, or a missing record.</summary>
public class OperationResult
{
    public bool Succeeded { get; }
    public bool IsNotFound { get; }
    public string? Error { get; }

    protected OperationResult(bool succeeded, bool isNotFound, string? error)
    {
        Succeeded = succeeded;
        IsNotFound = isNotFound;
        Error = error;
    }

    public static OperationResult Success() => new(true, false, null);

    public static OperationResult Fail(string error) => new(false, false, error);

    public static OperationResult NotFound() => new(false, true, null);
}

public class OperationResult<T> : OperationResult
{
    public T? Value { get; }

    private OperationResult(bool succeeded, bool isNotFound, string? error, T? value)
        : base(succeeded, isNotFound, error)
    {
        Value = value;
    }

    public static OperationResult<T> Success(T value) => new(true, false, null, value);

    public static new OperationResult<T> Fail(string error) => new(false, false, error, default);

    public static new OperationResult<T> NotFound() => new(false, true, null, default);
}
