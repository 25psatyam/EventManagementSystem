namespace EventManagementSystem.Common
{
    public enum ServiceErrorType
    {
        None = 0,
        Validation = 1,
        NotFound = 2,
        Forbidden = 3,
        Conflict = 4,
        Unauthorized = 5
    }

    /// <summary>
    /// Standard service-layer outcome wrapper separating business errors from HTTP transport concerns.
    /// </summary>
    public class ServiceResult<T>
    {
        public bool Succeeded { get; init; }
        public T? Data { get; init; }
        public string? ErrorMessage { get; init; }
        public ServiceErrorType ErrorType { get; init; }

        public static ServiceResult<T> Ok(T data) => new()
        {
            Succeeded = true,
            Data = data,
            ErrorType = ServiceErrorType.None
        };

        public static ServiceResult<T> Fail(string message, ServiceErrorType errorType = ServiceErrorType.Validation) => new()
        {
            Succeeded = false,
            ErrorMessage = message,
            ErrorType = errorType
        };
    }
}
