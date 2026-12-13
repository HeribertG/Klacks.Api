// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Domain.Enums;

namespace Klacks.Api.Application.DTOs.Exports.Klara;

/// <summary>
/// Result of a KLARA send run. Uncertain lines are listed with their remark; they block a new send until an
/// administrator checked KLARA and cleared them.
/// </summary>
/// <param name="FromDate">First day of the run's period</param>
/// <param name="UntilDate">Last day of the run's period</param>
/// <param name="AbortReason">Why the run stopped early (key refused, rate limit, uncertain answer), null otherwise</param>
public class KlaraSendResultDto
{
    public Guid RunId { get; set; }

    public KlaraSendRunState State { get; set; }

    public DateOnly FromDate { get; set; }

    public DateOnly UntilDate { get; set; }

    public int SentCount { get; set; }

    public int RejectedCount { get; set; }

    public int UncertainCount { get; set; }

    public int NotAttemptedCount { get; set; }

    public string? AbortReason { get; set; }

    public List<KlaraSendLineResultDto> Lines { get; set; } = [];
}
