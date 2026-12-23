namespace ExportDocTrackerPlatform.BLL.Services
{
    public static class ServiceStatusCodes
    {
        public const int Ok = 200;
        public const int Created = 201;
        public const int BadRequest = 400;
        public const int Unauthorized = 401;
        public const int Forbidden = 403;
        public const int NotFound = 404;
        public const int Conflict = 409;
        public const int Locked = 423;
        public const int ServiceUnavailable = 503;
    }

    public class ServiceResult<T>
    {
        public int StatusCode { get; init; }
        public T? Data { get; init; }
        public string? Message { get; init; }
        public bool IsSuccess => StatusCode >= 200 && StatusCode < 300;

        public static ServiceResult<T> Success(T data, int statusCode = ServiceStatusCodes.Ok, string? message = null) =>
            new() { StatusCode = statusCode, Data = data, Message = message };

        public static ServiceResult<T> Fail(int statusCode, string message) =>
            new() { StatusCode = statusCode, Message = message };
    }
}
