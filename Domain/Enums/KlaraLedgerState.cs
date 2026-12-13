// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Domain.Enums;

/// <summary>
/// State of one salary item in the KLARA send ledger. Pending, Sent, Uncertain and ResolvedSent block a second send
/// of the same person, month and KLARA code; Rejected and ResolvedNotSent do not.
/// </summary>
public enum KlaraLedgerState
{
    /// <summary>Written and committed right before the POST; a row left in this state means the outcome is unknown.</summary>
    Pending = 0,

    /// <summary>KLARA answered 200 with the id of the new salary item.</summary>
    Sent = 1,

    /// <summary>KLARA answered with a client error (or the pre-send check failed); nothing was added.</summary>
    Rejected = 2,

    /// <summary>Timeout, connection loss, server error or unreadable answer: the item may or may not exist in KLARA.</summary>
    Uncertain = 3,

    /// <summary>An administrator checked KLARA and found the item.</summary>
    ResolvedSent = 4,

    /// <summary>An administrator checked KLARA and found no item; the line may be sent again.</summary>
    ResolvedNotSent = 5,
}
