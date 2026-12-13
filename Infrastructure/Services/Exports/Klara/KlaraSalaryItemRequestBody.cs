// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Infrastructure.Services.Exports.Klara;

/// <summary>
/// Request body of KLARA's add-salary-item call (PayslipSalaryItemRequest).
/// </summary>
/// <param name="Code">Salary-type code from the addable salary items</param>
/// <param name="SalaryItemValues">Only the quantity</param>
/// <param name="Remark">Free text (max 1024) that lets a person find the item in KLARA</param>
public sealed record KlaraSalaryItemRequestBody(string Code, KlaraSalaryItemValuesBody SalaryItemValues, string Remark);
