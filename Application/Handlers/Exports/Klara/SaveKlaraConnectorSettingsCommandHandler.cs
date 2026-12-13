// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Thin adapter: saves the KLARA connector settings (key write-only, number field, mapping).
/// </summary>
/// <param name="service">The KLARA connector service doing the work</param>
using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Application.Interfaces.Exports.Klara;
using Klacks.Api.Application.Commands.Exports.Klara;
using Klacks.Api.Infrastructure.Mediator;
using Microsoft.Extensions.Logging;

namespace Klacks.Api.Application.Handlers.Exports.Klara;

public class SaveKlaraConnectorSettingsCommandHandler : BaseHandler, IRequestHandler<SaveKlaraConnectorSettingsCommand, KlaraConnectorSettingsDto>
{
    private readonly IKlaraConnectorAdministrationService _service;

    public SaveKlaraConnectorSettingsCommandHandler(
        IKlaraConnectorAdministrationService service,
        ILogger<SaveKlaraConnectorSettingsCommandHandler> logger) : base(logger)
    {
        _service = service;
    }

    public async Task<KlaraConnectorSettingsDto> Handle(SaveKlaraConnectorSettingsCommand request, CancellationToken cancellationToken)
    {
        return await ExecuteAsync(async () =>
        {
            return await _service.SaveSettingsAsync(request.Settings, cancellationToken);
        }, "SaveKlaraConnectorSettings");
    }
}
