// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Thin adapter: reads the KLARA connector settings; the API key only as a flag.
/// </summary>
/// <param name="service">The KLARA connector service doing the work</param>
using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Application.Interfaces.Exports.Klara;
using Klacks.Api.Application.Queries.Exports.Klara;
using Klacks.Api.Infrastructure.Mediator;
using Microsoft.Extensions.Logging;

namespace Klacks.Api.Application.Handlers.Exports.Klara;

public class GetKlaraConnectorSettingsQueryHandler : BaseHandler, IRequestHandler<GetKlaraConnectorSettingsQuery, KlaraConnectorSettingsDto>
{
    private readonly IKlaraConnectorAdministrationService _service;

    public GetKlaraConnectorSettingsQueryHandler(
        IKlaraConnectorAdministrationService service,
        ILogger<GetKlaraConnectorSettingsQueryHandler> logger) : base(logger)
    {
        _service = service;
    }

    public async Task<KlaraConnectorSettingsDto> Handle(GetKlaraConnectorSettingsQuery request, CancellationToken cancellationToken)
    {
        return await ExecuteAsync(async () =>
        {
            return await _service.GetSettingsAsync(cancellationToken);
        }, "GetKlaraConnectorSettings");
    }
}
