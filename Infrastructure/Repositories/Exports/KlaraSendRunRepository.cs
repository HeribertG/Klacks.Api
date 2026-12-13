// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// EF Core repository of the KLARA send runs. TryClaimAsync is one conditional UPDATE (Previewed to Sending) straight in
/// the database, so two confirmations of the same run cannot both win.
/// </summary>
/// <param name="context">The shared scoped database context</param>
using Klacks.Api.Application.Interfaces.Exports.Klara;
using Klacks.Api.Domain.Enums;
using Klacks.Api.Domain.Models.Exports.Klara;
using Klacks.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Klacks.Api.Infrastructure.Repositories.Exports;

public class KlaraSendRunRepository : IKlaraSendRunRepository
{
    private readonly DataBaseContext _context;

    public KlaraSendRunRepository(DataBaseContext context)
    {
        _context = context;
    }

    public async Task AddAsync(KlaraSendRun run, CancellationToken cancellationToken = default)
    {
        run.Id = run.Id == Guid.Empty ? Guid.NewGuid() : run.Id;
        await _context.KlaraSendRun.AddAsync(run, cancellationToken);
    }

    public Task<KlaraSendRun?> GetAsync(Guid runId, CancellationToken cancellationToken = default)
    {
        return _context.KlaraSendRun.FirstOrDefaultAsync(r => r.Id == runId, cancellationToken);
    }

    public async Task<bool> TryClaimAsync(
        Guid runId,
        string sentBy,
        DateTime startedAt,
        CancellationToken cancellationToken = default)
    {
        var actor = _context.CurrentAuditActorName();
        var affected = await _context.KlaraSendRun
            .IgnoreQueryFilters()
            .Where(r => r.Id == runId && !r.IsDeleted && r.State == KlaraSendRunState.Previewed)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(r => r.State, KlaraSendRunState.Sending)
                    .SetProperty(r => r.SentBy, sentBy)
                    .SetProperty(r => r.SendStartedAt, startedAt)
                    .SetProperty(r => r.UpdateTime, startedAt)
                    .SetProperty(r => r.CurrentUserUpdated, actor),
                cancellationToken);

        return affected == 1;
    }

    public void Update(KlaraSendRun run)
    {
        _context.KlaraSendRun.Update(run);
    }
}
