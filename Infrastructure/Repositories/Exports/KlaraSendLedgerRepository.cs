// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// EF Core repository of the KLARA send ledger. Add and Update only stage; the send service commits each row on its own.
/// TryResolveAsync is the exception: a conditional update that commits immediately.
/// </summary>
/// <param name="context">The shared scoped database context</param>
using Klacks.Api.Application.Interfaces.Exports.Klara;
using Klacks.Api.Domain.Enums;
using Klacks.Api.Domain.Models.Exports.Klara;
using Klacks.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Klacks.Api.Infrastructure.Repositories.Exports;

public class KlaraSendLedgerRepository : IKlaraSendLedgerRepository
{
    private readonly DataBaseContext _context;

    public KlaraSendLedgerRepository(DataBaseContext context)
    {
        _context = context;
    }

    public async Task AddAsync(KlaraSendLedgerEntry entry, CancellationToken cancellationToken = default)
    {
        entry.Id = entry.Id == Guid.Empty ? Guid.NewGuid() : entry.Id;
        await _context.KlaraSendLedgerEntry.AddAsync(entry, cancellationToken);
    }

    public void Update(KlaraSendLedgerEntry entry)
    {
        _context.KlaraSendLedgerEntry.Update(entry);
    }

    public Task<KlaraSendLedgerEntry?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _context.KlaraSendLedgerEntry.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public Task<List<KlaraSendLedgerEntry>> GetBlockingAsync(
        IReadOnlyCollection<Guid> clientIds,
        DateOnly fromMonth,
        DateOnly untilMonth,
        CancellationToken cancellationToken = default)
    {
        var ids = clientIds.ToList();
        var states = KlaraSendLedgerEntry.BlockingStates.ToList();

        return _context.KlaraSendLedgerEntry
            .AsNoTracking()
            .Where(e => ids.Contains(e.ClientId)
                && e.Month >= fromMonth
                && e.Month <= untilMonth
                && states.Contains(e.State))
            .ToListAsync(cancellationToken);
    }

    public Task<List<KlaraSendLedgerEntry>> GetByRunAsync(Guid runId, CancellationToken cancellationToken = default)
    {
        return _context.KlaraSendLedgerEntry
            .AsNoTracking()
            .Where(e => e.RunId == runId)
            .OrderBy(e => e.AttemptedAt)
            .ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<List<KlaraSendLedgerEntry>> GetOpenAsync(CancellationToken cancellationToken = default)
    {
        return _context.KlaraSendLedgerEntry
            .AsNoTracking()
            .Where(e => e.State == KlaraLedgerState.Uncertain || e.State == KlaraLedgerState.Pending)
            .OrderBy(e => e.AttemptedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> TryResolveAsync(
        Guid id,
        KlaraLedgerState expected,
        KlaraLedgerState target,
        string resolvedBy,
        DateTime resolvedAt,
        string note,
        CancellationToken cancellationToken = default)
    {
        var actor = _context.CurrentAuditActorName();
        var affected = await _context.KlaraSendLedgerEntry
            .IgnoreQueryFilters()
            .Where(e => e.Id == id && !e.IsDeleted && e.State == expected)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(e => e.State, target)
                    .SetProperty(e => e.ResolvedBy, resolvedBy)
                    .SetProperty(e => e.ResolvedAt, resolvedAt)
                    .SetProperty(e => e.ResolutionNote, note)
                    .SetProperty(e => e.UpdateTime, resolvedAt)
                    .SetProperty(e => e.CurrentUserUpdated, actor),
                cancellationToken);

        return affected == 1;
    }
}
