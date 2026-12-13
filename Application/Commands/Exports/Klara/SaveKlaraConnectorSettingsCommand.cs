// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Infrastructure.Mediator;

namespace Klacks.Api.Application.Commands.Exports.Klara;

/// <summary>
/// Saves the KLARA connector settings (key write-only, number field, mapping).
/// </summary>
public record SaveKlaraConnectorSettingsCommand(KlaraConnectorSettingsUpdateRequest Settings) : IRequest<KlaraConnectorSettingsDto>;
