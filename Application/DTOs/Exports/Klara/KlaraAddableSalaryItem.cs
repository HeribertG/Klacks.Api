// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Application.DTOs.Exports.Klara;

/// <summary>
/// One salary item KLARA allows to add to a payslip (a blank template).
/// </summary>
/// <param name="Code">Salary-type code to send</param>
/// <param name="EditableFields">Comma-separated value fields that may be sent (baseValue, rate, quantity, value)</param>
/// <param name="Duplicatable">Whether more than one instance may be added to the same payslip</param>
public sealed record KlaraAddableSalaryItem(
    string? Code,
    string? Name,
    string? Description,
    string? EditableFields,
    bool Duplicatable);
