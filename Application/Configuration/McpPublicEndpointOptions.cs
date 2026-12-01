// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Public base URL under which the MCP endpoint and the built-in OAuth authorization server
/// are reachable from the internet, bound from the "Mcp" configuration section. Used for the
/// RFC 9728 protected-resource metadata, the RFC 8414 authorization-server metadata and the
/// address the AI tools settings card shows. RoutePattern is the path the MCP endpoint is mapped to;
/// McpEndpointUrl is the one public address of that endpoint, shared by the metadata and the settings card.
/// </summary>
namespace Klacks.Api.Application.Configuration;

public class McpPublicEndpointOptions
{
    public const string SectionName = "Mcp";

    public const string DefaultPublicBaseUrl = "https://localhost:5001";

    public const string RoutePattern = "/mcp";

    public string PublicBaseUrl { get; set; } = DefaultPublicBaseUrl;

    public string NormalizedPublicBaseUrl => PublicBaseUrl.TrimEnd('/');

    public string McpEndpointUrl => NormalizedPublicBaseUrl + RoutePattern;
}
