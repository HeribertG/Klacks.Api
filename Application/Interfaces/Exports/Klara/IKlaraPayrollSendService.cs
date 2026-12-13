// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Application.DTOs.Exports.Klara;

namespace Klacks.Api.Application.Interfaces.Exports.Klara;

/// <summary>
/// Sends a confirmed KLARA dry run: each planned line once, sequentially, with a ledger row committed before each POST.
/// @param request - Run id, plan hash and the explicit confirmation
/// @param actor - The administrator who confirmed
/// </summary>
public interface IKlaraPayrollSendService
{
    Task<KlaraSendResultDto> SendAsync(KlaraSendRequest request, string actor, CancellationToken cancellationToken = default);
}
