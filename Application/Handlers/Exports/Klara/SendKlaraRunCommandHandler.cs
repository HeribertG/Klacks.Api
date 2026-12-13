// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Thin adapter: sends a confirmed KLARA dry run.
/// </summary>
/// <param name="sendService">The KLARA connector service doing the work</param>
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

public class SendKlaraRunCommandHandler : BaseHandler, IRequestHandler<SendKlaraRunCommand, KlaraSendResultDto>
{
    private readonly IKlaraPayrollSendService _sendService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public SendKlaraRunCommandHandler(
        IKlaraPayrollSendService sendService,
        IHttpContextAccessor httpContextAccessor,
        ILogger<SendKlaraRunCommandHandler> logger) : base(logger)
    {
        _sendService = sendService;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<KlaraSendResultDto> Handle(SendKlaraRunCommand request, CancellationToken cancellationToken)
    {
        return await ExecuteAsync(async () =>
        {
            var actor = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? KlaraConnectorConstants.UnknownActor;
            return await _sendService.SendAsync(request.Send, actor, cancellationToken);
        }, "SendKlaraRun");
    }
}
