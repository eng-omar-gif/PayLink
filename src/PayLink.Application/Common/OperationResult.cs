namespace PayLink.Application.Common;

public sealed record OperationResult<T>(bool Succeeded, T? Value, string? ErrorCode, string? Error)
{
    public static OperationResult<T> Success(T value) => new(true, value, null, null);
    public static OperationResult<T> Failure(string code, string error) => new(false, default, code, error);
}
