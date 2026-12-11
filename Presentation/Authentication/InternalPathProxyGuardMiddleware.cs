// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Second line behind the reverse proxy for the paths under /internal (the unauthenticated deep health check of the
/// updater): a request to such a path that carries a proxy header (see DirectLoopbackRequest.CarriesProxyHeader) is
/// answered with 404. The updater and the installers call the API directly and send no such header, so they pass.
/// Paths that merely contain the segment further down (/api/internal/...) are not touched.
/// </summary>
/// <param name="next">Next middleware of the pipeline</param>

namespace Klacks.Api.Presentation.Authentication;

public sealed class InternalPathProxyGuardMiddleware
{
    private const string InternalPathPrefix = "/internal";

    private readonly RequestDelegate _next;

    public InternalPathProxyGuardMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments(InternalPathPrefix, StringComparison.OrdinalIgnoreCase)
            && DirectLoopbackRequest.CarriesProxyHeader(context))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        await _next(context);
    }
}
