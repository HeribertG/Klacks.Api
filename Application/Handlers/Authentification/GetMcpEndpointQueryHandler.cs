// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Handler returning the public MCP endpoint address for the AI tools settings card. It is the same value the
/// OAuth protected-resource metadata announces, taken from McpPublicEndpointOptions.McpEndpointUrl.
/// </summary>
/// <param name="options">Bound "Mcp" configuration section with the public base URL</param>

using Klacks.Api.Application.Configuration;
using Klacks.Api.Application.DTOs.Authentification;
using Klacks.Api.Application.Queries.Authentification;
using Klacks.Api.Infrastructure.Mediator;
using Microsoft.Extensions.Options;

namespace Klacks.Api.Application.Handlers.Authentification;

public class GetMcpEndpointQueryHandler : IRequestHandler<GetMcpEndpointQuery, McpEndpointResource>
{
    private readonly IOptions<McpPublicEndpointOptions> _options;

    public GetMcpEndpointQueryHandler(IOptions<McpPublicEndpointOptions> options)
    {
        _options = options;
    }

    public Task<McpEndpointResource> Handle(GetMcpEndpointQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new McpEndpointResource(_options.Value.McpEndpointUrl));
    }
}
