// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Administration of the KLARA connector. Saving validates the number field, every mapped code (trimmed, at most
/// KlaraLedgerLimits.CodeMaxLength characters, no control characters) and that one KLARA code is declared with one
/// unit only, because lines are summed per code; empty codes are dropped (the source stays unmapped). The key is
/// write-only: it is never returned, only whether one is stored; a key with whitespace or control characters is
/// refused because it could not be sent in a header. The connection test only reads the employee list and reports the
/// count. The open ledger rows carry the person's display name. A stored run is read back per line through
/// KlaraSendRunReport, so the state is visible even when the send request itself failed. Clearing a ledger row needs a note and is only possible for Uncertain rows and for Pending rows older than
/// KlaraConnectorConstants.StalePendingMinutes (an interrupted send); FoundInKlara true keeps the row blocking
/// (ResolvedSent), false frees the line for a new send (ResolvedNotSent).
/// </summary>
/// <param name="settingsStore">Reads and stages the connector settings</param>
/// <param name="ledger">Reads and stages ledger rows</param>
/// <param name="runs">Reads stored send runs</param>
/// <param name="clients">Reads the display names of the persons on open ledger rows</param>
/// <param name="client">KLARA API port, for the connection test</param>
/// <param name="unitOfWork">Commits settings and resolutions</param>
/// <param name="timeProvider">UTC clock for the stale threshold and the resolution time</param>
using System.Globalization;
using Klacks.Api.Application.Constants;
using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Application.Exceptions;
using Klacks.Api.Application.Interfaces;
using Klacks.Api.Application.Interfaces.Exports.Klara;
using Klacks.Api.Domain.Constants;
using Klacks.Api.Domain.Enums;
using Klacks.Api.Domain.Exceptions;
using Klacks.Api.Domain.Interfaces;
using Klacks.Api.Domain.Models.Exports.Klara;

namespace Klacks.Api.Application.Services.Exports.Klara;

public class KlaraConnectorAdministrationService : IKlaraConnectorAdministrationService
{
    private const int ApiKeyMaxLength = 512;
    private const char FirstPrintableAscii = '!';
    private const char LastPrintableAscii = '~';
    private const string InvalidKeyMessage = "The KLARA API key may only contain printable ASCII characters without spaces.";
    private static readonly string KeyTooLongMessage = $"The KLARA API key must not exceed {ApiKeyMaxLength} characters.";
    private const string ApiKeyMissingMessage = "The KLARA API key is not configured.";
    private const string InvalidFieldMessage = "The KLARA employee number field is not valid.";
    private const string InvalidUnitMessage = "A KLARA mapping declares an unknown unit.";
    private static readonly string InvalidCodeMessage =
        $"A KLARA code must not exceed {KlaraLedgerLimits.CodeMaxLength} characters or contain control characters.";
    private const string ConflictingUnitMessageFormat = "The KLARA code {0} is declared with two different units.";
    private const string EntryNotFoundMessage = "The KLARA ledger row was not found.";
    private const string NoteRequiredMessage = "A note is required to clear a KLARA ledger row.";
    private static readonly string NoteTooLongMessage =
        $"The note must not exceed {KlaraLedgerLimits.ResolutionNoteMaxLength} characters.";
    private const string NotResolvableMessage =
        "Only uncertain rows, or pending rows of an interrupted send, can be cleared.";

    private readonly IKlaraConnectorSettingsStore _settingsStore;
    private readonly IKlaraSendLedgerRepository _ledger;
    private readonly IKlaraSendRunRepository _runs;
    private readonly IClientRepository _clients;
    private readonly IKlaraPayrollClient _client;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public KlaraConnectorAdministrationService(
        IKlaraConnectorSettingsStore settingsStore,
        IKlaraSendLedgerRepository ledger,
        IKlaraSendRunRepository runs,
        IClientRepository clients,
        IKlaraPayrollClient client,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _settingsStore = settingsStore;
        _ledger = ledger;
        _runs = runs;
        _clients = clients;
        _client = client;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<KlaraConnectorSettingsDto> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        var configuration = await _settingsStore.GetConfigurationAsync(cancellationToken);
        return new KlaraConnectorSettingsDto
        {
            ApiKeySet = configuration.ApiKeySet,
            EmployeeNumberField = configuration.EmployeeNumberField,
            Mapping = configuration.Mapping,
            BaseUrl = KlaraConnectorConstants.BaseUrl,
        };
    }

    public async Task<KlaraConnectorSettingsDto> SaveSettingsAsync(
        KlaraConnectorSettingsUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(request.EmployeeNumberField))
        {
            throw new InvalidRequestException(InvalidFieldMessage);
        }

        var mapping = NormalizeMapping(request.Mapping ?? new KlaraWageTypeMappingDto());
        var apiKey = request.ApiKey?.Trim();
        if (!string.IsNullOrEmpty(apiKey))
        {
            ValidateApiKey(apiKey);
            await _settingsStore.StageApiKeyAsync(apiKey);
        }

        await _settingsStore.StageEmployeeNumberFieldAsync(request.EmployeeNumberField);
        await _settingsStore.StageMappingAsync(mapping);
        await _unitOfWork.CompleteAsync();

        return await GetSettingsAsync(cancellationToken);
    }

    public async Task<KlaraConnectorSettingsDto> RemoveApiKeyAsync(CancellationToken cancellationToken = default)
    {
        await _settingsStore.StageApiKeyRemovalAsync();
        await _unitOfWork.CompleteAsync();
        return await GetSettingsAsync(cancellationToken);
    }

    public async Task<KlaraConnectionTestResultDto> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        var configuration = await _settingsStore.GetConfigurationAsync(cancellationToken);
        if (!configuration.ApiKeySet)
        {
            throw new KlaraConnectorException(ApiKeyMissingMessage, KlaraConnectorErrorCodes.NotConfigured);
        }

        var result = await _client.ListEmployeesAsync(cancellationToken);
        return new KlaraConnectionTestResultDto
        {
            Succeeded = result.IsOk,
            HttpStatus = result.HttpStatus,
            EmployeeCount = result.Value?.Count ?? 0,
            Message = result.ErrorMessage,
        };
    }

    public async Task<List<KlaraLedgerEntryDto>> ListOpenLedgerEntriesAsync(CancellationToken cancellationToken = default)
    {
        var open = await _ledger.GetOpenAsync(cancellationToken);
        if (open.Count == 0)
        {
            return [];
        }

        var names = await _clients.GetDisplayNamesAsync(open.Select(e => e.ClientId).Distinct().ToList(), cancellationToken);
        return open.Select(entry =>
        {
            var dto = ToDto(entry);
            dto.ClientName = names.GetValueOrDefault(entry.ClientId, string.Empty);
            return dto;
        }).ToList();
    }

    public async Task<KlaraSendResultDto> GetRunAsync(Guid runId, CancellationToken cancellationToken = default)
    {
        var run = await _runs.GetAsync(runId, cancellationToken)
            ?? throw new KeyNotFoundException(KlaraSendRunReport.RunNotFoundMessage);
        var rows = await _ledger.GetByRunAsync(runId, cancellationToken);
        return KlaraSendRunReport.Build(run, rows);
    }

    public async Task<KlaraLedgerEntryDto> ResolveLedgerEntryAsync(
        Guid entryId,
        KlaraResolveLedgerRequest resolution,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var note = resolution.Note?.Trim() ?? string.Empty;
        if (note.Length == 0)
        {
            throw new InvalidRequestException(NoteRequiredMessage);
        }

        if (note.Length > KlaraLedgerLimits.ResolutionNoteMaxLength)
        {
            throw new InvalidRequestException(NoteTooLongMessage);
        }

        var entry = await _ledger.GetAsync(entryId, cancellationToken)
            ?? throw new KeyNotFoundException(EntryNotFoundMessage);

        if (!IsResolvable(entry))
        {
            throw new KlaraConnectorException(NotResolvableMessage, KlaraConnectorErrorCodes.NotResolvable);
        }

        var target = resolution.FoundInKlara ? KlaraLedgerState.ResolvedSent : KlaraLedgerState.ResolvedNotSent;
        var resolvedAt = UtcNow();
        if (!await _ledger.TryResolveAsync(entry.Id, entry.State, target, actor, resolvedAt, note, cancellationToken))
        {
            throw new KlaraConnectorException(NotResolvableMessage, KlaraConnectorErrorCodes.NotResolvable);
        }

        entry.State = target;
        entry.ResolvedBy = actor;
        entry.ResolvedAt = resolvedAt;
        entry.ResolutionNote = note;
        return ToDto(entry);
    }

    private bool IsResolvable(KlaraSendLedgerEntry entry)
    {
        return entry.State switch
        {
            KlaraLedgerState.Uncertain => true,
            KlaraLedgerState.Pending => UtcNow() - entry.AttemptedAt
                >= TimeSpan.FromMinutes(KlaraConnectorConstants.StalePendingMinutes),
            _ => false,
        };
    }

    private KlaraLedgerEntryDto ToDto(KlaraSendLedgerEntry entry) => new()
    {
        Id = entry.Id,
        RunId = entry.RunId,
        ClientId = entry.ClientId,
        Month = entry.Month,
        KlaraCode = entry.KlaraCode,
        Unit = entry.Unit,
        Quantity = entry.Quantity,
        State = entry.State,
        HttpStatus = entry.HttpStatus,
        KlaraErrorMessage = entry.KlaraErrorMessage,
        Remark = entry.Remark,
        AttemptedAt = entry.AttemptedAt,
        SentBy = entry.SentBy,
        IsResolvable = IsResolvable(entry),
    };

    private static void ValidateApiKey(string apiKey)
    {
        if (apiKey.Length > ApiKeyMaxLength)
        {
            throw new InvalidRequestException(KeyTooLongMessage);
        }

        if (apiKey.Any(c => c < FirstPrintableAscii || c > LastPrintableAscii))
        {
            throw new InvalidRequestException(InvalidKeyMessage);
        }
    }

    private static KlaraWageTypeMappingDto NormalizeMapping(KlaraWageTypeMappingDto mapping)
    {
        var normalized = new KlaraWageTypeMappingDto
        {
            BaseHours = NormalizeTarget(mapping.BaseHours),
            SurchargeHours = NormalizeTarget(mapping.SurchargeHours),
        };

        foreach (var (absenceId, target) in mapping.Absences ?? [])
        {
            if (NormalizeTarget(target) is { } normalizedTarget)
            {
                normalized.Absences[absenceId] = normalizedTarget;
            }
        }

        var targets = new[] { normalized.BaseHours, normalized.SurchargeHours }
            .Concat(normalized.Absences.Values)
            .OfType<KlaraWageTypeTargetDto>();
        foreach (var code in targets.GroupBy(t => t.Code, StringComparer.Ordinal))
        {
            if (code.Select(t => t.Unit).Distinct().Count() > 1)
            {
                throw new InvalidRequestException(string.Format(
                    CultureInfo.InvariantCulture, ConflictingUnitMessageFormat, code.Key));
            }
        }

        return normalized;
    }

    private static KlaraWageTypeTargetDto? NormalizeTarget(KlaraWageTypeTargetDto? target)
    {
        var code = target?.Code?.Trim();
        if (string.IsNullOrEmpty(code))
        {
            return null;
        }

        if (code.Length > KlaraLedgerLimits.CodeMaxLength || code.Any(char.IsControl))
        {
            throw new InvalidRequestException(InvalidCodeMessage);
        }

        if (!Enum.IsDefined(target!.Unit))
        {
            throw new InvalidRequestException(InvalidUnitMessage);
        }

        return new KlaraWageTypeTargetDto { Code = code, Unit = target.Unit };
    }

    private DateTime UtcNow() => _timeProvider.GetUtcNow().UtcDateTime;
}
