// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Application.DTOs.Exports.Klara;

/// <summary>
/// KLARA's answer to the addable-salary-items call: the resolved contract and editable payslip of the month and the
/// salary items that may be added to it.
/// </summary>
/// <param name="ContractId">The employee's main (latest) contract, as KLARA resolves it</param>
/// <param name="PayslipId">The editable payslip of the month</param>
/// <param name="PeriodFrom">First day of the resolved payslip's month</param>
public sealed record KlaraAddableSalaryItems(
    long EmployeeId,
    long ContractId,
    long PayslipId,
    DateTime? PeriodFrom,
    IReadOnlyList<KlaraAddableSalaryItem>? SalaryItems);
