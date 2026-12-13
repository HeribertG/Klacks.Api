// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Infrastructure.Mediator;

namespace Klacks.Api.Application.Queries.Exports.Klara;

/// <summary>
/// Tests the KLARA connection by reading the employee list only.
/// </summary>
public record TestKlaraConnectionQuery() : IRequest<KlaraConnectionTestResultDto>;
