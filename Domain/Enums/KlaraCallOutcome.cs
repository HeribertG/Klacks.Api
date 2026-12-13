// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Domain.Enums;

/// <summary>
/// Outcome of one call to KLARA. Rejected is a client error answer (4xx) after which nothing was changed; Uncertain is
/// every answer that does not tell what happened (timeout, connection loss, server error, unreadable body).
/// </summary>
public enum KlaraCallOutcome
{
    Ok = 0,

    Rejected = 1,

    Uncertain = 2,
}
