// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Turns a stored KLARA run and its ledger rows into the per-line result an administrator sees, so the state of a run
/// can be read again after the send request itself failed. A planned line is matched with the run's ledger row of the
/// same person, month and code: Sent and ResolvedSent read as Sent; Rejected and ResolvedNotSent as Rejected (nothing
/// was added); Uncertain and Pending as Uncertain (the outcome is unknown). A planned line without a ledger row reads
/// as NotAttempted: nothing was posted for it, whether it was skipped by the pre-send check, already in the ledger or
/// never reached; that distinction is not stored per line. The counts are taken from these lines, and AbortReason is
/// not stored, so it stays null.
/// </summary>
/// <param name="run">The stored run with its planned lines</param>
/// <param name="ledgerRows">The ledger rows written by this run</param>
using System.Text.Json;
using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Domain.Enums;
using Klacks.Api.Domain.Models.Exports.Klara;

namespace Klacks.Api.Application.Services.Exports.Klara;

public static class KlaraSendRunReport
{
    public const string RunNotFoundMessage = "The KLARA run was not found.";

    public static KlaraSendResultDto Build(KlaraSendRun run, IReadOnlyList<KlaraSendLedgerEntry> ledgerRows)
    {
        var planned = JsonSerializer.Deserialize<List<KlaraPreviewLineDto>>(run.PlannedLinesJson) ?? [];
        var rowsByLine = ledgerRows
            .GroupBy(r => (r.ClientId, r.Month, r.KlaraCode))
            .ToDictionary(g => g.Key, g => g.OrderBy(r => r.AttemptedAt).Last());

        var lines = planned.Select(line =>
        {
            var result = ToResult(line);
            if (rowsByLine.TryGetValue((line.ClientId, line.Month, line.KlaraCode), out var row))
            {
                Apply(result, row);
            }

            return result;
        }).ToList();

        var sent = lines.Count(l => l.Outcome == KlaraSendLineOutcome.Sent);
        var uncertain = lines.Count(l => l.Outcome == KlaraSendLineOutcome.Uncertain);
        var notAttempted = lines.Count(l => l.Outcome == KlaraSendLineOutcome.NotAttempted);

        return new KlaraSendResultDto
        {
            RunId = run.Id,
            State = run.State,
            FromDate = run.StartDate,
            UntilDate = run.EndDate,
            SentCount = sent,
            RejectedCount = lines.Count - sent - uncertain - notAttempted,
            UncertainCount = uncertain,
            NotAttemptedCount = notAttempted,
            Lines = lines,
        };
    }

    /// <summary>The result of a planned line before anything was posted for it.</summary>
    public static KlaraSendLineResultDto ToResult(KlaraPreviewLineDto line) => new()
    {
        ClientId = line.ClientId,
        ClientName = line.ClientName,
        Month = line.Month,
        KlaraCode = line.KlaraCode,
        Unit = line.Unit,
        Quantity = line.Quantity,
        Outcome = KlaraSendLineOutcome.NotAttempted,
    };

    private static void Apply(KlaraSendLineResultDto result, KlaraSendLedgerEntry row)
    {
        result.Outcome = row.State switch
        {
            KlaraLedgerState.Sent or KlaraLedgerState.ResolvedSent => KlaraSendLineOutcome.Sent,
            KlaraLedgerState.Rejected or KlaraLedgerState.ResolvedNotSent => KlaraSendLineOutcome.Rejected,
            _ => KlaraSendLineOutcome.Uncertain,
        };
        result.LedgerEntryId = row.Id;
        result.LedgerState = row.State;
        result.HttpStatus = row.HttpStatus;
        result.KlaraErrorUuid = row.KlaraErrorUuid;
        result.Message = row.KlaraErrorMessage;
        result.Remark = row.Remark;
    }
}
