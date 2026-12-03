namespace EventFlow.Api.Services;

public class ServiceResult<T>
{
    public bool Success { get; init; }
    public int StatusCode { get; init; }
    public string? Error { get; init; }
    public T? Data { get; init; }

    public static ServiceResult<T> Ok(T data) => new()
    {
        Success = true,
        StatusCode = StatusCodes.Status200OK,
        Data = data
    };

    public static ServiceResult<T> Created(T data) => new()
    {
        Success = true,
        StatusCode = StatusCodes.Status201Created,
        Data = data
    };

    public static ServiceResult<T> Fail(int statusCode, string error) => new()
    {
        Success = false,
        StatusCode = statusCode,
        Error = error
    };
}
