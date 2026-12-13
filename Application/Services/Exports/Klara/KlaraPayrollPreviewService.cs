// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// KLARA dry run. Order: whole-month and configuration checks; the payroll completeness gate (when it blocks, KLARA is
/// not called at all); the Klacks lines per person, month and code; the ledger (already sent, uncertain earlier send,
/// supplement); one call for the whole KLARA employee list and an exact number match; one addable-salary-items call per
/// KLARA employee and month (payslip exists and is open, month matches, code addable, quantity editable). Only GET
/// calls are made, but KLARA documents that the addable-salary-items call may create the current payslip, which the
/// result states. A key refusal, the rate limit or a missing answer stops the dry run with a 409. When at least one line
/// is sendable, a run in state Previewed is stored with those lines, the plan hash and the source hash.
/// </summary>
/// <param name="settingsStore">KLARA key flag, number field and mapping</param>
/// <param name="completenessGate">Decides whether the period may leave Klacks</param>
/// <param name="dataLoader">Closed payroll entries per person</param>
/// <param name="exportLogItems">Earlier klara-ch CSV exports, for the double-booking hint</param>
/// <param name="ledger">Earlier sends</param>
/// <param name="runs">Stores the run</param>
/// <param name="client">KLARA API port (GET calls only here)</param>
/// <param name="unitOfWork">Commits the run</param>
/// <param name="timeProvider">UTC clock of the run</param>
/// <param name="logger">Logs the dry run summary</param>
using System.Globalization;
using System.Net;
using System.Text.Json;
using Klacks.Api.Application.Constants;
using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Application.Exceptions;
using Klacks.Api.Application.Interfaces;
using Klacks.Api.Application.Interfaces.Exports;
using Klacks.Api.Application.Interfaces.Exports.Klara;
using Klacks.Api.Domain.Enums;
using Klacks.Api.Domain.Interfaces;
using Klacks.Api.Domain.Models.Exports.Klara;
using Microsoft.Extensions.Logging;

namespace Klacks.Api.Application.Services.Exports.Klara;

public class KlaraPayrollPreviewService : IKlaraPayrollPreviewService
{
    private const string AlreadySentDetail = "Klacks already sent this quantity for this person, month and code.";
    private const string EarlierUncertainDetail =
        "An earlier send of this line has an unknown outcome. Check the payslip in KLARA and clear the ledger row first.";
    private const string SupplementDetail =
        "Figures or the mapping of this person and month changed after Klacks sent lines for it. Supplements are not sent: use the CSV list klara-ch and correct the payslip in KLARA by hand.";
    private const string PayslipMonthMismatchDetail = "KLARA resolved a payslip of another month.";
    private const string CodeNotAddableDetail = "The code is not addable to this payslip (unknown, not on the contract, or a non-duplicatable item is already there).";
    private const string QuantityNotEditableDetail = "This KLARA salary item does not accept a quantity.";
    private const string KlaraErrorDetailFormat = "{0} (KLARA error {1})";
    private const string EmployeeListFailedFormat = "KLARA did not return the employee list (HTTP {0}): {1}";

    private readonly IKlaraConnectorSettingsStore _settingsStore;
    private readonly IPayrollCompletenessGate _completenessGate;
    private readonly IPayrollExportDataLoader _dataLoader;
    private readonly IExportLogItemRepository _exportLogItems;
    private readonly IKlaraSendLedgerRepository _ledger;
    private readonly IKlaraSendRunRepository _runs;
    private readonly IKlaraPayrollClient _client;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<KlaraPayrollPreviewService> _logger;

    public KlaraPayrollPreviewService(
        IKlaraConnectorSettingsStore settingsStore,
        IPayrollCompletenessGate completenessGate,
        IPayrollExportDataLoader dataLoader,
        IExportLogItemRepository exportLogItems,
        IKlaraSendLedgerRepository ledger,
        IKlaraSendRunRepository runs,
        IKlaraPayrollClient client,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        ILogger<KlaraPayrollPreviewService> logger)
    {
        _settingsStore = settingsStore;
        _completenessGate = completenessGate;
        _dataLoader = dataLoader;
        _exportLogItems = exportLogItems;
        _ledger = ledger;
        _runs = runs;
        _client = client;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<KlaraPreviewDto> PreviewAsync(
        DateOnly from,
        DateOnly until,
        string actor,
        CancellationToken cancellationToken = default)
    {
        KlaraConnectorRules.ValidateWholeMonths(from, until);
        var configuration = await _settingsStore.GetConfigurationAsync(cancellationToken);
        KlaraConnectorRules.EnsureConfigured(configuration);

        var result = new KlaraPreviewDto
        {
            FromDate = from,
            UntilDate = until,
            SupplementCsvFormat = KlaraConnectorConstants.CsvFallbackFormatKey,
        };

        var completeness = await _completenessGate.CheckAsync(from, until, null, cancellationToken);
        result.IsComplete = completeness.IsComplete;
        result.Blockers = completeness.Blockers;
        result.BlockerTotal = completeness.BlockerTotal;
        if (!completeness.IsComplete)
        {
            return result;
        }

        var data = await _dataLoader.LoadAsync(from, until, null, cancellationToken);
        var employees = data.Employees.Where(e => e.Entries.Count > 0).ToList();
        var lines = KlaraLineBuilder.Build(employees, configuration.Mapping);
        var sourceHash = KlaraConnectorRules.SourceHashOf(lines);
        result.Lines = lines;
        result.PersonCount = employees.Count;

        if (lines.Count > 0)
        {
            await MarkCsvExportsAsync(lines, from, until, cancellationToken);
            await ApplyLedgerAsync(lines, from, until, cancellationToken);
            await ApplyKlaraAsync(lines, configuration.EmployeeNumberField!.Value, cancellationToken);
        }

        var sendable = lines.Where(l => l.BlockReason == KlaraLineBlockReason.None).ToList();
        result.SendableLineCount = sendable.Count;
        result.BlockedLineCount = lines.Count - sendable.Count;

        if (sendable.Count > 0)
        {
            var run = await StoreRunAsync(from, until, actor, sendable, sourceHash, cancellationToken);
            result.RunId = run.Id;
            result.PlanHash = run.PlanHash;
            result.ExpiresAt = run.PreviewedAt.AddMinutes(KlaraConnectorConstants.PreviewMaxAgeMinutes);
            result.CanSend = true;
        }

        _logger.LogInformation(
            "KLARA dry run {RunId}: period {From}..{Until}, {Persons} person(s), {Sendable} sendable and {Blocked} blocked line(s).",
            result.RunId,
            from,
            until,
            result.PersonCount,
            result.SendableLineCount,
            result.BlockedLineCount);

        return result;
    }

    private async Task MarkCsvExportsAsync(
        List<KlaraPreviewLineDto> lines,
        DateOnly from,
        DateOnly until,
        CancellationToken cancellationToken)
    {
        var clientIds = lines.Select(l => l.ClientId).Distinct().ToList();
        var csvExports = await _exportLogItems.GetLatestItemsAsync(
            from, until, KlaraConnectorConstants.CsvFallbackFormatKey, clientIds, cancellationToken);

        foreach (var line in lines.Where(l => csvExports.ContainsKey(l.ClientId)))
        {
            line.CsvListAlreadyExported = true;
        }
    }

    private async Task ApplyLedgerAsync(
        List<KlaraPreviewLineDto> lines,
        DateOnly from,
        DateOnly until,
        CancellationToken cancellationToken)
    {
        var clientIds = lines.Select(l => l.ClientId).Distinct().ToList();
        var fromMonth = new DateOnly(from.Year, from.Month, 1);
        var untilMonth = new DateOnly(until.Year, until.Month, 1);
        var blocking = await _ledger.GetBlockingAsync(clientIds, fromMonth, untilMonth, cancellationToken);
        if (blocking.Count == 0)
        {
            return;
        }

        var currentLines = lines.ToLookup(l => (l.ClientId, l.Month));
        var earlierByPersonMonth = blocking.ToLookup(e => (e.ClientId, e.Month));

        foreach (var earlier in earlierByPersonMonth)
        {
            var current = currentLines[earlier.Key].ToList();
            var unchanged = earlier.All(e => current.Any(l =>
                string.Equals(l.KlaraCode, e.KlaraCode, StringComparison.Ordinal)
                && string.Equals(l.ContentHash, e.ContentHash, StringComparison.Ordinal)));

            foreach (var line in current.Where(l => l.BlockReason == KlaraLineBlockReason.None))
            {
                var sameCode = earlier.Where(e => string.Equals(e.KlaraCode, line.KlaraCode, StringComparison.Ordinal)).ToList();
                if (sameCode.Any(e => e.State is KlaraLedgerState.Pending or KlaraLedgerState.Uncertain))
                {
                    Block(line, KlaraLineBlockReason.EarlierSendUncertain, EarlierUncertainDetail);
                }
                else if (!unchanged)
                {
                    Block(line, KlaraLineBlockReason.SupplementNotSent, SupplementDetail);
                }
                else if (sameCode.Count > 0)
                {
                    Block(line, KlaraLineBlockReason.AlreadySent, AlreadySentDetail);
                }
            }
        }
    }

    private async Task ApplyKlaraAsync(
        List<KlaraPreviewLineDto> lines,
        KlaraEmployeeNumberField field,
        CancellationToken cancellationToken)
    {
        var candidates = lines.Where(l => l.BlockReason == KlaraLineBlockReason.None).ToList();
        if (candidates.Count == 0)
        {
            return;
        }

        var listed = await _client.ListEmployeesAsync(cancellationToken);
        ThrowIfRunStopper(listed);
        if (!listed.IsOk)
        {
            throw KlaraUnavailable(listed.HttpStatus, listed.ErrorMessage);
        }

        var klaraEmployees = listed.Value!;
        foreach (var line in candidates)
        {
            var match = KlaraEmployeeMatcher.Match(klaraEmployees, field, line.IdNumber);
            if (match.Employee is { } employee)
            {
                line.KlaraEmployeeId = employee.Id;
                line.KlaraEmployeeName = $"{employee.FirstName} {employee.LastName}".Trim();
            }

            if (match.BlockReason != KlaraLineBlockReason.None)
            {
                Block(line, match.BlockReason, match.Detail);
            }
        }

        var groups = candidates
            .Where(l => l.BlockReason == KlaraLineBlockReason.None)
            .GroupBy(l => (EmployeeId: l.KlaraEmployeeId!.Value, l.Month));

        foreach (var group in groups)
        {
            var addable = await _client.GetAddableSalaryItemsAsync(group.Key.EmployeeId, group.Key.Month, cancellationToken);
            ThrowIfRunStopper(addable);
            ApplyAddable(group.ToList(), addable, group.Key.Month);
        }
    }

    private static void ApplyAddable(
        List<KlaraPreviewLineDto> lines,
        KlaraCallResult<KlaraAddableSalaryItems> addable,
        DateOnly month)
    {
        if (!addable.IsOk)
        {
            var reason = addable.HttpStatus == (int)HttpStatusCode.NotFound ? KlaraLineBlockReason.NoPayslip : KlaraLineBlockReason.PayslipRejected;
            var detail = KlaraErrorDetail(addable.ErrorMessage, addable.ErrorUuid);
            lines.ForEach(l => Block(l, reason, detail));
            return;
        }

        var payslip = addable.Value!;
        if (!IsSameMonth(payslip.PeriodFrom, month))
        {
            lines.ForEach(l => Block(l, KlaraLineBlockReason.PayslipMonthMismatch, PayslipMonthMismatchDetail));
            return;
        }

        foreach (var line in lines)
        {
            line.KlaraContractId = payslip.ContractId;
            line.KlaraPayslipId = payslip.PayslipId;
            var check = KlaraAddableCheck.Check(payslip, line.KlaraCode);
            if (check == KlaraLineBlockReason.CodeNotAddable)
            {
                Block(line, check, CodeNotAddableDetail);
            }
            else if (check == KlaraLineBlockReason.QuantityNotEditable)
            {
                Block(line, check, QuantityNotEditableDetail);
            }
        }
    }

    private static bool IsSameMonth(DateTime? periodFrom, DateOnly month)
    {
        return periodFrom is { } value && value.Year == month.Year && value.Month == month.Month;
    }

    private async Task<KlaraSendRun> StoreRunAsync(
        DateOnly from,
        DateOnly until,
        string actor,
        List<KlaraPreviewLineDto> sendable,
        string sourceHash,
        CancellationToken cancellationToken)
    {
        var run = new KlaraSendRun
        {
            Id = Guid.NewGuid(),
            StartDate = from,
            EndDate = until,
            State = KlaraSendRunState.Previewed,
            RequestedBy = actor,
            PreviewedAt = _timeProvider.GetUtcNow().UtcDateTime,
            PlanHash = KlaraConnectorRules.PlanHashOf(sendable),
            SourceHash = sourceHash,
            PlannedLinesJson = JsonSerializer.Serialize(sendable),
            PlannedLineCount = sendable.Count,
        };

        await _runs.AddAsync(run, cancellationToken);
        await _unitOfWork.CompleteAsync();
        return run;
    }

    private static void ThrowIfRunStopper<T>(KlaraCallResult<T> result)
    {
        var stopper = KlaraConnectorRules.RunStopperFor(result);
        if (stopper is not null)
        {
            throw stopper;
        }
    }

    private static KlaraConnectorException KlaraUnavailable(int? status, string? message)
    {
        return new KlaraConnectorException(
            string.Format(CultureInfo.InvariantCulture, EmployeeListFailedFormat, status, message),
            KlaraConnectorErrorCodes.Unavailable);
    }

    private static string? KlaraErrorDetail(string? message, string? uuid)
    {
        return uuid is null ? message : string.Format(CultureInfo.InvariantCulture, KlaraErrorDetailFormat, message, uuid);
    }

    private static void Block(KlaraPreviewLineDto line, KlaraLineBlockReason reason, string? detail)
    {
        line.BlockReason = reason;
        line.BlockDetail = detail;
    }
}
