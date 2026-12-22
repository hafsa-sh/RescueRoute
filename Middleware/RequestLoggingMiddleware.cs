using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace RescueRoute.Middleware
{
    public class RequestLoggingMiddleware
    {
        private readonly RequestDelegate _next;

        private readonly ILogger<RequestLoggingMiddleware> _logger;

        public RequestLoggingMiddleware(
            RequestDelegate next,
            ILogger<RequestLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var stopwatch = Stopwatch.StartNew();

            var endpoint =
                context.GetEndpoint()?.DisplayName
                ?? "Unknown Endpoint";

            _logger.LogInformation(
                "Request Started: {Method} {Endpoint}",
                context.Request.Method,
                endpoint);

            try
            {
                await _next(context);

                _logger.LogInformation(
                    "Request Completed: {Endpoint} | Status: {StatusCode}",
                    endpoint,
                    context.Response.StatusCode);
            }
            catch
            {
                _logger.LogWarning(
                    "Request Failed: {Endpoint}",
                    endpoint);

                throw;
            }
            finally
            {
                stopwatch.Stop();

                _logger.LogInformation(
                    "Execution Time: {ElapsedMilliseconds} ms",
                    stopwatch.ElapsedMilliseconds);
            }
        }
    }
}
