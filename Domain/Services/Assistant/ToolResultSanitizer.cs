// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Neutralizes the tool-result delimiters inside content that is about to be placed BETWEEN those
/// delimiters. Without this, a web-search snippet, an e-mail body or an ERP-imported field could
/// simply contain the closing delimiter and continue with forged results or forged instructions that
/// the model would read as coming from this system. Applied to every result, not only the untrusted
/// ones, because externally sourced strings (imported names, references, free-text notes) also reach
/// the model through ordinary read skills.
/// The same list also fences the memory block (MemoryPromptMarkers): ToSingleLine neutralizes one memory field before it
/// is rendered as a line of that block, so a stored note can neither start a line of its own nor close the block. The
/// markers [PINNED], [RELEVANT] and [RELATED] of that block are therefore escaped in every tool result as well, not only
/// in memory lines.
/// </summary>
/// <param name="text">Raw tool-result or function-name text that is about to be embedded in a block</param>

using System.Text;
using Klacks.Api.Domain.Constants;

namespace Klacks.Api.Domain.Services.Assistant;

public static class ToolResultSanitizer
{
    private const char LineSeparator = '\u2028';
    private const char ParagraphSeparator = '\u2029';
    private const char BidiEmbeddingStart = '\u202A';
    private const char BidiEmbeddingEnd = '\u202E';
    private const char BidiIsolateStart = '\u2066';
    private const char BidiIsolateEnd = '\u2069';
    private const char ZeroWidthSpace = '\u200B';
    private const char WordJoiner = '\u2060';
    private const char ByteOrderMark = '\uFEFF';
    private const int TagBlockStart = 0xE0000;
    private const int TagBlockEnd = 0xE007F;

    private static readonly string[] Delimiters =
    [
        ToolResultMarkers.BlockFooter,
        ToolResultMarkers.BlockHeader,
        ToolResultMarkers.ResultClose,
        ToolResultMarkers.ResultOpenPrefix,
        MemoryPromptMarkers.BlockHeader,
        MemoryPromptMarkers.BlockFooter,
        MemoryPromptMarkers.PinnedSection,
        MemoryPromptMarkers.RelevantSection,
        MemoryPromptMarkers.RelatedSection
    ];

    /// <summary>
    /// Replaces every control character, line breaks included, and every invisible character that hides or reorders text
    /// (the bidi embedding and isolate controls, the zero-width space, the word joiner, the byte order mark and the tag
    /// block U+E0000 to U+E007F, a surrogate pair) by one space and escapes the delimiters, so the text is one line that
    /// cannot forge another line of the block it is rendered into and shows what it says. The zero-width non-joiner and
    /// joiner are kept: Persian, the Indic scripts and emoji sequences need them.
    /// </summary>
    /// <param name="text">One memory field (category, key or content)</param>
    public static string ToSingleLine(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var singleLine = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var current = text[i];
            if (char.IsHighSurrogate(current) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                var codePoint = char.ConvertToUtf32(current, text[i + 1]);
                if (codePoint is >= TagBlockStart and <= TagBlockEnd)
                {
                    singleLine.Append(' ');
                }
                else
                {
                    singleLine.Append(current).Append(text[i + 1]);
                }

                i++;
                continue;
            }

            singleLine.Append(HidesOrReordersText(current) ? ' ' : current);
        }

        return EscapeDelimiters(singleLine.ToString());
    }

    private static bool HidesOrReordersText(char value) =>
        char.IsControl(value)
        || value is LineSeparator or ParagraphSeparator or ZeroWidthSpace or WordJoiner or ByteOrderMark
        || value is >= BidiEmbeddingStart and <= BidiEmbeddingEnd
        || value is >= BidiIsolateStart and <= BidiIsolateEnd;

    public static string EscapeDelimiters(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text ?? string.Empty;
        }

        var result = text;
        foreach (var delimiter in Delimiters)
        {
            result = result.Replace(
                delimiter, ToolResultMarkers.EscapedMarkerReplacement, StringComparison.OrdinalIgnoreCase);
        }

        return result;
    }
}
