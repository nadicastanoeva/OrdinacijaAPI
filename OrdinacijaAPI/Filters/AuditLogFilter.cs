using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using OrdinacijaAPI.Models;
using OrdinacijaAPI.Repositories;

namespace OrdinacijaAPI.Filters
{
    public class AuditLogFilter : IAsyncActionFilter
    {
        private static readonly string[] SensitiveKeys = { "password", "pass", "pwd", "token", "secret" };
        private static readonly string[] SoftDeleteEntities = { "Patients", "Doctors", "Appointments",
            "MedicalRecord", "Notifications", "DoctorWorkingHours", "DoctorReviews" };
        private readonly IAuditLogRepository _audit;
        private readonly ILogger<AuditLogFilter> _logger;

        public AuditLogFilter(IAuditLogRepository audit, ILogger<AuditLogFilter> logger)
        {
            _audit = audit;
            _logger = logger;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var http = context.HttpContext;
            string method = http.Request.Method;
            bool isWrite = HttpMethods.IsPost(method) || HttpMethods.IsPut(method) || HttpMethods.IsDelete(method);

            string? details = isWrite ? BuildDetails(context) : null;

            if (isWrite && (HttpMethods.IsDelete(method) || http.Request.Path.Value!.Contains("/restore", StringComparison.OrdinalIgnoreCase)))
            {
                string? controllerName = (context.ActionDescriptor as ControllerActionDescriptor)?.ControllerName;
                if (controllerName != null && context.RouteData.Values.TryGetValue("id", out var recordId) && recordId != null)
                {
                    string? snapshot = await _audit.GetSnapshotAsync(controllerName, recordId.ToString()!);
                    if (snapshot != null) details = snapshot;
                }
            }

            var executed = await next();

            if (!isWrite) return;
            if (executed.Exception != null && !executed.ExceptionHandled) return;

            int status = http.Response.StatusCode;
            if (executed.Result is ObjectResult objectResult && objectResult.StatusCode.HasValue)
                status = objectResult.StatusCode.Value;
            else if (executed.Result is StatusCodeResult statusResult)
                status = statusResult.StatusCode;
            else if (executed.Result is CreatedAtActionResult createdResult)
                status = createdResult.StatusCode ?? 201;
            else if (executed.Result is NoContentResult)
                status = 204;

            if (status < 200 || status >= 300) return;

            string entity = (context.ActionDescriptor as ControllerActionDescriptor)?.ControllerName ?? "Unknown";
            string endpoint = http.Request.Path + http.Request.QueryString;

            if (entity == "Auth" && endpoint.Contains("/login", StringComparison.OrdinalIgnoreCase)) return;
            if (entity == "AuditLog") return;

            bool anonymousReview = entity == "DoctorReviews" && HttpMethods.IsPost(method) &&
                context.ActionArguments.Values.OfType<DoctorReviewCreateDto>().Any(d => d.IsAnonymous);

            var entry = new AuditLogEntry
            {
                UserId = !anonymousReview && int.TryParse(http.Request.Headers["X-User-Id"], out var uid) ? uid : null,
                Username = anonymousReview ? "anonymous" : (Header(http, "X-User-Name") ?? "anonymous"),
                UserRole = anonymousReview ? null : Header(http, "X-User-Role"),
                Action = ResolveAction(method, entity, endpoint),
                Entity = entity,
                EntityId = ResolveEntityId(context, executed),
                HttpMethod = method,
                Endpoint = endpoint,
                StatusCode = status,
                IpAddress = anonymousReview ? null : http.Connection.RemoteIpAddress?.ToString(),
                Details = anonymousReview ? null : details
            };

            try
            {
                await _audit.AddAsync(entry);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to write audit log for {Method} {Endpoint}", method, endpoint);
            }
        }

        private static string ResolveAction(string method, string entity, string endpoint)
        {
            if (endpoint.Contains("/restore", StringComparison.OrdinalIgnoreCase)) return "RESTORE";
            if (endpoint.Contains("/permanent", StringComparison.OrdinalIgnoreCase)) return "HARD_DELETE";
            if (HttpMethods.IsPost(method)) return "CREATE";
            if (HttpMethods.IsPut(method)) return "UPDATE";
            return SoftDeleteEntities.Contains(entity) ? "SOFT_DELETE" : "DELETE";
        }

        private static string? Header(HttpContext http, string name)
        {
            var v = http.Request.Headers[name].ToString();
            return string.IsNullOrWhiteSpace(v) ? null : Uri.UnescapeDataString(v);
        }

        private static string? ResolveEntityId(ActionExecutingContext ctx, ActionExecutedContext executed)
        {
            if (ctx.RouteData.Values.TryGetValue("id", out var routeId) && routeId != null)
                return routeId.ToString();

            if (executed.Result is CreatedAtActionResult created &&
                created.RouteValues?.TryGetValue("id", out var newId) == true)
                return newId?.ToString();

            foreach (var arg in ctx.ActionArguments.Values)
            {
                var prop = arg?.GetType().GetProperty("Id");
                if (prop?.PropertyType == typeof(int) && prop.GetValue(arg) is int i && i > 0)
                    return i.ToString();
            }

            var q = ctx.HttpContext.Request.Query;
            if (q.TryGetValue("doctorId", out var d)) return "doctorId=" + d;
            return null;
        }

        private static string? BuildDetails(ActionExecutingContext ctx)
        {
            try
            {
                var payload = new Dictionary<string, object?>();
                foreach (var (key, value) in ctx.ActionArguments)
                {
                    if (value == null) continue;
                    if (value is CancellationToken) continue;
                    payload[key] = value;
                }
                if (payload.Count == 0) return null;

                string json = JsonSerializer.Serialize(payload);
                return MaskSensitive(json);
            }
            catch
            {
                return null;
            }
        }

        private static string MaskSensitive(string json)
        {
            foreach (var key in SensitiveKeys)
            {
                json = Regex.Replace(json,
                    "(\"" + key + "\"\\s*:\\s*)\"(?:[^\"\\\\]|\\\\.)*\"",
                    "$1\"***\"", RegexOptions.IgnoreCase);
            }
            return json;
        }
    }
}