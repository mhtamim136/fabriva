using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ExportDocTrackerPlatform.Middleware
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            if (exception is DbUpdateConcurrencyException)
            {
                _logger.LogWarning(exception, "Optimistic concurrency conflict on {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
                httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
                await httpContext.Response.WriteAsJsonAsync(
                    new { message = "This record was modified by another user. Please refresh and try again." },
                    cancellationToken);
                return true;
            }

            if (IsUniqueConstraintViolation(exception))
            {
                _logger.LogWarning(exception, "Unique constraint conflict on {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
                httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
                await httpContext.Response.WriteAsJsonAsync(
                    new { message = "A record with the same unique value already exists." },
                    cancellationToken);
                return true;
            }

            _logger.LogError(exception, "Unhandled exception on {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
            httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await httpContext.Response.WriteAsJsonAsync(
                new { message = "An unexpected error occurred. Please try again later." },
                cancellationToken);
            return true;
        }

        private static bool IsUniqueConstraintViolation(Exception exception)
        {
            if (exception is DbUpdateException dbEx && dbEx.GetBaseException() is SqlException sqlEx)
            {
                return sqlEx.Number == 2601 || sqlEx.Number == 2627;
            }

            return false;
        }
    }
}
