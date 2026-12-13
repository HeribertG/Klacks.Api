// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Domain.Enums;

namespace Klacks.Api.Application.Services.Exports.Klara;

/// <summary>
/// Result of matching a Klacks person against the KLARA employee list.
/// </summary>
/// <param name="Employee">The single exact hit, also when it is not active; null when none or several matched</param>
/// <param name="BlockReason">None when the person can be sent</param>
/// <param name="Detail">Explanation for a block (e.g. the KLARA status)</param>
public sealed record KlaraEmployeeMatch(KlaraEmployee? Employee, KlaraLineBlockReason BlockReason, string? Detail);
