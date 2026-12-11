// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Reduces the body an identity provider sends with a failed token or user-info request to what a log line may carry:
/// the OAuth2 fields error and error_description (RFC 6749, section 5.2), each stripped of line breaks and cut to
/// MaxLoggedFieldLength characters. A body that is no JSON object, or that carries neither field as text, yields only
/// its length, so tokens, names or addresses a provider may echo in other fields stay out of the log.
/// </summary>
/// <param name="content">Response body of the failed request; may be empty or not JSON at all</param>

using System.Globalization;
using System.Text.Json;
using Klacks.Api.Domain.Logging;

namespace Klacks.Api.Infrastructure.Services.Identity;

internal static class OAuth2ErrorBodySummary
{
    internal const int MaxLoggedFieldLength = 200;

    private const string ErrorClaim = "error";
    private const string ErrorDescriptionClaim = "error_description";
    private const string FieldsFormat = "error={0}, error_description={1}";
    private const string LengthOnlyFormat = "no error fields, body length {0}";

    public static string Describe(string? content)
    {
        var (error, description) = ReadErrorFields(content);

        if (error is null && description is null)
        {
            return string.Format(CultureInfo.InvariantCulture, LengthOnlyFormat, content.LengthForLog());
        }

        return string.Format(CultureInfo.InvariantCulture, FieldsFormat, Shorten(error), Shorten(description));
    }

    private static (string? Error, string? Description) ReadErrorFields(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return (null, null);
        }

        try
        {
            using var document = JsonDocument.Parse(content);
            var root = document.RootElement;
            return root.ValueKind == JsonValueKind.Object
                ? (ReadText(root, ErrorClaim), ReadText(root, ErrorDescriptionClaim))
                : (null, null);
        }
        catch (JsonException)
        {
            return (null, null);
        }
    }

    private static string? ReadText(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;

    private static string Shorten(string? value)
    {
        var sanitized = value.ForLog();
        return sanitized.Length > MaxLoggedFieldLength ? sanitized[..MaxLoggedFieldLength] : sanitized;
    }
}
