// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Single place that records which export formats are live-verified, i.e. a real import of their
/// output into the target program is documented. Every other format key is "not live verified" and
/// the Ui shows a non-blocking warning when it is selected. The set is empty: no format has a
/// documented import yet. Flipping a format means adding its key here (pinned by a unit test).
/// </summary>
/// <param name="formatKey">Export format key as listed in the format catalog or the override catalog</param>
namespace Klacks.Api.Application.Constants;

public static class ExportVerificationConstants
{
    public static readonly IReadOnlySet<string> LiveVerifiedFormatKeys = new HashSet<string>(StringComparer.Ordinal);

    public static bool IsLiveVerified(string formatKey) => LiveVerifiedFormatKeys.Contains(formatKey);
}
