// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Domain.Enums;

/// <summary>
/// State of a KLARA send run: created by the dry run (Previewed), claimed by the confirmation (Sending) and closed with
/// the outcome of its lines.
/// </summary>
public enum KlaraSendRunState
{
    Previewed = 0,

    Sending = 1,

    /// <summary>Every planned line was sent.</summary>
    Completed = 2,

    /// <summary>Some lines were sent, others were rejected, uncertain or not attempted.</summary>
    Partial = 3,

    /// <summary>No line was sent.</summary>
    Aborted = 4,
}
