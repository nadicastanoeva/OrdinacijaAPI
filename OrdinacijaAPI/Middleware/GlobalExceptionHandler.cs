using FirebirdSql.Data.FirebirdClient;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace OrdinacijaAPI.Middleware
{
    public sealed class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;
        private readonly IHostEnvironment _environment;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IHostEnvironment environment)
        {
            _logger = logger;
            _environment = environment;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
            {
                return true;
            }

            var (status, title, message) = Map(exception);
            var traceId = httpContext.TraceIdentifier;

            if (status >= 500)
            {
                _logger.LogError(exception, "Unhandled exception. TraceId={TraceId} Path={Path}", traceId, httpContext.Request.Path);
            }
            else
            {
                _logger.LogWarning("Request failed with {Status}: {Message}. TraceId={TraceId} Path={Path}",
                    status, exception.Message, traceId, httpContext.Request.Path);
            }

            var problem = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = message,
                Instance = httpContext.Request.Path
            };
            problem.Extensions["message"] = message; 
            problem.Extensions["traceId"] = traceId;

            if (_environment.IsDevelopment())
            {
                problem.Extensions["exception"] = exception.GetType().Name;
                problem.Extensions["debugDetail"] = exception.Message;
            }

            httpContext.Response.StatusCode = status;
            await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
            return true;
        }

        private static (int Status, string Title, string Message) Map(Exception ex) => ex switch
        {
            FbException fb when IsConnectionProblem(fb) =>
                (StatusCodes.Status503ServiceUnavailable, "Database unavailable",
                 "The database is temporarily unavailable. Please try again in a moment."),
            FbException =>
                (StatusCodes.Status500InternalServerError, "Database error",
                 "A database error occurred while processing your request."),
            BadHttpRequestException =>
                (StatusCodes.Status400BadRequest, "Bad request", "The request could not be understood."),
            ArgumentException or FormatException =>
                (StatusCodes.Status400BadRequest, "Invalid data", "One or more values in the request are invalid."),
            KeyNotFoundException =>
                (StatusCodes.Status404NotFound, "Not found", "The requested resource was not found."),
            UnauthorizedAccessException =>
                (StatusCodes.Status403Forbidden, "Forbidden", "You are not allowed to perform this action."),
            TimeoutException or TaskCanceledException =>
                (StatusCodes.Status504GatewayTimeout, "Timeout", "The operation took too long. Please try again."),
            InvalidOperationException =>
                (StatusCodes.Status409Conflict, "Invalid operation", "The operation cannot be performed in the current state."),
            _ =>
                (StatusCodes.Status500InternalServerError, "Unexpected error",
                 "An unexpected error occurred. Please try again later.")
        };

        private static bool IsConnectionProblem(FbException ex)
        {
            int[] codes = { 335544721, 335544344, 335544375, 335544722 };
            return ex.ErrorCode != 0 && codes.Contains(ex.ErrorCode)
                   || ex.InnerException is System.Net.Sockets.SocketException
                   || ex.Message.Contains("network", StringComparison.OrdinalIgnoreCase);
        }
    }
}