// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Application.DTOs.Exports.Klara;

/// <summary>
/// KLARA's answer to adding a salary item.
/// </summary>
/// <param name="Id">Server-assigned id of the added salary item</param>
/// <param name="Code">Salary-type code of the added item</param>
public sealed record KlaraAddedSalaryItem(long? Id, string? Code);
