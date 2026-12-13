// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Domain.Constants;

/// <summary>
/// Column limits of the KLARA send run and send ledger. RemarkMaxLength is the limit KLARA documents for the remark of a
/// salary item; QuantityPrecision and QuantityScale store the quantity exactly as it is sent (two decimals).
/// </summary>
public static class KlaraLedgerLimits
{
    public const int CodeMaxLength = 64;

    public const int SourcesMaxLength = 512;

    public const int ActorMaxLength = 256;

    public const int ErrorUuidMaxLength = 64;

    public const int ErrorMessageMaxLength = 1024;

    public const int RemarkMaxLength = 1024;

    public const int ResolutionNoteMaxLength = 1000;

    public const int ContentHashLength = 64;

    public const int QuantityPrecision = 12;

    public const int QuantityScale = 2;
}
