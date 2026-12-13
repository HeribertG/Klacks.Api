// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Thin adapter: lists the KLARA ledger rows whose outcome is unknown (Uncertain, Pending).
/// </summary>
/// <param name="service">The KLARA connector service doing the work</param>
using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Application.Interfaces.Exports.Klara;
using Klacks.Api.Application.Queries.Exports.Klara;
using Klacks.Api.Infrastructure.Mediator;
using Microsoft.Extensions.Logging;

namespace Klacks.Api.Application.Handlers.Exports.Klara;

public class ListOpenKlaraLedgerEntriesQueryHandler : BaseHandler, IRequestHandler<ListOpenKlaraLedgerEntriesQuery, List<KlaraLedgerEntryDto>>
{
    private readonly IKlaraConnectorAdministrationService _service;

    public ListOpenKlaraLedgerEntriesQueryHandler(
        IKlaraConnectorAdministrationService service,
        ILogger<ListOpenKlaraLedgerEntriesQueryHandler> logger) : base(logger)
    {
        _service = service;
    }

    public async Task<List<KlaraLedgerEntryDto>> Handle(ListOpenKlaraLedgerEntriesQuery request, CancellationToken cancellationToken)
    {
        return await ExecuteAsync(async () =>
        {
            return await _service.ListOpenLedgerEntriesAsync(cancellationToken);
        }, "ListOpenKlaraLedgerEntries");
    }
}
