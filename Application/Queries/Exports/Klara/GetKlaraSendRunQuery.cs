// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Infrastructure.Mediator;

namespace Klacks.Api.Application.Queries.Exports.Klara;

/// <summary>
/// Reads the per-line state of a stored KLARA send run.
/// </summary>
/// <param name="RunId">The run returned by the dry run</param>
public record GetKlaraSendRunQuery(Guid RunId) : IRequest<KlaraSendResultDto>;
