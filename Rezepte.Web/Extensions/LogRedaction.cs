using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Serilog.Core;
using Serilog.Events;

namespace Rezepte.Web.Extensions;

/// <summary>
/// Central log redaction helpers used by Serilog enrichment and request logging
/// to prevent secrets, credentials, and share tokens from being written to logs (Security F-09).
/// </summary>
public static partial class LogRedaction
{
    /// <summary>
    /// Replacement placeholder used when a sensitive value is redacted.
    /// </summary>
    public const string RedactedValue = "[REDACTED]";

    private static readonly HashSet<string> ExactSensitiveKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "pat",
        "pwd",
        "jwt",
        "key",
        "auth",
        "code"
    };

    private static readonly string[] SensitiveKeyFragments =
    [
        "password",
        "passwd",
        "passphrase",
        "secret",
        "token",
        "apikey",
        "authorization",
        "cookie",
        "credential",
        "privatekey",
        "signingkey",
        "connectionstring",
        "githubpat",
        "personalaccesstoken"
    ];

    /// <summary>
    /// Determines whether a property or query parameter name indicates a sensitive value.
    /// </summary>
    /// <param name="name">The property or parameter name.</param>
    /// <returns><c>true</c> if the name represents a sensitive value; otherwise <c>false</c>.</returns>
    public static bool IsSensitiveKey(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        var normalized = NormalizeKey(name);
        if (ExactSensitiveKeys.Contains(normalized))
        {
            return true;
        }

        foreach (var fragment in SensitiveKeyFragments)
        {
            if (normalized.Contains(fragment, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Redacts known secret patterns (Bearer/Basic headers, JWTs, PATs, API keys,
    /// sensitive query/key-value parameters, and share tokens) from a string.
    /// </summary>
    /// <param name="value">The input string.</param>
    /// <returns>The redacted string.</returns>
    public static string RedactText(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value ?? string.Empty;
        }

        var result = AuthorizationSchemeRegex().Replace(value, "$1 " + RedactedValue);
        result = JwtRegex().Replace(result, RedactedValue);
        result = GitHubTokenRegex().Replace(result, RedactedValue);
        result = GoogleApiKeyRegex().Replace(result, RedactedValue);
        result = SharePathRegex().Replace(result, "$1" + RedactedValue);
        result = SensitiveKeyValueRegex().Replace(result, "$1=" + RedactedValue);
        return result;
    }

    /// <summary>
    /// Sanitizes an HTTP request path before logging, redacting embedded share tokens
    /// and escaping control characters (including line breaks) to prevent log forging.
    /// </summary>
    /// <param name="path">The request path.</param>
    /// <returns>The sanitized path string.</returns>
    public static string SanitizeRequestPath(PathString path)
    {
        if (!path.HasValue)
        {
            return string.Empty;
        }

        return EscapeControlCharacters(RedactText(path.Value));
    }

    /// <summary>
    /// Sanitizes an HTTP query string before logging, redacting values of sensitive parameters
    /// and any secret patterns while escaping control characters (including line breaks) to prevent log forging.
    /// </summary>
    /// <param name="queryString">The request query string.</param>
    /// <returns>The sanitized query string (including leading '?' when non-empty).</returns>
    public static string SanitizeQueryString(QueryString queryString)
    {
        if (!queryString.HasValue || string.IsNullOrEmpty(queryString.Value))
        {
            return string.Empty;
        }

        var parsed = QueryHelpers.ParseQuery(queryString.Value);
        if (parsed.Count == 0)
        {
            return EscapeControlCharacters(RedactText(queryString.Value));
        }

        var parts = new List<string>(parsed.Count);
        foreach (var (key, values) in parsed)
        {
            var isSensitive = IsSensitiveKey(key);
            if (values.Count == 0)
            {
                parts.Add(Uri.EscapeDataString(key));
                continue;
            }

            foreach (var rawValue in values)
            {
                var safeValue = isSensitive
                    ? RedactedValue
                    : EscapeControlCharacters(RedactText(rawValue));
                parts.Add($"{Uri.EscapeDataString(key)}={safeValue}");
            }
        }

        return "?" + string.Join("&", parts);
    }

    /// <summary>
    /// Escapes ASCII control characters (including CR/LF) and Unicode line separators
    /// so untrusted request data cannot inject forged lines into log files.
    /// </summary>
    /// <param name="value">The input string.</param>
    /// <returns>The escaped string.</returns>
    public static string EscapeControlCharacters(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value ?? string.Empty;
        }

        System.Text.StringBuilder? sb = null;
        for (var i = 0; i < value.Length; i++)
        {
            var ch = value[i];
            if (ch < 0x20 || ch == 0x7F || ch is '\u0085' or '\u2028' or '\u2029')
            {
                sb ??= new System.Text.StringBuilder(value.Length + 8).Append(value, 0, i);
                if (ch <= 0xFF)
                {
                    sb.Append('%').Append(((int)ch).ToString("X2", System.Globalization.CultureInfo.InvariantCulture));
                }
                else
                {
                    sb.Append("\\u").Append(((int)ch).ToString("X4", System.Globalization.CultureInfo.InvariantCulture));
                }
            }
            else
            {
                sb?.Append(ch);
            }
        }

        return sb?.ToString() ?? value;
    }

    private static string NormalizeKey(string name)
    {
        Span<char> buffer = name.Length <= 128 ? stackalloc char[name.Length] : new char[name.Length];
        var length = 0;
        foreach (var ch in name)
        {
            if (ch is '_' or '-' or '.')
            {
                continue;
            }

            buffer[length++] = char.ToLowerInvariant(ch);
        }

        return new string(buffer[..length]);
    }

    [GeneratedRegex(@"\b(Bearer|Basic)\s+[A-Za-z0-9\-._~+/]+=*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AuthorizationSchemeRegex();

    [GeneratedRegex(@"\beyJ[A-Za-z0-9_-]{8,}\.eyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}\b", RegexOptions.CultureInvariant)]
    private static partial Regex JwtRegex();

    [GeneratedRegex(@"\b(?:gh[pousr]|github_pat)_[A-Za-z0-9_]{20,}\b", RegexOptions.CultureInvariant)]
    private static partial Regex GitHubTokenRegex();

    [GeneratedRegex(@"\bAIza[0-9A-Za-z_-]{30,}\b", RegexOptions.CultureInvariant)]
    private static partial Regex GoogleApiKeyRegex();

    [GeneratedRegex(@"(/(?:api/)?share/)([^/?#\s]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SharePathRegex();

    [GeneratedRegex(@"(?<=[?&;\s]|^)(token|access_token|refresh_token|id_token|password|passwd|pwd|passphrase|secret|api_key|apikey|key|code|pat|auth|authorization|cookie|session)=([^&\s;""']+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SensitiveKeyValueRegex();
}

/// <summary>
/// Serilog enricher that centrally redacts sensitive structured log properties and
/// secret patterns across all log sinks (Security F-09).
/// </summary>
public sealed class SensitiveDataRedactionEnricher : ILogEventEnricher
{
    /// <inheritdoc />
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        ArgumentNullException.ThrowIfNull(logEvent);

        if (logEvent.Properties.Count == 0)
        {
            return;
        }

        var snapshot = logEvent.Properties.ToArray();
        foreach (var (name, value) in snapshot)
        {
            if (LogRedaction.IsSensitiveKey(name))
            {
                logEvent.AddOrUpdateProperty(new LogEventProperty(name, new ScalarValue(LogRedaction.RedactedValue)));
                continue;
            }

            var sanitized = SanitizeValue(value, out var changed);
            if (changed)
            {
                logEvent.AddOrUpdateProperty(new LogEventProperty(name, sanitized));
            }
        }
    }

    private static LogEventPropertyValue SanitizeValue(LogEventPropertyValue value, out bool changed)
    {
        switch (value)
        {
            case ScalarValue { Value: string text }:
                {
                    var redacted = LogRedaction.RedactText(text);
                    if (!string.Equals(redacted, text, StringComparison.Ordinal))
                    {
                        changed = true;
                        return new ScalarValue(redacted);
                    }

                    changed = false;
                    return value;
                }

            case StructureValue structure:
                {
                    var anyChanged = false;
                    var updated = new List<LogEventProperty>(structure.Properties.Count);
                    foreach (var prop in structure.Properties)
                    {
                        if (LogRedaction.IsSensitiveKey(prop.Name))
                        {
                            updated.Add(new LogEventProperty(prop.Name, new ScalarValue(LogRedaction.RedactedValue)));
                            anyChanged = true;
                            continue;
                        }

                        var nested = SanitizeValue(prop.Value, out var propChanged);
                        if (propChanged)
                        {
                            anyChanged = true;
                        }

                        updated.Add(new LogEventProperty(prop.Name, nested));
                    }

                    changed = anyChanged;
                    return anyChanged ? new StructureValue(updated, structure.TypeTag) : value;
                }

            case SequenceValue sequence:
                {
                    var anyChanged = false;
                    var updated = new List<LogEventPropertyValue>(sequence.Elements.Count);
                    foreach (var element in sequence.Elements)
                    {
                        var nested = SanitizeValue(element, out var elementChanged);
                        if (elementChanged)
                        {
                            anyChanged = true;
                        }

                        updated.Add(nested);
                    }

                    changed = anyChanged;
                    return anyChanged ? new SequenceValue(updated) : value;
                }

            case DictionaryValue dictionary:
                {
                    var anyChanged = false;
                    var updated = new List<KeyValuePair<ScalarValue, LogEventPropertyValue>>(dictionary.Elements.Count);
                    foreach (var (key, element) in dictionary.Elements)
                    {
                        if (key.Value is string keyText && LogRedaction.IsSensitiveKey(keyText))
                        {
                            updated.Add(new KeyValuePair<ScalarValue, LogEventPropertyValue>(key, new ScalarValue(LogRedaction.RedactedValue)));
                            anyChanged = true;
                            continue;
                        }

                        var nested = SanitizeValue(element, out var elementChanged);
                        if (elementChanged)
                        {
                            anyChanged = true;
                        }

                        updated.Add(new KeyValuePair<ScalarValue, LogEventPropertyValue>(key, nested));
                    }

                    changed = anyChanged;
                    return anyChanged ? new DictionaryValue(updated) : value;
                }

            default:
                changed = false;
                return value;
        }
    }
}
