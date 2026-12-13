// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Domain.Enums;

/// <summary>
/// What happened to one planned line when a KLARA run was sent.
/// </summary>
public enum KlaraSendLineOutcome
{
    /// <summary>KLARA added the salary item.</summary>
    Sent = 0,

    /// <summary>KLARA refused the item; nothing was added.</summary>
    Rejected = 1,

    /// <summary>No reliable answer; the item may exist in KLARA. Must be cleared by an administrator.</summary>
    Uncertain = 2,

    /// <summary>The check right before the POST failed (payslip sealed, code gone, payslip changed); nothing was sent.</summary>
    SkippedBeforeSend = 3,

    /// <summary>The ledger already holds a blocking row for the person, month and code; nothing was sent.</summary>
    AlreadyInLedger = 4,

    /// <summary>The run was aborted before this line.</summary>
    NotAttempted = 5,
}
