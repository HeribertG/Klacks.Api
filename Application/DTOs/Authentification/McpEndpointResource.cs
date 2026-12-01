// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// The public address of the MCP endpoint, which an external AI tool is given to connect to Klacks.
/// </summary>
/// <param name="Url">Configured public base URL without trailing slash plus the MCP route</param>

namespace Klacks.Api.Application.DTOs.Authentification;

public record McpEndpointResource(string Url);
