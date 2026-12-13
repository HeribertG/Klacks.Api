// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Domain.Enums;

namespace Klacks.Api.Application.DTOs.Exports.Klara;

/// <summary>
/// Outcome of one line of a KLARA send run.
/// </summary>
/// <param name="LedgerEntryId">The ledger row of the attempt; null when nothing was posted</param>
/// <param name="LedgerState">State of the ledger row; null when nothing was posted for the line</param>
/// <param name="Remark">The remark sent with the item, to find it in KLARA</param>
public class KlaraSendLineResultDto
{
    public Guid ClientId { get; set; }

    public string ClientName { get; set; } = string.Empty;

    public DateOnly Month { get; set; }

    public string KlaraCode { get; set; } = string.Empty;

    public PayrollQuantityUnit Unit { get; set; }

    public decimal Quantity { get; set; }

    public KlaraSendLineOutcome Outcome { get; set; }

    public Guid? LedgerEntryId { get; set; }

    public KlaraLedgerState? LedgerState { get; set; }

    public int? HttpStatus { get; set; }

    public string? KlaraErrorUuid { get; set; }

    public string? Message { get; set; }

    public string? Remark { get; set; }
}
