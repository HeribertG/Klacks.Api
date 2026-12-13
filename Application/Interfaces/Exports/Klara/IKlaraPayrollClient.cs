// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Application.DTOs.Exports.Klara;

namespace Klacks.Api.Application.Interfaces.Exports.Klara;

/// <summary>
/// Port to KLARA's public payroll API: the employee list, the addable salary items of a month and adding one salary
/// item. Never throws for a KLARA answer or a transport failure; every outcome is a KlaraCallResult. Adding is not
/// idempotent and is never repeated by the client.
/// @param employeeId - KLARA employee id from the employee list
/// @param month - Any day of the payslip month
/// @param contractId - Contract id from the addable-salary-items answer
/// @param payslipId - Payslip id from the addable-salary-items answer
/// @param quantity - The only value sent; rates and amounts are never sent
/// @param remark - Free text that lets a person find the item in KLARA
/// </summary>
public interface IKlaraPayrollClient
{
    Task<KlaraCallResult<IReadOnlyList<KlaraEmployee>>> ListEmployeesAsync(CancellationToken cancellationToken);

    Task<KlaraCallResult<KlaraAddableSalaryItems>> GetAddableSalaryItemsAsync(
        long employeeId,
        DateOnly month,
        CancellationToken cancellationToken);

    Task<KlaraCallResult<KlaraAddedSalaryItem>> AddSalaryItemAsync(
        long contractId,
        long payslipId,
        string code,
        decimal quantity,
        string remark,
        CancellationToken cancellationToken);
}
