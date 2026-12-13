// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Domain.Enums;

namespace Klacks.Api.Application.DTOs.Exports.Klara;

/// <summary>
/// The KLARA connector settings as the client sees them. The API key is write-only: only whether one is stored.
/// </summary>
/// <param name="ApiKeySet">True when an API key is stored</param>
/// <param name="EmployeeNumberField">The KLARA field compared with the Klacks IdNumber; null when not chosen yet</param>
/// <param name="Mapping">Klacks source to KLARA code and unit</param>
/// <param name="BaseUrl">The fixed KLARA address, for display only</param>
public class KlaraConnectorSettingsDto
{
    public bool ApiKeySet { get; set; }

    public KlaraEmployeeNumberField? EmployeeNumberField { get; set; }

    public KlaraWageTypeMappingDto Mapping { get; set; } = new();

    public string BaseUrl { get; set; } = string.Empty;
}
