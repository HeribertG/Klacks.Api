// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Infrastructure.Services.Exports.Klara;

/// <summary>
/// The value fields of a KLARA salary item as Klacks sends them: only the quantity, never base value, rate or amount.
/// </summary>
/// <param name="Quantity">GUI "Quantity" value in KLARA</param>
public sealed record KlaraSalaryItemValuesBody(decimal Quantity);
