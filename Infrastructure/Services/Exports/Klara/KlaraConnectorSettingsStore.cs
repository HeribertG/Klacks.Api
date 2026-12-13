// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Settings-table store of the KLARA connector: KLARA_API_KEY (encrypted through ISettingsEncryptionService, listed as
/// sensitive and server-only, so the generic settings endpoints only ever return a mask), KLARA_EMPLOYEE_NUMBER_FIELD
/// (enum name) and KLARA_WAGE_TYPE_MAPPING (JSON). Writes are staged on the shared context and committed by the caller.
/// Removing the key stores an empty value. A mapping that cannot be parsed is reported as MappingInvalid instead of
/// being treated as empty, so a damaged mapping never silently sends nothing or something else.
/// </summary>
/// <param name="settingsRepository">Reads and stages the setting rows</param>
/// <param name="encryptionService">Encrypts the key for storage and decrypts it for the HTTP client</param>
using System.Text.Json;
using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Application.Interfaces;
using Klacks.Api.Application.Interfaces.Exports.Klara;
using Klacks.Api.Domain.Enums;
using Klacks.Api.Domain.Interfaces.Settings;
using SettingKey = Klacks.Api.Application.Constants.Settings;

namespace Klacks.Api.Infrastructure.Services.Exports.Klara;

public class KlaraConnectorSettingsStore : IKlaraConnectorSettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly string[] ConfigurationKeys =
    [
        SettingKey.KLARA_API_KEY,
        SettingKey.KLARA_EMPLOYEE_NUMBER_FIELD,
        SettingKey.KLARA_WAGE_TYPE_MAPPING,
    ];

    private readonly ISettingsRepository _settingsRepository;
    private readonly ISettingsEncryptionService _encryptionService;
    private readonly ILogger<KlaraConnectorSettingsStore> _logger;

    public KlaraConnectorSettingsStore(
        ISettingsRepository settingsRepository,
        ISettingsEncryptionService encryptionService,
        ILogger<KlaraConnectorSettingsStore> logger)
    {
        _settingsRepository = settingsRepository;
        _encryptionService = encryptionService;
        _logger = logger;
    }

    public async Task<KlaraConnectorConfiguration> GetConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var values = await _settingsRepository.GetSettingsByTypesAsync(ConfigurationKeys, cancellationToken);

        var apiKeySet = !string.IsNullOrEmpty(values.GetValueOrDefault(SettingKey.KLARA_API_KEY));
        var field = ParseField(values.GetValueOrDefault(SettingKey.KLARA_EMPLOYEE_NUMBER_FIELD));
        var (mapping, invalid) = ParseMapping(values.GetValueOrDefault(SettingKey.KLARA_WAGE_TYPE_MAPPING));

        return new KlaraConnectorConfiguration(apiKeySet, field, mapping, invalid);
    }

    public async Task<string?> GetApiKeyAsync(CancellationToken cancellationToken = default)
    {
        var setting = await _settingsRepository.GetSettingNoTracking(SettingKey.KLARA_API_KEY);
        if (string.IsNullOrEmpty(setting?.Value))
        {
            return null;
        }

        var key = _encryptionService.ProcessForReading(SettingKey.KLARA_API_KEY, setting.Value);
        return string.IsNullOrEmpty(key) ? null : key;
    }

    public Task StageApiKeyAsync(string apiKey)
    {
        return _settingsRepository.UpsertSettingAsync(SettingKey.KLARA_API_KEY, _encryptionService.ProcessForStorage(SettingKey.KLARA_API_KEY, apiKey));
    }

    public Task StageApiKeyRemovalAsync()
    {
        return _settingsRepository.UpsertSettingAsync(SettingKey.KLARA_API_KEY, string.Empty);
    }

    public Task StageEmployeeNumberFieldAsync(KlaraEmployeeNumberField field)
    {
        return _settingsRepository.UpsertSettingAsync(SettingKey.KLARA_EMPLOYEE_NUMBER_FIELD, field.ToString());
    }

    public Task StageMappingAsync(KlaraWageTypeMappingDto mapping)
    {
        return _settingsRepository.UpsertSettingAsync(SettingKey.KLARA_WAGE_TYPE_MAPPING, JsonSerializer.Serialize(mapping, JsonOptions));
    }

    private static KlaraEmployeeNumberField? ParseField(string? value)
    {
        return Enum.TryParse<KlaraEmployeeNumberField>(value, ignoreCase: true, out var field)
               && Enum.IsDefined(field)
            ? field
            : null;
    }

    private (KlaraWageTypeMappingDto Mapping, bool Invalid) ParseMapping(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return (new KlaraWageTypeMappingDto(), false);
        }

        try
        {
            var mapping = JsonSerializer.Deserialize<KlaraWageTypeMappingDto>(value, JsonOptions);
            return mapping is null ? (new KlaraWageTypeMappingDto(), true) : (mapping, false);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "The stored KLARA wage type mapping cannot be parsed.");
            return (new KlaraWageTypeMappingDto(), true);
        }
    }
}
