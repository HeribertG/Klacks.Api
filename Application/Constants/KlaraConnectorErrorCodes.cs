// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Application.Constants;

/// <summary>
/// Machine-readable codes of the 409 answers of the KLARA connector.
/// </summary>
public static class KlaraConnectorErrorCodes
{
    public const string NotConfigured = "klaraNotConfigured";

    public const string KeyRefused = "klaraKeyRefused";

    public const string RateLimited = "klaraRateLimited";

    public const string Unavailable = "klaraUnavailable";

    public const string PreviewExpired = "klaraPreviewExpired";

    public const string PlanMismatch = "klaraPlanMismatch";

    public const string RunNotPreviewed = "klaraRunNotPreviewed";

    public const string ContentChanged = "klaraContentChanged";

    public const string NotResolvable = "klaraLedgerNotResolvable";
}
