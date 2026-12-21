using System.Diagnostics.CodeAnalysis;

namespace MinXEnterpriseCommunications.Application;

public enum ErrorType
{
    Validation,
    NotFound,
    Conflict
}

public sealed class Result<T> where T : notnull
{
    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error), nameof(ErrorType))]
    public bool IsSuccess => Error == null;

    public T? Value { get; }
    public string? Error { get; }
    public ErrorType? ErrorType { get; }

    private Result(T value)
    {
        Value = value;
    }

    private Result(string error, ErrorType errorType)
    {
        Error = error;
        ErrorType = errorType;
    }

    public static Result<T> Success(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new Result<T>(value);
    }

    public static Result<T> Failure(string error, ErrorType errorType = Application.ErrorType.Validation)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        return new Result<T>(error, errorType);
    }
}
