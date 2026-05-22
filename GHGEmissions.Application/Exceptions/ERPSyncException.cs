namespace GHGEmissions.Application.Exceptions;

/// <summary>
/// Custom exception for ERP sync operations
/// </summary>
public class ERPSyncException : Exception
{
    public string? ErrorCode { get; }
    public object? ErrorDetails { get; }

    public ERPSyncException(string message) : base(message)
    {
    }

    public ERPSyncException(string message, Exception innerException) : base(message, innerException)
    {
    }

    public ERPSyncException(string message, string errorCode) : base(message)
    {
        ErrorCode = errorCode;
    }

    public ERPSyncException(string message, string errorCode, object errorDetails) : base(message)
    {
        ErrorCode = errorCode;
        ErrorDetails = errorDetails;
    }
}

/// <summary>
/// Exception for configuration-related errors
/// </summary>
public class ConfigurationException : ERPSyncException
{
    public ConfigurationException(string message) : base(message, "CONFIG_ERROR")
    {
    }

    public ConfigurationException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

/// <summary>
/// Exception for validation errors
/// </summary>
public class ValidationException : ERPSyncException
{
    public ValidationException(string message) : base(message, "VALIDATION_ERROR")
    {
    }

    public ValidationException(string message, object validationDetails) : base(message, "VALIDATION_ERROR", validationDetails)
    {
    }
}