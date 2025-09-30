namespace Unjai.Contracts.Common;

public sealed class ApiResponse<T>
{
    public bool Success { get; set; }
    public int StatusCode { get; set; }
    public T? Data { get; set; }
    public string Message { get; set; } = string.Empty;
    public long ServerUnixTime => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    public static ApiResponse<T> SuccessResponse(T? data, string message = "")
    {
        return new ApiResponse<T>
        {
            Success = true,
            StatusCode = 200,
            Data = data,
            Message = message
        };
    }

    public static ApiResponse<T> FailResponse(int statusCode, string message)
    {
        return new ApiResponse<T>
        {
            Success = false,
            StatusCode = statusCode,
            Data = default,
            Message = message
        };
    }
}
