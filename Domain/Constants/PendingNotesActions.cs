// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// The actions of the manage_pending_notes skill. The skill, the read-only catalogue and the third-party-content
/// escalation all name them from here, so a new action is one edit in one place and the guard tests that read
/// this class fail until it has been decided whether the new action may run after outside content was read.
/// </summary>

namespace Klacks.Api.Domain.Constants;

public static class PendingNotesActions
{
    public const string Read = "read";

    public const string MarkDelivered = "mark_delivered";
}
