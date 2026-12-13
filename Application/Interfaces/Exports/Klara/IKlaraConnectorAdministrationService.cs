// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Application.DTOs.Exports.Klara;

namespace Klacks.Api.Application.Interfaces.Exports.Klara;

/// <summary>
/// Administration of the KLARA connector: settings (write-only key, number field, mapping), the connection test (reads
/// only the employee list), the open ledger rows, the per-line state of a stored run and clearing an uncertain row with
/// a mandatory note.
/// @param runId - The send run to read
/// @param request - The settings to save; a null or empty key keeps the stored one
/// @param entryId - The ledger row to clear
/// @param resolution - Whether the item was found in KLARA, and the note
/// @param actor - The administrator who clears the row
/// </summary>
public interface IKlaraConnectorAdministrationService
{
    Task<KlaraConnectorSettingsDto> GetSettingsAsync(CancellationToken cancellationToken = default);

    Task<KlaraConnectorSettingsDto> SaveSettingsAsync(KlaraConnectorSettingsUpdateRequest request, CancellationToken cancellationToken = default);

    Task<KlaraConnectorSettingsDto> RemoveApiKeyAsync(CancellationToken cancellationToken = default);

    Task<KlaraConnectionTestResultDto> TestConnectionAsync(CancellationToken cancellationToken = default);

    Task<List<KlaraLedgerEntryDto>> ListOpenLedgerEntriesAsync(CancellationToken cancellationToken = default);

    Task<KlaraSendResultDto> GetRunAsync(Guid runId, CancellationToken cancellationToken = default);

    Task<KlaraLedgerEntryDto> ResolveLedgerEntryAsync(
        Guid entryId,
        KlaraResolveLedgerRequest resolution,
        string actor,
        CancellationToken cancellationToken = default);
}
