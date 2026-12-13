// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Application.DTOs.Exports.Klara;

/// <summary>
/// Mapping of the Klacks payroll sources to KLARA codes: worked hours, surcharge hours (one code for every surcharge
/// kind, because the Klacks payroll entries carry no surcharge kind) and one target per absence id. A missing target
/// leaves that source unsent (blocking reason UnmappedWageType).
/// </summary>
public class KlaraWageTypeMappingDto
{
    public KlaraWageTypeTargetDto? BaseHours { get; set; }

    public KlaraWageTypeTargetDto? SurchargeHours { get; set; }

    public Dictionary<Guid, KlaraWageTypeTargetDto> Absences { get; set; } = [];
}
