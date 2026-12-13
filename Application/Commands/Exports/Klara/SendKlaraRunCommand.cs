// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Infrastructure.Mediator;

namespace Klacks.Api.Application.Commands.Exports.Klara;

/// <summary>
/// Sends a confirmed KLARA dry run.
/// </summary>
public record SendKlaraRunCommand(KlaraSendRequest Send) : IRequest<KlaraSendResultDto>;
