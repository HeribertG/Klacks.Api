// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Api.Domain.Common;
using Klacks.Api.Domain.Constants;
using Klacks.Api.Domain.Enums;

namespace Klacks.Api.Domain.Models.Exports.Klara;

/// <summary>
/// One salary item Klacks sent (or tried to send) to KLARA. The row is committed in state Pending before the POST and
/// updated with the outcome afterwards, so a crash or timeout leaves a visible, blocking trace. A partial unique index
/// on (ClientId, Month, KlaraCode) over the blocking states makes the database refuse a second send of the same person,
/// month and code, whatever period it comes from.
/// </summary>
/// <param name="RunId">The send run the line belongs to</param>
/// <param name="ClientId">The Klacks person</param>
/// <param name="PeriodStart">First day of the Klacks period the quantity comes from</param>
/// <param name="PeriodEnd">Last day of the Klacks period the quantity comes from</param>
/// <param name="Month">Calendar month of the payslip (first day)</param>
/// <param name="KlacksSources">The Klacks sources summed into this line (base, surcharge, absence ids)</param>
/// <param name="KlaraCode">The KLARA salary-type code</param>
/// <param name="Quantity">The quantity sent, rounded to two decimals</param>
/// <param name="ContentHash">SHA-256 over the Klacks quantity of the line, to recognise a changed figure later</param>
/// <param name="KlaraItemId">Id of the salary item from KLARA's 200 answer</param>
/// <param name="ResolutionNote">Mandatory note of the administrator who cleared an uncertain line</param>
public class KlaraSendLedgerEntry : BaseEntity
{
    public Guid RunId { get; set; }

    public Guid ClientId { get; set; }

    public DateOnly PeriodStart { get; set; }

    public DateOnly PeriodEnd { get; set; }

    public DateOnly Month { get; set; }

    [MaxLength(KlaraLedgerLimits.SourcesMaxLength)]
    public string KlacksSources { get; set; } = string.Empty;

    [MaxLength(KlaraLedgerLimits.CodeMaxLength)]
    public string KlaraCode { get; set; } = string.Empty;

    public PayrollQuantityUnit Unit { get; set; }

    public decimal Quantity { get; set; }

    public long KlaraEmployeeId { get; set; }

    public long? KlaraContractId { get; set; }

    public long? KlaraPayslipId { get; set; }

    public long? KlaraItemId { get; set; }

    public KlaraLedgerState State { get; set; }

    public int? HttpStatus { get; set; }

    [MaxLength(KlaraLedgerLimits.ErrorUuidMaxLength)]
    public string? KlaraErrorUuid { get; set; }

    [MaxLength(KlaraLedgerLimits.ErrorMessageMaxLength)]
    public string? KlaraErrorMessage { get; set; }

    [MaxLength(KlaraLedgerLimits.ContentHashLength)]
    public string ContentHash { get; set; } = string.Empty;

    [MaxLength(KlaraLedgerLimits.RemarkMaxLength)]
    public string Remark { get; set; } = string.Empty;

    [MaxLength(KlaraLedgerLimits.ActorMaxLength)]
    public string SentBy { get; set; } = string.Empty;

    public DateTime AttemptedAt { get; set; }

    [MaxLength(KlaraLedgerLimits.ActorMaxLength)]
    public string? ResolvedBy { get; set; }

    public DateTime? ResolvedAt { get; set; }

    [MaxLength(KlaraLedgerLimits.ResolutionNoteMaxLength)]
    public string? ResolutionNote { get; set; }

    /// <summary>States that block a second send of the same person, month and code.</summary>
    public static readonly IReadOnlyList<KlaraLedgerState> BlockingStates =
    [
        KlaraLedgerState.Pending,
        KlaraLedgerState.Sent,
        KlaraLedgerState.Uncertain,
        KlaraLedgerState.ResolvedSent,
    ];
}
