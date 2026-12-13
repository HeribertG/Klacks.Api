// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Thin adapter: clears an uncertain KLARA ledger row after an administrator checked KLARA, with a mandatory note.
/// </summary>
/// <param name="service">The KLARA connector service doing the work</param>
/// <param name="httpContextAccessor">Supplies the acting administrator</param>
using System.Security.Claims;
using Klacks.Api.Application.Constants;
using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Application.Interfaces.Exports.Klara;
using Klacks.Api.Application.Commands.Exports.Klara;
using Klacks.Api.Infrastructure.Mediator;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Http;

namespace Klacks.Api.Application.Handlers.Exports.Klara;

public class ResolveKlaraLedgerEntryCommandHandler : BaseHandler, IRequestHandler<ResolveKlaraLedgerEntryCommand, KlaraLedgerEntryDto>
{
    private readonly IKlaraConnectorAdministrationService _service;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ResolveKlaraLedgerEntryCommandHandler(
        IKlaraConnectorAdministrationService service,
        IHttpContextAccessor httpContextAccessor,
        ILogger<ResolveKlaraLedgerEntryCommandHandler> logger) : base(logger)
    {
        _service = service;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<KlaraLedgerEntryDto> Handle(ResolveKlaraLedgerEntryCommand request, CancellationToken cancellationToken)
    {
        return await ExecuteAsync(async () =>
        {
            var actor = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? KlaraConnectorConstants.UnknownActor;
            return await _service.ResolveLedgerEntryAsync(request.EntryId, request.Resolution, actor, cancellationToken);
        }, "ResolveKlaraLedgerEntry");
    }
}
