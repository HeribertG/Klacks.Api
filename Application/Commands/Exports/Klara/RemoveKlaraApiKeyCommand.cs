// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Infrastructure.Mediator;

namespace Klacks.Api.Application.Commands.Exports.Klara;

/// <summary>
/// Removes the stored KLARA API key.
/// </summary>
public record RemoveKlaraApiKeyCommand() : IRequest<KlaraConnectorSettingsDto>;
