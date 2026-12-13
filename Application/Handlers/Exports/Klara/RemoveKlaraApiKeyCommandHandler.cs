// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Thin adapter: removes the stored KLARA API key.
/// </summary>
/// <param name="service">The KLARA connector service doing the work</param>
using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Application.Interfaces.Exports.Klara;
using Klacks.Api.Application.Commands.Exports.Klara;
using Klacks.Api.Infrastructure.Mediator;
using Microsoft.Extensions.Logging;

namespace Klacks.Api.Application.Handlers.Exports.Klara;

public class RemoveKlaraApiKeyCommandHandler : BaseHandler, IRequestHandler<RemoveKlaraApiKeyCommand, KlaraConnectorSettingsDto>
{
    private readonly IKlaraConnectorAdministrationService _service;

    public RemoveKlaraApiKeyCommandHandler(
        IKlaraConnectorAdministrationService service,
        ILogger<RemoveKlaraApiKeyCommandHandler> logger) : base(logger)
    {
        _service = service;
    }

    public async Task<KlaraConnectorSettingsDto> Handle(RemoveKlaraApiKeyCommand request, CancellationToken cancellationToken)
    {
        return await ExecuteAsync(async () =>
        {
            return await _service.RemoveApiKeyAsync(cancellationToken);
        }, "RemoveKlaraApiKey");
    }
}
