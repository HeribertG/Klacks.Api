// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Application.DTOs.Exports.Klara;

namespace Klacks.Api.Application.Interfaces.Exports.Klara;

/// <summary>
/// The KLARA dry run: builds the lines of whole calendar months, checks them against the ledger and, with GET calls
/// only, against KLARA, and stores the sendable lines as a run to be confirmed.
/// @param from - First day of a month
/// @param until - Last day of a month
/// @param actor - The administrator who requested the dry run
/// </summary>
public interface IKlaraPayrollPreviewService
{
    Task<KlaraPreviewDto> PreviewAsync(DateOnly from, DateOnly until, string actor, CancellationToken cancellationToken = default);
}
