// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Domain.Enums;
using Klacks.Api.Domain.Models.Exports.Klara;

namespace Klacks.Api.Application.Interfaces.Exports.Klara;

/// <summary>
/// Repository of the KLARA send ledger. Add and Update only stage; the send service commits each row on its own, before
/// and after the POST.
/// @param clientIds - The persons to look up
/// @param fromMonth - First month (first day) to look up
/// @param untilMonth - Last month (first day) to look up
/// </summary>
public interface IKlaraSendLedgerRepository
{
    Task AddAsync(KlaraSendLedgerEntry entry, CancellationToken cancellationToken = default);

    void Update(KlaraSendLedgerEntry entry);

    Task<KlaraSendLedgerEntry?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Rows in a blocking state (Pending, Sent, Uncertain, ResolvedSent) of these persons and months.</summary>
    Task<List<KlaraSendLedgerEntry>> GetBlockingAsync(
        IReadOnlyCollection<Guid> clientIds,
        DateOnly fromMonth,
        DateOnly untilMonth,
        CancellationToken cancellationToken = default);

    /// <summary>Every row of one send run, oldest attempt first.</summary>
    Task<List<KlaraSendLedgerEntry>> GetByRunAsync(Guid runId, CancellationToken cancellationToken = default);

    /// <summary>Rows whose outcome is unknown: Uncertain and Pending.</summary>
    Task<List<KlaraSendLedgerEntry>> GetOpenAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Clears one ledger row in a single conditional update that commits at once: it only succeeds while the row is
    /// still live and in the expected state, so two administrators clearing the same row cannot both win.
    /// </summary>
    /// <returns>True when this call changed the row</returns>
    Task<bool> TryResolveAsync(
        Guid id,
        KlaraLedgerState expected,
        KlaraLedgerState target,
        string resolvedBy,
        DateTime resolvedAt,
        string note,
        CancellationToken cancellationToken = default);
}
