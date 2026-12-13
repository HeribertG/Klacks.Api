// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Thin adapter: runs the KLARA dry run (GET calls only) and stores the sendable lines as a run.
/// </summary>
/// <param name="previewService">The KLARA connector service doing the work</param>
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

public class CreateKlaraPreviewCommandHandler : BaseHandler, IRequestHandler<CreateKlaraPreviewCommand, KlaraPreviewDto>
{
    private readonly IKlaraPayrollPreviewService _previewService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CreateKlaraPreviewCommandHandler(
        IKlaraPayrollPreviewService previewService,
        IHttpContextAccessor httpContextAccessor,
        ILogger<CreateKlaraPreviewCommandHandler> logger) : base(logger)
    {
        _previewService = previewService;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<KlaraPreviewDto> Handle(CreateKlaraPreviewCommand request, CancellationToken cancellationToken)
    {
        return await ExecuteAsync(async () =>
        {
            var actor = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? KlaraConnectorConstants.UnknownActor;
            return await _previewService.PreviewAsync(request.Preview.FromDate, request.Preview.UntilDate, actor, cancellationToken);
        }, "CreateKlaraPreview");
    }
}
