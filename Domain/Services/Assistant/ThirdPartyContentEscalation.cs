// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// The one rule for "outside content was read in this request, so ask before changing anything": a call whose risk class
/// would run without a confirmation at the user's autonomy level (Reversible, Irreversible) is held for the user's
/// confirmation when its chat turn has already read text written by a third party outside the installation. Read-only
/// calls, scenario-gated writes (a human accepts the scenario afterwards), fill-empty-only writes and calls that are
/// already held (Sensitive) are untouched. A turn whose state was not tracked (null) keeps the risk-class decision alone.
/// Exempt from the hold, by owner decision, are explicit (skill, action) pairs and whole skills, listed here and nowhere
/// else: the pending-notes skill with its two documented actions read and mark_delivered (its hint tells the model to
/// read the notes and then mark them delivered in the same turn; a blank action is the skill's own fallback to read, any
/// other action value is not exempt) and the inbox housekeeping on the third-party item itself, which has no action
/// parameter: fetch, mark as read, move and restore a mail. Nothing leaves the installation and nothing is destroyed by
/// them, and a mailbox of N mails would otherwise need N confirmation rounds. delete_email is not exempt, and
/// move_email_to_folder refuses the trash as a target so that it cannot be used as a delete without the hold.
/// Used by the chat gate (AutonomyGateService) and by the plan-step gate (PlanStepRiskGate), so both ask in the same cases.
/// </summary>

using Klacks.Api.Domain.Constants;
using Klacks.Api.Domain.Enums;
using Klacks.Api.Domain.Services.Assistant.Skills;

namespace Klacks.Api.Domain.Services.Assistant;

public static class ThirdPartyContentEscalation
{
    private static readonly HashSet<string> ExemptWholeSkills = new(StringComparer.OrdinalIgnoreCase)
    {
        SkillNames.FetchNewEmails,
        SkillNames.MarkEmailRead,
        SkillNames.MoveEmailToFolder,
        SkillNames.RestoreEmail
    };

    private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> ExemptActions =
        new Dictionary<string, IReadOnlySet<string>>(StringComparer.OrdinalIgnoreCase)
        {
            [SkillNames.ManagePendingNotes] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                PendingNotesActions.Read,
                PendingNotesActions.MarkDelivered,
                ReadOnlySkillActions.AbsentAction
            }
        };

    internal static IReadOnlyCollection<string> ExemptWholeSkillNames => ExemptWholeSkills;

    internal static IReadOnlyDictionary<string, IReadOnlySet<string>> ExemptActionsBySkill => ExemptActions;

    /// <summary>
    /// True when the call has to wait for the user's confirmation although its risk class would let it run.
    /// </summary>
    /// <param name="skillName">Name of the call about to run</param>
    /// <param name="parameters">Raw arguments of the call; null when they are not known (an action-scoped exemption then reads the action as blank)</param>
    /// <param name="riskClass">Risk class of the call about to run</param>
    /// <param name="thirdPartyContentSeen">SkillExecutionContext.ThirdPartyContentSeenInTurn of the call, null when not tracked</param>
    public static bool ShouldHold(
        string? skillName,
        Dictionary<string, object>? parameters,
        SkillRiskClass riskClass,
        bool? thirdPartyContentSeen) =>
        thirdPartyContentSeen == true
        && HoldsRiskClass(riskClass)
        && !IsExempt(skillName, parameters);

    private static bool HoldsRiskClass(SkillRiskClass riskClass) =>
        riskClass is SkillRiskClass.Reversible or SkillRiskClass.Irreversible;

    private static bool IsExempt(string? skillName, Dictionary<string, object>? parameters)
    {
        if (string.IsNullOrEmpty(skillName))
        {
            return false;
        }

        if (ExemptWholeSkills.Contains(skillName))
        {
            return true;
        }

        return ExemptActions.TryGetValue(skillName, out var actions) && actions.Contains(ActionOf(parameters));
    }

    private static string ActionOf(Dictionary<string, object>? parameters)
    {
        var action = parameters == null
            ? null
            : SkillParameterReader.Read<string>(parameters, ReadOnlySkillActions.ActionParameter);

        return action?.Trim() ?? ReadOnlySkillActions.AbsentAction;
    }
}
