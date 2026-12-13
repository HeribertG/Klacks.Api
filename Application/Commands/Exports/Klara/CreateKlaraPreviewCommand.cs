// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Infrastructure.Mediator;

namespace Klacks.Api.Application.Commands.Exports.Klara;

/// <summary>
/// Runs the KLARA dry run (GET calls only) and stores the sendable lines as a run.
/// </summary>
public record CreateKlaraPreviewCommand(KlaraPreviewRequest Preview) : IRequest<KlaraPreviewDto>;
