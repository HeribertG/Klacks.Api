// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Application.DTOs.Exports.Klara;

/// <summary>
/// Result of the KLARA dry run. Only GET calls were made, but KLARA documents that reading the addable salary items may
/// create the current payslip (PayslipMayBeCreatedByDryRun). Supplements are never sent; they go through the CSV list
/// named in SupplementCsvFormat. To send, confirm RunId with PlanHash before ExpiresAt.
/// </summary>
/// <param name="RunId">Id of the stored run; null when nothing can be sent</param>
/// <param name="PlanHash">Hash of the sendable lines; the confirmation must repeat it</param>
/// <param name="IsComplete">False when the payroll completeness gate blocks the period; then KLARA was not called</param>
/// <param name="Blockers">Completeness blockers of the period</param>
public class KlaraPreviewDto
{
    public Guid? RunId { get; set; }

    public string? PlanHash { get; set; }

    public DateOnly FromDate { get; set; }

    public DateOnly UntilDate { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public bool IsComplete { get; set; }

    public List<PayrollExportBlockerDto> Blockers { get; set; } = [];

    public int BlockerTotal { get; set; }

    public List<KlaraPreviewLineDto> Lines { get; set; } = [];

    public int PersonCount { get; set; }

    public int SendableLineCount { get; set; }

    public int BlockedLineCount { get; set; }

    public bool CanSend { get; set; }

    public bool PayslipMayBeCreatedByDryRun { get; set; } = true;

    public string SupplementCsvFormat { get; set; } = string.Empty;
}
