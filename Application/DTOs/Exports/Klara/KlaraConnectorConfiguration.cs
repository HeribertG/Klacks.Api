// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Domain.Enums;

namespace Klacks.Api.Application.DTOs.Exports.Klara;

/// <summary>
/// The stored KLARA connector configuration without the key itself.
/// </summary>
/// <param name="ApiKeySet">True when an API key is stored</param>
/// <param name="EmployeeNumberField">Chosen KLARA number field, null when not chosen</param>
/// <param name="Mapping">Parsed mapping; empty when none is stored</param>
/// <param name="MappingInvalid">True when a stored mapping could not be parsed</param>
public sealed record KlaraConnectorConfiguration(
    bool ApiKeySet,
    KlaraEmployeeNumberField? EmployeeNumberField,
    KlaraWageTypeMappingDto Mapping,
    bool MappingInvalid);
