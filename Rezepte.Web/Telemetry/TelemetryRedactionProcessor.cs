using System.Diagnostics;
using OpenTelemetry;
using Rezepte.Web.Extensions;

namespace Rezepte.Web.Telemetry;

/// <summary>
/// Removes secrets and personal data from spans before they are exported and drops health-probe spans.
/// </summary>
/// <remarks>
/// The built-in ASP.NET Core server span records <c>url.path</c> and <c>url.query</c> verbatim,
/// which would export share tokens and sensitive query parameters. The same redaction as for
/// request logging is applied. Must be registered before the exporter.
/// </remarks>
public sealed class TelemetryRedactionProcessor : BaseProcessor<Activity>
{
    private const string UrlPathTag = "url.path";
    private const string UrlQueryTag = "url.query";
    private const string UrlFullTag = "url.full";
    private const string HttpRouteTag = "http.route";

    // Client IP addresses and user agents are personal data and not needed for operations.
    private static readonly string[] PersonalDataTags = ["client.address", "client.port", "network.peer.address", "network.peer.port", "user_agent.original"];

    /// <inheritdoc />
    public override void OnEnd(Activity data)
    {
        if (data.GetTagItem(HttpRouteTag) is HealthCheckExtensions.LivePath or HealthCheckExtensions.ReadyPath)
        {
            data.ActivityTraceFlags &= ~ActivityTraceFlags.Recorded;
            return;
        }

        foreach (var tag in PersonalDataTags)
        {
            if (data.GetTagItem(tag) is not null)
            {
                data.SetTag(tag, null);
            }
        }

        if (data.GetTagItem(UrlPathTag) is string path)
        {
            data.SetTag(UrlPathTag, path.StartsWith('/')
                ? LogRedaction.SanitizeRequestPath(new PathString(path))
                : LogRedaction.EscapeControlCharacters(LogRedaction.RedactText(path)));
        }

        if (data.GetTagItem(UrlQueryTag) is string query && query.Length > 0)
        {
            var sanitized = LogRedaction.SanitizeQueryString(new QueryString("?" + query.TrimStart('?')));
            data.SetTag(UrlQueryTag, sanitized.TrimStart('?'));
        }

        if (data.GetTagItem(UrlFullTag) is string full)
        {
            data.SetTag(UrlFullTag, LogRedaction.EscapeControlCharacters(LogRedaction.RedactText(full)));
        }

        // Route templates such as "GET /share/{Token}" are safe; anything else is redacted defensively.
        if (data.GetTagItem(HttpRouteTag) is null)
        {
            data.DisplayName = LogRedaction.EscapeControlCharacters(LogRedaction.RedactText(data.DisplayName));
        }
    }
}
