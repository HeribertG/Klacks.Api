// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// KLARA payroll connector (KLARA public API, https://api.klara.ch). Every action requires CanSendPayrollToKlara
/// (Admin only) and is blocked on the public Playground. Settings: the API key is write-only. Sending is two-step and
/// manual: the dry run (POST preview, GET calls to KLARA only) stores a run, and POST send needs that run id, its plan
/// hash and Confirmed = true; it sends each line once and records it in the send ledger. GET run/{runId} reads the
/// per-line state of a run back from the ledger, for example after the send request failed. Uncertain ledger rows are
/// listed and cleared by an administrator with a note. Nothing here runs automatically.
/// </summary>
using Klacks.Api.Application.Commands.Exports.Klara;
using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Application.Queries.Exports.Klara;
using Klacks.Api.Domain.Constants;
using Klacks.Api.Infrastructure.Mediator;
using Klacks.Api.Presentation.Filters;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Klacks.Api.Presentation.Controllers.UserBackend.Exports;

[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Policy = AuthorizationPolicies.RequireKlaraPayrollConnector)]
[BlockedOnPlayground]
public class KlaraConnectorController : BaseController
{
    private readonly IMediator _mediator;

    public KlaraConnectorController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("settings")]
    public async Task<ActionResult<KlaraConnectorSettingsDto>> GetSettings(CancellationToken cancellationToken)
    {
        return Ok(await _mediator.Send(new GetKlaraConnectorSettingsQuery(), cancellationToken));
    }

    [HttpPut("settings")]
    public async Task<ActionResult<KlaraConnectorSettingsDto>> SaveSettings(
        [FromBody] KlaraConnectorSettingsUpdateRequest settings,
        CancellationToken cancellationToken)
    {
        return Ok(await _mediator.Send(new SaveKlaraConnectorSettingsCommand(settings), cancellationToken));
    }

    [HttpDelete("api-key")]
    public async Task<ActionResult<KlaraConnectorSettingsDto>> RemoveApiKey(CancellationToken cancellationToken)
    {
        return Ok(await _mediator.Send(new RemoveKlaraApiKeyCommand(), cancellationToken));
    }

    [HttpPost("test-connection")]
    public async Task<ActionResult<KlaraConnectionTestResultDto>> TestConnection(CancellationToken cancellationToken)
    {
        return Ok(await _mediator.Send(new TestKlaraConnectionQuery(), cancellationToken));
    }

    [HttpPost("preview")]
    public async Task<ActionResult<KlaraPreviewDto>> Preview(
        [FromBody] KlaraPreviewRequest preview,
        CancellationToken cancellationToken)
    {
        return Ok(await _mediator.Send(new CreateKlaraPreviewCommand(preview), cancellationToken));
    }

    [HttpPost("send")]
    public async Task<ActionResult<KlaraSendResultDto>> Send(
        [FromBody] KlaraSendRequest send,
        CancellationToken cancellationToken)
    {
        return Ok(await _mediator.Send(new SendKlaraRunCommand(send), cancellationToken));
    }

    [HttpGet("run/{runId:guid}")]
    public async Task<ActionResult<KlaraSendResultDto>> GetRun(Guid runId, CancellationToken cancellationToken)
    {
        return Ok(await _mediator.Send(new GetKlaraSendRunQuery(runId), cancellationToken));
    }

    [HttpGet("ledger/open")]
    public async Task<ActionResult<List<KlaraLedgerEntryDto>>> ListOpenLedgerEntries(CancellationToken cancellationToken)
    {
        return Ok(await _mediator.Send(new ListOpenKlaraLedgerEntriesQuery(), cancellationToken));
    }

    [HttpPost("ledger/{entryId:guid}/resolve")]
    public async Task<ActionResult<KlaraLedgerEntryDto>> ResolveLedgerEntry(
        Guid entryId,
        [FromBody] KlaraResolveLedgerRequest resolution,
        CancellationToken cancellationToken)
    {
        return Ok(await _mediator.Send(new ResolveKlaraLedgerEntryCommand(entryId, resolution), cancellationToken));
    }
}
