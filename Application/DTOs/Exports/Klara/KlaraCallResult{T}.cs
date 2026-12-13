// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Domain.Enums;

namespace Klacks.Api.Application.DTOs.Exports.Klara;

/// <summary>
/// Result of one call to KLARA: the outcome, the value on success and, on failure, the HTTP status with KLARA's error
/// uuid and message. Never carries request headers or the API key.
/// </summary>
/// <param name="Outcome">Ok, Rejected (4xx) or Uncertain (no reliable answer)</param>
/// <param name="Value">The parsed answer when Outcome is Ok</param>
/// <param name="HttpStatus">The HTTP status, null when no answer arrived</param>
/// <param name="ErrorUuid">KLARA's error uuid, if the error body was readable</param>
/// <param name="ErrorMessage">KLARA's error message or a Klacks description of the failure</param>
public sealed record KlaraCallResult<T>(
    KlaraCallOutcome Outcome,
    T? Value,
    int? HttpStatus,
    string? ErrorUuid,
    string? ErrorMessage)
{
    public bool IsOk => Outcome == KlaraCallOutcome.Ok;

    public static KlaraCallResult<T> Ok(T value, int httpStatus) => new(KlaraCallOutcome.Ok, value, httpStatus, null, null);
}
