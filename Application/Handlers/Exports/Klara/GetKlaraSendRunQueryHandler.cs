// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Thin adapter: reads the per-line state of a stored KLARA send run from the run and its ledger rows.
/// </summary>
/// <param name="service">The KLARA connector service doing the work</param>
using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Application.Interfaces.Exports.Klara;
using Klacks.Api.Application.Queries.Exports.Klara;
using Klacks.Api.Infrastructure.Mediator;
using Microsoft.Extensions.Logging;

namespace Klacks.Api.Application.Handlers.Exports.Klara;

public class GetKlaraSendRunQueryHandler : BaseHandler, IRequestHandler<GetKlaraSendRunQuery, KlaraSendResultDto>
{
    private readonly IKlaraConnectorAdministrationService _service;

    public GetKlaraSendRunQueryHandler(
        IKlaraConnectorAdministrationService service,
        ILogger<GetKlaraSendRunQueryHandler> logger) : base(logger)
    {
        _service = service;
    }

    public async Task<KlaraSendResultDto> Handle(GetKlaraSendRunQuery request, CancellationToken cancellationToken)
    {
        return await ExecuteAsync(async () =>
        {
            return await _service.GetRunAsync(request.RunId, cancellationToken);
        }, "GetKlaraSendRun");
    }
}
