// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Infrastructure.Mediator;

namespace Klacks.Api.Application.Queries.Exports.Klara;

/// <summary>
/// Reads the KLARA connector settings; the API key only as a flag.
/// </summary>
public record GetKlaraConnectorSettingsQuery() : IRequest<KlaraConnectorSettingsDto>;
