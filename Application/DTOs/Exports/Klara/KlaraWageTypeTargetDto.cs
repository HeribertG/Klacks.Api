// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Domain.Enums;

namespace Klacks.Api.Application.DTOs.Exports.Klara;

/// <summary>
/// The KLARA salary-type code a Klacks source is sent to, with the unit the administrator declares for that code.
/// KLARA itself reports no unit per code, so the unit check runs only against this declaration.
/// </summary>
/// <param name="Code">KLARA salary-type code (tenant specific)</param>
/// <param name="Unit">Hours or Days</param>
public class KlaraWageTypeTargetDto
{
    public string Code { get; set; } = string.Empty;

    public PayrollQuantityUnit Unit { get; set; } = PayrollQuantityUnit.Hours;
}
