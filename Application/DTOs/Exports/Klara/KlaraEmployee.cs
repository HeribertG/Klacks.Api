// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Application.DTOs.Exports.Klara;

/// <summary>
/// One entry of KLARA's employee short-info list, as far as the connector reads it. Only kept in memory during a run;
/// only the id of a matched employee is stored.
/// </summary>
/// <param name="Id">KLARA employee id, used as employeeId in the payroll calls</param>
/// <param name="EmployeeNumber">Company-assigned employee number (free text)</param>
/// <param name="PersonnelNumber">Personnel number (free text)</param>
/// <param name="Status">Contract status: ACTIVE, INACTIVE or DRAFT</param>
public sealed record KlaraEmployee(
    long Id,
    string? FirstName,
    string? LastName,
    string? EmployeeNumber,
    string? PersonnelNumber,
    string? Status);
