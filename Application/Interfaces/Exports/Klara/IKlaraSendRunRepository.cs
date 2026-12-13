// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Domain.Models.Exports.Klara;

namespace Klacks.Api.Application.Interfaces.Exports.Klara;

/// <summary>
/// Repository of the KLARA send runs. Add and Update only stage; the caller commits through IUnitOfWork.
/// TryClaimAsync is a single conditional update in the database: it moves a Previewed run to Sending and reports
/// whether this caller won, so a run can be confirmed only once.
/// @param runId - The run to claim
/// @param sentBy - The administrator who confirmed
/// @param startedAt - UTC time of the confirmation
/// </summary>
public interface IKlaraSendRunRepository
{
    Task AddAsync(KlaraSendRun run, CancellationToken cancellationToken = default);

    Task<KlaraSendRun?> GetAsync(Guid runId, CancellationToken cancellationToken = default);

    Task<bool> TryClaimAsync(Guid runId, string sentBy, DateTime startedAt, CancellationToken cancellationToken = default);

    void Update(KlaraSendRun run);
}
