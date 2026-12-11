// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Domain.Services.Assistant.Skills;

public class SkillBridgeResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public object? Data { get; set; }
    public string ResultType { get; set; } = "Data";
    public string? UiActionSteps { get; set; }
    public Dictionary<string, object>? UiActionParameters { get; set; }
    public Guid? UiActionTrackingId { get; set; }
    public bool ContainsExternalContent { get; set; }
    public bool ContainsThirdPartyContent { get; set; }

    /// <summary>
    /// The one-time token of a confirmation result, whichever skill minted it. Null for every other result.
    /// </summary>
    public string? ConfirmationToken { get; set; }

    /// <summary>
    /// The skill a wrapper (confirm_pending_action) replayed under its own name. Null for every other result.
    /// </summary>
    public string? ReplayedSkillName { get; set; }
}
