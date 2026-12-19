namespace LabSphere.Application.Common;

public sealed class Result<T> where T : class
{
    public bool IsSuccess { get; }

    public T? Value { get; }

    public ErrorCode Error { get; }

    public string Message { get; }

    private Result(
        bool isSuccess,
        T? value,
        ErrorCode error,
        string message)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
        Message = message;
    }

    public static Result<T> Success(
        T value,
        string message = "Operation successful.")
    {
        ArgumentNullException.ThrowIfNull(value);

        return new Result<T>(
            true,
            value,
            ErrorCode.None,
            message);
    }

    public static Result<T> Failure(
        ErrorCode error,
        string message)
    {
        if (error == ErrorCode.None)
        {
            throw new ArgumentException(
                "A failure requires an error code.",
                nameof(error));
        }

        return new Result<T>(
            false,
            null,
            error,
            message);
    }
}