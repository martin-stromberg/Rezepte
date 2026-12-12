using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Rezepte.Web.Extensions;

namespace Rezepte.Web.Middleware;

/// <summary>
/// Logs all incoming HTTP requests, including method, path, query string, status code and duration.
/// </summary>
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="RequestLoggingMiddleware"/> class.
    /// </summary>
    /// <param name="next">The next middleware in the pipeline.</param>
    /// <param name="logger">The logger used for request logging.</param>
    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    /// <summary>
    /// Invokes the middleware to log the current HTTP request.
    /// </summary>
    /// <param name="context">The current HTTP context.</param>
    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var sanitizedPath = LogRedaction.SanitizeRequestPath(context.Request.Path);
        var sanitizedQueryString = LogRedaction.SanitizeQueryString(context.Request.QueryString);

        try
        {
            _logger.LogInformation(
                "Request {Method} {Path}{QueryString} started (host: {Host}, scheme: {Scheme}, pathBase: {PathBase}, contentType: {ContentType}, contentLength: {ContentLength})",
                context.Request.Method,
                sanitizedPath,
                sanitizedQueryString,
                context.Request.Host.Value,
                context.Request.Scheme,
                context.Request.PathBase.Value,
                context.Request.ContentType,
                context.Request.ContentLength);

            await _next(context);
        }
        finally
        {
            stopwatch.Stop();

            _logger.LogInformation(
                "Request {Method} {Path}{QueryString} completed with status {StatusCode} in {ElapsedMs}ms (responseContentType: {ResponseContentType})",
                context.Request.Method,
                sanitizedPath,
                sanitizedQueryString,
                context.Response.StatusCode,
                stopwatch.ElapsedMilliseconds,
                context.Response.ContentType);
        }
    }
}

/// <summary>
/// Extension methods for registering the <see cref="RequestLoggingMiddleware"/>.
/// </summary>
public static class RequestLoggingMiddlewareExtensions
{
    /// <summary>
    /// Adds the <see cref="RequestLoggingMiddleware"/> to the application's request pipeline.
    /// </summary>
    /// <param name="app">The application builder.</param>
    /// <returns>The updated <see cref="IApplicationBuilder"/> for chaining.</returns>
    public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder app)
    {
        return app.UseMiddleware<RequestLoggingMiddleware>();
    }
}
