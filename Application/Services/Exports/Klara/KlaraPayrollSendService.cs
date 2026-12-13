// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Sends a confirmed KLARA dry run. Before anything is posted: explicit confirmation, matching plan hash, a preview not
/// older than KlaraConnectorConstants.PreviewMaxAgeMinutes, a single conditional claim of the run (Previewed to
/// Sending, so a run is sent at most once), the completeness gate again and the source hash of the Klacks lines (figures
/// or mapping changed since the dry run: nothing is sent). Then per KLARA employee and month the addable salary items
/// are read again (payslip sealed or changed since the dry run: the lines are skipped) and per line:
/// (1) a ledger row in state Pending is committed on its own; a unique-index conflict means another send of the same
/// person, month and code exists and the line is skipped; (2) the POST is sent once, never repeated; (3) the row is
/// updated to Sent (with KLARA's item id), Rejected (4xx) or Uncertain (no reliable answer). An Uncertain answer, a
/// refused key (401, 403) or the rate limit (429) stops the run; the remaining lines are not attempted. Everything after
/// the claim runs with CancellationToken.None (a client that disconnects must not leave a Pending row behind an
/// unfinished POST); the request token is only checked between lines. The run ends Completed, Partial or Aborted.
/// </summary>
/// <param name="completenessGate">Re-checks the period right before sending</param>
/// <param name="dataLoader">Reloads the closed payroll entries for the source hash</param>
/// <param name="settingsStore">The current mapping for the source hash</param>
/// <param name="runs">Loads and claims the run</param>
/// <param name="ledger">Stages ledger rows; each is committed on its own</param>
/// <param name="client">KLARA API port</param>
/// <param name="unitOfWork">Commits each ledger row and the run</param>
/// <param name="timeProvider">UTC clock</param>
/// <param name="logger">Logs each attempted line and the run summary, never the key</param>
using System.Text.Json;
using Klacks.Api.Application.Constants;
using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Application.Exceptions;
using Klacks.Api.Application.Interfaces.Exports;
using Klacks.Api.Application.Interfaces.Exports.Klara;
using Klacks.Api.Domain.Constants;
using Klacks.Api.Domain.Enums;
using Klacks.Api.Domain.Exceptions;
using Klacks.Api.Domain.Interfaces;
using Klacks.Api.Domain.Models.Exports.Klara;
using Microsoft.Extensions.Logging;

namespace Klacks.Api.Application.Services.Exports.Klara;

public class KlaraPayrollSendService : IKlaraPayrollSendService
{
    private const string ConfirmationMissingMessage =
        "Sending to KLARA needs an explicit confirmation: every item lands in the real payroll at once.";
    private const string PlanMismatchMessage = "The confirmation does not match the previewed lines. Run the dry run again.";
    private const string PreviewExpiredMessage = "The KLARA dry run is too old. Run it again before sending.";
    private const string RunNotPreviewedMessage = "This KLARA run was already confirmed or closed.";
    private const string ContentChangedMessage =
        "The payroll figures or the KLARA mapping changed since the dry run. Nothing was sent; run the dry run again.";
    private const string PeriodIncompleteMessage =
        "The period is no longer complete for payroll. Nothing was sent; run the dry run again.";
    private const string PayslipChangedMessage = "KLARA now resolves another contract or payslip than in the dry run.";
    private const string AlreadyInLedgerMessage = "Another send of this person, month and code is already in the ledger.";
    private const string CancelledReason = "The request was cancelled; the remaining lines were not sent.";
    private const string UncertainAbortReason =
        "KLARA gave no reliable answer; the run was stopped. Check the uncertain lines in KLARA and clear them.";
    private const string LedgerCommitFailedMessage =
        "The KLARA answer could not be stored. The ledger row stays Pending; check the payslip in KLARA.";
    private const string PostFailedMessage = "Sending failed without an answer.";
    private const string UnexpectedFailureReason =
        "The run stopped on an unexpected error. Check the open ledger rows and the payslips in KLARA.";
    private const string LedgerUnavailableMessage = "The ledger row could not be written, so nothing was sent; the run was stopped.";

    private readonly IPayrollCompletenessGate _completenessGate;
    private readonly IPayrollExportDataLoader _dataLoader;
    private readonly IKlaraConnectorSettingsStore _settingsStore;
    private readonly IKlaraSendRunRepository _runs;
    private readonly IKlaraSendLedgerRepository _ledger;
    private readonly IKlaraPayrollClient _client;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<KlaraPayrollSendService> _logger;

    public KlaraPayrollSendService(
        IPayrollCompletenessGate completenessGate,
        IPayrollExportDataLoader dataLoader,
        IKlaraConnectorSettingsStore settingsStore,
        IKlaraSendRunRepository runs,
        IKlaraSendLedgerRepository ledger,
        IKlaraPayrollClient client,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        ILogger<KlaraPayrollSendService> logger)
    {
        _completenessGate = completenessGate;
        _dataLoader = dataLoader;
        _settingsStore = settingsStore;
        _runs = runs;
        _ledger = ledger;
        _client = client;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<KlaraSendResultDto> SendAsync(
        KlaraSendRequest request,
        string actor,
        CancellationToken cancellationToken = default)
    {
        if (!request.Confirmed)
        {
            throw new InvalidRequestException(ConfirmationMissingMessage);
        }

        var run = await _runs.GetAsync(request.RunId, cancellationToken)
            ?? throw new KeyNotFoundException(KlaraSendRunReport.RunNotFoundMessage);

        if (!string.Equals(run.PlanHash, request.PlanHash, StringComparison.Ordinal))
        {
            throw new KlaraConnectorException(PlanMismatchMessage, KlaraConnectorErrorCodes.PlanMismatch);
        }

        if (run.State != KlaraSendRunState.Previewed)
        {
            throw new KlaraConnectorException(RunNotPreviewedMessage, KlaraConnectorErrorCodes.RunNotPreviewed);
        }

        var now = UtcNow();
        if (now - run.PreviewedAt > TimeSpan.FromMinutes(KlaraConnectorConstants.PreviewMaxAgeMinutes))
        {
            throw new KlaraConnectorException(PreviewExpiredMessage, KlaraConnectorErrorCodes.PreviewExpired);
        }

        var configuration = await _settingsStore.GetConfigurationAsync(cancellationToken);
        KlaraConnectorRules.EnsureConfigured(configuration);

        if (!await _runs.TryClaimAsync(run.Id, actor, now, cancellationToken))
        {
            throw new KlaraConnectorException(RunNotPreviewedMessage, KlaraConnectorErrorCodes.RunNotPreviewed);
        }

        run.State = KlaraSendRunState.Sending;
        run.SentBy = actor;
        run.SendStartedAt = now;

        var results = new List<KlaraSendLineResultDto>();
        try
        {
            var planned = JsonSerializer.Deserialize<List<KlaraPreviewLineDto>>(run.PlannedLinesJson) ?? [];
            results.AddRange(planned.Select(KlaraSendRunReport.ToResult));

            var precondition = await CheckPreconditionAsync(run, configuration.Mapping);
            if (precondition is not null)
            {
                await FinishAsync(run, results, precondition);
                throw new KlaraConnectorException(precondition, KlaraConnectorErrorCodes.ContentChanged);
            }

            var abortReason = await SendLinesAsync(run, planned, results, actor, cancellationToken);
            return await FinishAsync(run, results, abortReason);
        }
        catch (Exception ex) when (ex is not KlaraConnectorException)
        {
            _logger.LogError(ex, "KLARA run {RunId} failed after it was claimed; it is closed as stopped.", run.Id);
            await CloseAfterFailureAsync(run, results);
            throw;
        }
    }

    private async Task CloseAfterFailureAsync(KlaraSendRun run, List<KlaraSendLineResultDto> results)
    {
        try
        {
            _unitOfWork.DiscardTrackedChanges();
            await FinishAsync(run, results, UnexpectedFailureReason);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "KLARA run {RunId} could not be closed after a failure; it stays in Sending. The ledger is unaffected.", run.Id);
        }
    }

    private async Task<string?> CheckPreconditionAsync(KlaraSendRun run, KlaraWageTypeMappingDto mapping)
    {
        var completeness = await _completenessGate.CheckAsync(run.StartDate, run.EndDate, null, CancellationToken.None);
        if (!completeness.IsComplete)
        {
            return PeriodIncompleteMessage;
        }

        var data = await _dataLoader.LoadAsync(run.StartDate, run.EndDate, null, CancellationToken.None);
        var lines = KlaraLineBuilder.Build(data.Employees.Where(e => e.Entries.Count > 0), mapping);
        var sourceHash = KlaraConnectorRules.SourceHashOf(lines);

        return string.Equals(sourceHash, run.SourceHash, StringComparison.Ordinal) ? null : ContentChangedMessage;
    }

    private async Task<string?> SendLinesAsync(
        KlaraSendRun run,
        List<KlaraPreviewLineDto> planned,
        List<KlaraSendLineResultDto> results,
        string actor,
        CancellationToken cancellationToken)
    {
        var remark = KlaraConnectorRules.RemarkFor(run.StartDate, run.EndDate, run.Id);
        var indexed = planned.Select((line, index) => (line, index));

        foreach (var group in indexed.GroupBy(x => (EmployeeId: x.line.KlaraEmployeeId!.Value, x.line.Month)))
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return CancelledReason;
            }

            var addable = await _client.GetAddableSalaryItemsAsync(group.Key.EmployeeId, group.Key.Month, CancellationToken.None);
            var stopper = KlaraConnectorRules.RunStopperFor(addable);
            if (stopper is not null)
            {
                return stopper.Message;
            }

            foreach (var (line, index) in group)
            {
                var skip = PreSendCheck(line, addable);
                if (skip is not null)
                {
                    results[index].Outcome = KlaraSendLineOutcome.SkippedBeforeSend;
                    results[index].HttpStatus = addable.HttpStatus;
                    results[index].KlaraErrorUuid = addable.ErrorUuid;
                    results[index].Message = skip;
                    continue;
                }

                var abort = await SendLineAsync(run, line, results[index], remark, actor);
                if (abort is not null)
                {
                    return abort;
                }
            }
        }

        return null;
    }

    private static string? PreSendCheck(KlaraPreviewLineDto line, KlaraCallResult<KlaraAddableSalaryItems> addable)
    {
        if (!addable.IsOk)
        {
            return addable.ErrorMessage ?? addable.Outcome.ToString();
        }

        var payslip = addable.Value!;
        if (payslip.ContractId != line.KlaraContractId || payslip.PayslipId != line.KlaraPayslipId)
        {
            return PayslipChangedMessage;
        }

        var check = KlaraAddableCheck.Check(payslip, line.KlaraCode);
        return check == KlaraLineBlockReason.None ? null : check.ToString();
    }

    private async Task<string?> SendLineAsync(
        KlaraSendRun run,
        KlaraPreviewLineDto line,
        KlaraSendLineResultDto result,
        string remark,
        string actor)
    {
        var entry = new KlaraSendLedgerEntry
        {
            Id = Guid.NewGuid(),
            RunId = run.Id,
            ClientId = line.ClientId,
            PeriodStart = run.StartDate,
            PeriodEnd = run.EndDate,
            Month = line.Month,
            KlacksSources = Truncate(line.Sources, KlaraLedgerLimits.SourcesMaxLength),
            KlaraCode = line.KlaraCode,
            Unit = line.Unit,
            Quantity = line.Quantity,
            KlaraEmployeeId = line.KlaraEmployeeId!.Value,
            KlaraContractId = line.KlaraContractId,
            KlaraPayslipId = line.KlaraPayslipId,
            State = KlaraLedgerState.Pending,
            ContentHash = line.ContentHash,
            Remark = remark,
            SentBy = actor,
            AttemptedAt = UtcNow(),
        };

        var pending = await TryCommitPendingAsync(run, entry);
        if (pending == PendingCommit.Duplicate)
        {
            result.Outcome = KlaraSendLineOutcome.AlreadyInLedger;
            result.Message = AlreadyInLedgerMessage;
            return null;
        }

        if (pending == PendingCommit.Failed)
        {
            result.Outcome = KlaraSendLineOutcome.SkippedBeforeSend;
            result.Message = LedgerUnavailableMessage;
            return LedgerUnavailableMessage;
        }

        result.LedgerEntryId = entry.Id;
        result.Remark = remark;

        var answer = await PostAsync(line, remark);
        ApplyAnswer(entry, result, answer);

        try
        {
            _ledger.Update(entry);
            await _unitOfWork.CompleteAsync();
        }
        catch (Exception ex)
        {
            _unitOfWork.DiscardTrackedChanges();
            _runs.Update(run);
            _logger.LogError(ex, "KLARA run {RunId}: the outcome of ledger row {EntryId} could not be stored; it stays Pending.", run.Id, entry.Id);
            result.Outcome = KlaraSendLineOutcome.Uncertain;
            result.LedgerState = KlaraLedgerState.Pending;
            result.Message = LedgerCommitFailedMessage;
            return UncertainAbortReason;
        }

        _logger.LogInformation(
            "KLARA run {RunId}: ledger row {EntryId} {State} (HTTP {Status}).",
            run.Id,
            entry.Id,
            entry.State,
            entry.HttpStatus);

        if (entry.State == KlaraLedgerState.Uncertain)
        {
            return UncertainAbortReason;
        }

        return KlaraConnectorRules.RunStopperFor(answer)?.Message;
    }

    private async Task<PendingCommit> TryCommitPendingAsync(KlaraSendRun run, KlaraSendLedgerEntry entry)
    {
        try
        {
            await _ledger.AddAsync(entry, CancellationToken.None);
            await _unitOfWork.CompleteAsync();
            return PendingCommit.Committed;
        }
        catch (DatabaseUpdateException ex) when (ex.IsDuplicate)
        {
            _unitOfWork.DiscardTrackedChanges();
            _runs.Update(run);
            _logger.LogWarning("KLARA run {RunId}: a blocking ledger row for the same person, month and code exists; the line was not sent.", run.Id);
            return PendingCommit.Duplicate;
        }
        catch (Exception ex)
        {
            _unitOfWork.DiscardTrackedChanges();
            _runs.Update(run);
            _logger.LogError(ex, "KLARA run {RunId}: the ledger row could not be written; nothing was sent and the run stops.", run.Id);
            return PendingCommit.Failed;
        }
    }

    private enum PendingCommit
    {
        Committed,
        Duplicate,
        Failed,
    }

    private async Task<KlaraCallResult<KlaraAddedSalaryItem>> PostAsync(KlaraPreviewLineDto line, string remark)
    {
        try
        {
            return await _client.AddSalaryItemAsync(
                line.KlaraContractId!.Value,
                line.KlaraPayslipId!.Value,
                line.KlaraCode,
                line.Quantity,
                remark,
                CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "KLARA: sending a salary item failed without an answer.");
            return new KlaraCallResult<KlaraAddedSalaryItem>(KlaraCallOutcome.Uncertain, null, null, null, PostFailedMessage);
        }
    }

    private static void ApplyAnswer(
        KlaraSendLedgerEntry entry,
        KlaraSendLineResultDto result,
        KlaraCallResult<KlaraAddedSalaryItem> answer)
    {
        entry.HttpStatus = answer.HttpStatus;
        entry.KlaraErrorUuid = TruncateOrNull(answer.ErrorUuid, KlaraLedgerLimits.ErrorUuidMaxLength);
        entry.KlaraErrorMessage = TruncateOrNull(answer.ErrorMessage, KlaraLedgerLimits.ErrorMessageMaxLength);

        if (answer.IsOk && answer.Value?.Id is { } itemId)
        {
            entry.State = KlaraLedgerState.Sent;
            entry.KlaraItemId = itemId;
            result.Outcome = KlaraSendLineOutcome.Sent;
        }
        else if (answer.Outcome == KlaraCallOutcome.Rejected)
        {
            entry.State = KlaraLedgerState.Rejected;
            result.Outcome = KlaraSendLineOutcome.Rejected;
        }
        else
        {
            entry.State = KlaraLedgerState.Uncertain;
            result.Outcome = KlaraSendLineOutcome.Uncertain;
        }

        result.LedgerState = entry.State;
        result.HttpStatus = entry.HttpStatus;
        result.KlaraErrorUuid = entry.KlaraErrorUuid;
        result.Message = entry.KlaraErrorMessage;
    }

    private async Task<KlaraSendResultDto> FinishAsync(
        KlaraSendRun run,
        List<KlaraSendLineResultDto> results,
        string? abortReason)
    {
        run.SentCount = results.Count(r => r.Outcome == KlaraSendLineOutcome.Sent);
        run.UncertainCount = results.Count(r => r.Outcome == KlaraSendLineOutcome.Uncertain);
        run.NotAttemptedCount = results.Count(r => r.Outcome == KlaraSendLineOutcome.NotAttempted);
        run.RejectedCount = results.Count - run.SentCount - run.UncertainCount - run.NotAttemptedCount;
        run.State = run.SentCount == results.Count && results.Count > 0
            ? KlaraSendRunState.Completed
            : run.SentCount > 0 ? KlaraSendRunState.Partial : KlaraSendRunState.Aborted;
        run.FinishedAt = UtcNow();

        _runs.Update(run);
        await _unitOfWork.CompleteAsync();

        _logger.LogInformation(
            "KLARA run {RunId} {State}: {Sent} sent, {Rejected} rejected or skipped, {Uncertain} uncertain, {NotAttempted} not attempted.",
            run.Id,
            run.State,
            run.SentCount,
            run.RejectedCount,
            run.UncertainCount,
            run.NotAttemptedCount);

        return new KlaraSendResultDto
        {
            RunId = run.Id,
            State = run.State,
            FromDate = run.StartDate,
            UntilDate = run.EndDate,
            SentCount = run.SentCount,
            RejectedCount = run.RejectedCount,
            UncertainCount = run.UncertainCount,
            NotAttemptedCount = run.NotAttemptedCount,
            AbortReason = abortReason,
            Lines = results,
        };
    }

    private DateTime UtcNow() => _timeProvider.GetUtcNow().UtcDateTime;

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    private static string? TruncateOrNull(string? value, int maxLength) =>
        value is null ? null : Truncate(value, maxLength);
}
