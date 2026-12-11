// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Compares the setup code a visitor typed with the code the installer stored. Both are normalised first
/// (dashes and whitespace removed, upper case), so "abcd-efgh-jk23" matches "ABCDEFGHJK23". The comparison runs on
/// SHA-256 digests of equal length with CryptographicOperations.FixedTimeEquals, so neither the content nor the length
/// of the stored code can be probed through response times. A stored code with fewer than MinNormalizedLength
/// characters after normalisation counts as not configured and matches nothing, so a guessable code cannot claim an
/// installation. A missing input or an input longer than MaxSuppliedLength never matches; the length cap bounds the
/// work an anonymous caller can cause. IsTooShort and IsTooLong let the start-up report name a code that cannot work.
/// </summary>

using System.Security.Cryptography;
using System.Text;

namespace Klacks.Api.Domain.Helpers;

public static class FirstStartSetupCode
{
    public const int MinNormalizedLength = 10;

    public const int MaxSuppliedLength = 64;

    private const char GroupSeparator = '-';

    public static bool IsConfigured(string? storedCode) => IsUsable(Normalize(storedCode));

    public static bool IsTooShort(string? storedCode)
    {
        var stored = Normalize(storedCode);
        return stored.Length > 0 && !IsUsable(stored);
    }

    public static bool IsTooLong(string? storedCode) =>
        storedCode is not null && storedCode.Length > MaxSuppliedLength;

    public static bool Matches(string? storedCode, string? suppliedCode)
    {
        if (suppliedCode is not null && suppliedCode.Length > MaxSuppliedLength)
        {
            return false;
        }

        var stored = Normalize(storedCode);
        var supplied = Normalize(suppliedCode);
        if (!IsUsable(stored) || supplied.Length == 0)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(Digest(stored), Digest(supplied));
    }

    private static bool IsUsable(string normalizedStoredCode) => normalizedStoredCode.Length >= MinNormalizedLength;

    private static string Normalize(string? code)
    {
        if (string.IsNullOrEmpty(code))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(code.Length);
        foreach (var character in code)
        {
            if (character != GroupSeparator && !char.IsWhiteSpace(character))
            {
                builder.Append(char.ToUpperInvariant(character));
            }
        }

        return builder.ToString();
    }

    private static byte[] Digest(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}
