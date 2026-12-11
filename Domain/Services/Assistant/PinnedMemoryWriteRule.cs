// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// The one rule for "this memory write pins a memory". A pinned memory is rendered into the system prompt of every
/// later turn (of one user for a personal memory, of everybody for a company-wide one), so writing a pin is a standing
/// instruction channel and always needs the user's confirmation, while an unpinned memory write stays the
/// assistant's own bookkeeping. The skills add_personal_memory and add_ai_memory read their pin through
/// ResolvePersonalPin and ResolveCompanyPin, and the autonomy gate, the plan-step gate and the unattended policy ask
/// WritesPin, so the decision and the stored value cannot drift apart. update_ai_memory is not parameter-dependent:
/// it can also rewrite the text of an already pinned row, so it is Sensitive as a whole (SkillRiskClassifier).
/// </summary>

using Klacks.Api.Domain.Constants;
using Klacks.Api.Domain.Services.Assistant.Skills;

namespace Klacks.Api.Domain.Services.Assistant;

public static class PinnedMemoryWriteRule
{
    public const string PinParameter = "isPinned";
    public const string CategoryParameter = "category";

    public static bool CanWritePin(string? skillName) =>
        string.Equals(skillName, SkillNames.AddPersonalMemory, StringComparison.OrdinalIgnoreCase)
        || string.Equals(skillName, SkillNames.AddAiMemory, StringComparison.OrdinalIgnoreCase);

    public static bool ResolvePersonalPin(Dictionary<string, object> parameters) =>
        SkillParameterReader.Read<bool?>(parameters, PinParameter) ?? false;

    public static bool ResolveCompanyPin(Dictionary<string, object> parameters)
    {
        var category = SkillParameterReader.Read<string>(parameters, CategoryParameter, MemoryCategories.LearnedFact);
        return SkillParameterReader.Read<bool?>(parameters, PinParameter) ?? MemoryCategories.IsCompanyInvariant(category);
    }

    /// <summary>
    /// True when the call is a memory write that pins.
    /// </summary>
    /// <param name="skillName">Name of the skill about to run</param>
    /// <param name="parameters">Invocation arguments as the model sent them; values are JsonElement or plain CLR values</param>
    public static bool WritesPin(string? skillName, Dictionary<string, object> parameters)
    {
        if (string.Equals(skillName, SkillNames.AddPersonalMemory, StringComparison.OrdinalIgnoreCase))
        {
            return ResolvePersonalPin(parameters);
        }

        return string.Equals(skillName, SkillNames.AddAiMemory, StringComparison.OrdinalIgnoreCase)
            && ResolveCompanyPin(parameters);
    }
}
