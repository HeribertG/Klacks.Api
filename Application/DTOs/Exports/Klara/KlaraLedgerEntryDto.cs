// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Domain.Enums;

namespace Klacks.Api.Application.DTOs.Exports.Klara;

/// <summary>
/// A ledger row as the administrator sees it when clearing open sends.
/// </summary>
/// <param name="ClientName">Display name of the Klacks person, to find the payslip in KLARA</param>
/// <param name="IsResolvable">True for Uncertain rows and for Pending rows older than the stale threshold</param>
public class KlaraLedgerEntryDto
{
    public Guid Id { get; set; }

    public Guid RunId { get; set; }

    public Guid ClientId { get; set; }

    public string ClientName { get; set; } = string.Empty;

    public DateOnly Month { get; set; }

    public string KlaraCode { get; set; } = string.Empty;

    public PayrollQuantityUnit Unit { get; set; }

    public decimal Quantity { get; set; }

    public KlaraLedgerState State { get; set; }

    public int? HttpStatus { get; set; }

    public string? KlaraErrorMessage { get; set; }

    public string Remark { get; set; } = string.Empty;

    public DateTime AttemptedAt { get; set; }

    public string SentBy { get; set; } = string.Empty;

    public bool IsResolvable { get; set; }
}
