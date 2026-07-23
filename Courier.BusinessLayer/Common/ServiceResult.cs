namespace Courier.BusinessLayer.Common
{
    public enum ErrorType
    {
        None = 0,
        Validation,
        Unauthorized,
        NotFound,
        Conflict
    }

    /// <summary>
    /// A lightweight result wrapper so services can communicate success/failure and an
    /// error category without throwing, letting controllers map to the right HTTP status.
    /// </summary>
    public class ServiceResult
    {
        public bool Success { get; protected set; }
        public string? Error { get; protected set; }
        public ErrorType ErrorType { get; protected set; }

        public static ServiceResult Ok() => new() { Success = true };

        public static ServiceResult Fail(string error, ErrorType type = ErrorType.Validation)
            => new() { Success = false, Error = error, ErrorType = type };
    }

    public class ServiceResult<T> : ServiceResult
    {
        public T? Data { get; private set; }

        public static ServiceResult<T> Ok(T data) => new() { Success = true, Data = data };

        public static new ServiceResult<T> Fail(string error, ErrorType type = ErrorType.Validation)
            => new() { Success = false, Error = error, ErrorType = type };
    }
}
