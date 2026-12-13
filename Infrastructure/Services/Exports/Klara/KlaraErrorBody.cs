// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Infrastructure.Services.Exports.Klara;

/// <summary>
/// KLARA's error body (ErrorMessage). The code is read but never branched on, as KLARA asks.
/// </summary>
public sealed record KlaraErrorBody(string? Uuid, string? Code, string? Message);
