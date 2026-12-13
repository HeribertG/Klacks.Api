// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Application.Constants;

namespace Klacks.Api.Application.Exceptions;

/// <summary>
/// A KLARA connector request that cannot go on (not configured, KLARA refused the key, rate limit, no answer, outdated
/// or already confirmed preview, changed figures, ledger row not clearable). Answered with 409 and one of the
/// KlaraConnectorErrorCodes, so the client can explain it in the user's language.
/// </summary>
/// <param name="message">English description</param>
/// <param name="code">One of KlaraConnectorErrorCodes</param>
public sealed class KlaraConnectorException : ConflictException
{
    public KlaraConnectorException(string message, string code)
        : base(message, code)
    {
    }
}
