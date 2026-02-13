namespace GHGEmissions.Core.DTOs;

/// <summary>
/// Standardized API response format for all endpoints
/// Provides consistent structure for success and error responses
/// </summary>
/// <typeparam name="T">Type of data being returned</typeparam>
public class ApiResponseDto<T>
{
    /// <summary>
    /// Indicates whether the request was successful
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Human-readable message describing the result
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// The actual data payload (null for error responses)
    /// </summary>
    public T? Data { get; set; }

    /// <summary>
    /// List of error messages (empty for success responses)
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// Timestamp when the response was generated (UTC)
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// API version (for future versioning support)
    /// </summary>
    public string Version { get; set; } = "1.0";

    /// <summary>
    /// Creates a successful response with data
    /// </summary>
    /// <param name="data">The data to return</param>
    /// <param name="message">Success message (default: "Thành công")</param>
    /// <returns>ApiResponseDto with success status</returns>
    public static ApiResponseDto<T> SuccessResponse(T data, string message = "Thành công")
    {
        return new ApiResponseDto<T>
        {
            Success = true,
            Message = message,
            Data = data,
            Timestamp = DateTime.UtcNow,
            Version = "1.0"
        };
    }

    /// <summary>
    /// Creates an error response with error messages
    /// </summary>
    /// <param name="message">Error message</param>
    /// <param name="errors">List of detailed error messages (optional)</param>
    /// <returns>ApiResponseDto with error status</returns>
    public static ApiResponseDto<T> ErrorResponse(string message, List<string>? errors = null)
    {
        return new ApiResponseDto<T>
        {
            Success = false,
            Message = message,
            Errors = errors ?? new List<string>(),
            Timestamp = DateTime.UtcNow,
            Version = "1.0"
        };
    }
}
