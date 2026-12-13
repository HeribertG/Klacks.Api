// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Thin adapter: tests the KLARA connection by reading the employee list only.
/// </summary>
/// <param name="service">The KLARA connector service doing the work</param>
using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Application.Interfaces.Exports.Klara;
using Klacks.Api.Application.Queries.Exports.Klara;
using Klacks.Api.Infrastructure.Mediator;
using Microsoft.Extensions.Logging;

namespace Klacks.Api.Application.Handlers.Exports.Klara;

public class TestKlaraConnectionQueryHandler : BaseHandler, IRequestHandler<TestKlaraConnectionQuery, KlaraConnectionTestResultDto>
{
    private readonly IKlaraConnectorAdministrationService _service;

    public TestKlaraConnectionQueryHandler(
        IKlaraConnectorAdministrationService service,
        ILogger<TestKlaraConnectionQueryHandler> logger) : base(logger)
    {
        _service = service;
    }

    public async Task<KlaraConnectionTestResultDto> Handle(TestKlaraConnectionQuery request, CancellationToken cancellationToken)
    {
        return await ExecuteAsync(async () =>
        {
            return await _service.TestConnectionAsync(cancellationToken);
        }, "TestKlaraConnection");
    }
}
