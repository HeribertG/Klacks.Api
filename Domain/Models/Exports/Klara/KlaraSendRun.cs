// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Api.Domain.Common;
using Klacks.Api.Domain.Constants;
using Klacks.Api.Domain.Enums;

namespace Klacks.Api.Domain.Models.Exports.Klara;

/// <summary>
/// One KLARA send run: the dry run creates it in state Previewed with the planned lines, the confirmation claims it
/// (Sending) and closes it with the counts of its lines. The run is the protocol of who previewed and sent what; each
/// attempted line has its own KlaraSendLedgerEntry.
/// </summary>
/// <param name="StartDate">First day of the sent period (always the first day of a month)</param>
/// <param name="EndDate">Last day of the sent period (always the last day of a month)</param>
/// <param name="PlanHash">SHA-256 over the sendable lines of the dry run; the confirmation must present it</param>
/// <param name="SourceHash">SHA-256 over every Klacks line of the period (sendable or not) at the dry run; a different
/// value at confirmation means the figures or the mapping changed and the run is not sent</param>
/// <param name="PlannedLinesJson">The sendable lines of the dry run, sent exactly as stored</param>
public class KlaraSendRun : BaseEntity
{
    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public KlaraSendRunState State { get; set; }

    [MaxLength(KlaraLedgerLimits.ActorMaxLength)]
    public string RequestedBy { get; set; } = string.Empty;

    public DateTime PreviewedAt { get; set; }

    [MaxLength(KlaraLedgerLimits.ActorMaxLength)]
    public string? SentBy { get; set; }

    public DateTime? SendStartedAt { get; set; }

    public DateTime? FinishedAt { get; set; }

    [MaxLength(KlaraLedgerLimits.ContentHashLength)]
    public string PlanHash { get; set; } = string.Empty;

    [MaxLength(KlaraLedgerLimits.ContentHashLength)]
    public string SourceHash { get; set; } = string.Empty;

    public string PlannedLinesJson { get; set; } = "[]";

    public int PlannedLineCount { get; set; }

    public int SentCount { get; set; }

    public int RejectedCount { get; set; }

    public int UncertainCount { get; set; }

    public int NotAttemptedCount { get; set; }
}
