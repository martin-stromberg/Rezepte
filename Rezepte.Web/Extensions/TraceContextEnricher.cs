using Serilog.Core;
using Serilog.Events;

namespace Rezepte.Web.Extensions;

/// <summary>
/// Adds the W3C trace and span id of the current activity as a pre-formatted
/// <c>TraceContext</c> property, so output templates render nothing when no activity exists.
/// </summary>
public sealed class TraceContextEnricher : ILogEventEnricher
{
    /// <summary>
    /// Name of the property rendered by the output templates.
    /// </summary>
    public const string PropertyName = "TraceContext";

    /// <inheritdoc />
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        if (logEvent.TraceId is not { } traceId)
        {
            return;
        }

        var value = logEvent.SpanId is { } spanId
            ? $" TraceId={traceId.ToHexString()} SpanId={spanId.ToHexString()}"
            : $" TraceId={traceId.ToHexString()}";
        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty(PropertyName, value));
    }
}
