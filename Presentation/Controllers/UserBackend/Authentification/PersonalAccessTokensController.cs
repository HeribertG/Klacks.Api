// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Manages the personal access tokens of the authenticated user. Deliberately restricted to
/// the JWT bearer scheme so that a personal access token can never manage tokens itself. Minting needs
/// CanManageAccessTokens (Admin only); listing and revoking one's own tokens stays open, so an account
/// that was downgraded or still holds older tokens can clean them up (such tokens are refused at sign-in anyway).
/// The MCP endpoint address shown in the AI tools settings card needs CanManageAccessTokens as well.
/// </summary>

using System.Security.Claims;
using Klacks.Api.Application.Commands.Authentification;
using Klacks.Api.Application.DTOs.Authentification;
using Klacks.Api.Application.Queries.Authentification;
using Klacks.Api.Domain.Constants;
using Klacks.Api.Infrastructure.Mediator;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Klacks.Api.Presentation.Filters;

namespace Klacks.Api.Presentation.Controllers.UserBackend.Authentification;

[ApiController]
[Route("api/backend/personal-access-tokens")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class PersonalAccessTokensController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<PersonalAccessTokensController> _logger;

    public PersonalAccessTokensController(IMediator mediator, ILogger<PersonalAccessTokensController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [BlockedOnPlayground]
    [HttpPost]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Policy = AuthorizationPolicies.RequireAccessTokenManagement)]
    public async Task<ActionResult<PersonalAccessTokenCreatedDto>> Create([FromBody] CreatePersonalAccessTokenRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var created = await _mediator.Send(new CreatePersonalAccessTokenCommand(userId, request.Name, request.ExpiresInDays, request.AccessMode));

        _logger.LogInformation("Personal access token {TokenId} created with access mode {AccessMode}", created.Id, created.AccessMode);

        return Ok(created);
    }

    [HttpGet]
    public async Task<ActionResult<List<PersonalAccessTokenListItemDto>>> GetOwnTokens()
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var tokens = await _mediator.Send(new GetPersonalAccessTokensQuery(userId));

        return Ok(tokens);
    }

    [HttpGet("mcp-endpoint")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Policy = AuthorizationPolicies.RequireAccessTokenManagement)]
    public async Task<ActionResult<McpEndpointResource>> GetMcpEndpoint()
    {
        var endpoint = await _mediator.Send(new GetMcpEndpointQuery());

        return Ok(endpoint);
    }

    [BlockedOnPlayground]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Revoke(Guid id)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
        {
            return Unauthorized();
        }

        var revoked = await _mediator.Send(new RevokePersonalAccessTokenCommand(id, userId));
        if (!revoked)
        {
            return NotFound();
        }

        _logger.LogInformation("Personal access token {TokenId} revoked", id);

        return NoContent();
    }

    private string? GetCurrentUserId()
    {
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }
}
