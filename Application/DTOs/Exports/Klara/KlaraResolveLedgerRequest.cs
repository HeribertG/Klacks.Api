// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Application.DTOs.Exports.Klara;

/// <summary>
/// Clears an uncertain (or interrupted pending) ledger row after an administrator checked the payslip in KLARA.
/// </summary>
/// <param name="FoundInKlara">True: the item exists (ResolvedSent, stays blocking). False: it does not (ResolvedNotSent,
/// the line may be sent again)</param>
/// <param name="Note">Mandatory note what was checked</param>
public class KlaraResolveLedgerRequest
{
    public bool FoundInKlara { get; set; }

    public string Note { get; set; } = string.Empty;
}
