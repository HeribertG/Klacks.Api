// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Domain.Enums;

namespace Klacks.Api.Application.DTOs.Exports.Klara;

/// <summary>
/// Saves the KLARA connector settings.
/// </summary>
/// <param name="ApiKey">New API key; null or empty keeps the stored key (use the delete endpoint to remove it)</param>
/// <param name="EmployeeNumberField">The KLARA field compared with the Klacks IdNumber</param>
/// <param name="Mapping">Klacks source to KLARA code and unit</param>
public class KlaraConnectorSettingsUpdateRequest
{
    public string? ApiKey { get; set; }

    public KlaraEmployeeNumberField EmployeeNumberField { get; set; }

    public KlaraWageTypeMappingDto Mapping { get; set; } = new();
}
