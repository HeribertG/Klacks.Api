// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Domain.Enums;

namespace Klacks.Api.Application.Interfaces.Exports.Klara;

/// <summary>
/// Reads and stages the KLARA connector settings (API key, number field, wage type mapping). The key is stored
/// encrypted and is read in clear only by the KLARA HTTP client; writes are staged and committed by the caller.
/// @param apiKey - The new key in clear; encrypted before it is staged
/// @param field - The KLARA field compared with the Klacks IdNumber
/// @param mapping - Klacks source to KLARA code and unit, stored as JSON
/// </summary>
public interface IKlaraConnectorSettingsStore
{
    Task<KlaraConnectorConfiguration> GetConfigurationAsync(CancellationToken cancellationToken = default);

    /// <summary>The decrypted key, for the KLARA HTTP client only. Never return it to a client or write it to a log.</summary>
    Task<string?> GetApiKeyAsync(CancellationToken cancellationToken = default);

    Task StageApiKeyAsync(string apiKey);

    Task StageApiKeyRemovalAsync();

    Task StageEmployeeNumberFieldAsync(KlaraEmployeeNumberField field);

    Task StageMappingAsync(KlaraWageTypeMappingDto mapping);
}
