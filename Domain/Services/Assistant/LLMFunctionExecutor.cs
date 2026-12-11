// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Executes LLM function calls from the chat loop: dispatches by execution type
/// (FrontendOnly, UiPassthrough, Skill) and feeds results back to the model. UiAction skills
/// run through the skill bridge like any other skill (permission, parameter and autonomy-gate
/// checks included); when the bridge result carries UI action steps they are lifted onto the
/// call for the frontend to execute.
/// When navigate_to lands on a page with an explain_page_* skill, the executor runs that
/// knowledge happen (level=elements) itself and appends it to the navigation result, so
/// how-to questions get curated page knowledge without relying on the model calling it.
/// It is also the single choke point where a successful call is matched against the skill
/// catalogue's paired-apply declaration: a propose_* skill that names an apply_* counterpart leaves
/// a short-lived proposal hint, and executing that counterpart drops the hint again.
/// A call flagged as outside the turn's toolset (ToolsetMembershipGuard, Observe mode) still runs here, and its
/// outcome is logged once (Success, result kind, whether the skill is enabled) so the guard's rate of calls that
/// Enforce would have blocked can be counted.
/// </summary>
/// <param name="skillBridge">Executes skills by name; also used for the server-side knowledge injection</param>
/// <param name="agentSkillRepository">Resolves the execution type of called skills</param>
/// <param name="pendingConfirmationStore">Records and drops the proposal hint of a propose/apply pair</param>
/// <param name="turnScope">Remembers every token and hint the turn issues; required, because a stop discards exactly what it remembers</param>
/// <param name="toolsetExtension">Hands over the skills find_tools found; after each tool round they join the turn's toolset
/// (capped-channel exclusions applied), so they are callable from the next iteration on. Required, because without it the
/// skill would report tools that never become callable.</param>

using System.Text.Json;
using Klacks.Api.Domain.Constants;
using Klacks.Api.Domain.Enums;
using Klacks.Api.Domain.Interfaces.Assistant;
using Klacks.Api.Domain.Logging;
using Klacks.Api.Domain.Services.Assistant.Providers;
using Klacks.Api.Domain.Services.Assistant.Skills;
using Klacks.Api.Domain.Models.Assistant;

namespace Klacks.Api.Domain.Services.Assistant;

public class LLMFunctionExecutor
{
    private readonly ILogger<LLMFunctionExecutor> _logger;
    private readonly ILLMSkillBridge? _skillBridge;
    private readonly IAgentSkillRepository _agentSkillRepository;
    private readonly IAgentRepository _agentRepository;
    private readonly IPendingConfirmationStore _pendingConfirmationStore;
    private readonly ICancellableSkillPolicy _cancellableSkillPolicy;
    private readonly ITurnConfirmationScope _turnScope;
    private readonly ITurnToolsetExtension _toolsetExtension;

    private Dictionary<string, AgentSkill>? _skillCache;

    public LLMFunctionExecutor(
        ILogger<LLMFunctionExecutor> logger,
        IAgentSkillRepository agentSkillRepository,
        IAgentRepository agentRepository,
        IPendingConfirmationStore pendingConfirmationStore,
        ITurnConfirmationScope turnScope,
        ICancellableSkillPolicy cancellableSkillPolicy,
        ITurnToolsetExtension toolsetExtension,
        ILLMSkillBridge? skillBridge = null)
    {
        _logger = logger;
        _agentSkillRepository = agentSkillRepository;
        _agentRepository = agentRepository;
        _pendingConfirmationStore = pendingConfirmationStore;
        _skillBridge = skillBridge;
        _cancellableSkillPolicy = cancellableSkillPolicy;
        _turnScope = turnScope;
        _toolsetExtension = toolsetExtension;
    }

    private async Task<AgentSkill?> GetSkillAsync(string functionName)
    {
        if (_skillCache == null)
        {
            var agent = await _agentRepository.GetDefaultAgentAsync();
            if (agent != null)
            {
                var skills = await _agentSkillRepository.GetEnabledAsync(agent.Id);
                _skillCache = skills.ToDictionary(d => d.Name);
            }
            else
            {
                _skillCache = new Dictionary<string, AgentSkill>();
            }
        }

        return _skillCache.GetValueOrDefault(functionName);
    }

    private async Task<string> GetExecutionTypeAsync(string functionName)
    {
        var skill = await GetSkillAsync(functionName);
        return skill?.ExecutionType ?? LlmExecutionTypes.Skill;
    }

    public bool HasOnlyUiPassthroughCalls { get; private set; }

    /// <summary>
    /// True when the last executed batch was non-empty and consisted of UiPassthrough calls only, i.e. the
    /// chat loop ended on it without asking the model for prose. Unlike HasOnlyUiPassthroughCalls it is
    /// not vacuously true for an empty batch.
    /// </summary>
    public bool LastBatchWasUiPassthroughOnly { get; private set; }
    public string? NavigationRoute { get; private set; }
    public string? NavigationTarget { get; private set; }

    public async Task<string> ProcessFunctionCallsAsync(
        LLMContext context, List<LLMFunctionCall> functionCalls, CancellationToken stopToken = default)
    {
        var results = new List<string>();
        var allUiPassthrough = true;
        NavigationRoute = null;
        NavigationTarget = null;

        foreach (var call in functionCalls)
        {
            if (stopToken.IsCancellationRequested)
            {
                MarkSkippedByStop(call);
                continue;
            }

            try
            {
                var executionType = await GetExecutionTypeAsync(call.FunctionName);
                if (executionType != LlmExecutionTypes.UiPassthrough)
                    allUiPassthrough = false;

                var result = await ExecuteFunctionAsync(context, call, stopToken);
                MarkTurnWhenSkillReadsThirdPartyText(context, call.FunctionName);
                call.Result = result;
                if (!string.IsNullOrEmpty(result))
                {
                    results.Add(result);
                }

                await TrackProposalPairingAsync(context, call);
                await LogOutsideToolsetOutcomeAsync(context, call);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error executing function {FunctionName}", call.FunctionName.ForLog());
                MarkTurnWhenSkillReadsThirdPartyText(context, call.FunctionName);
                results.Add($"Error executing {call.FunctionName}: {ex.Message}");
                call.Success = false;
                allUiPassthrough = false;
            }
        }

        HasOnlyUiPassthroughCalls = allUiPassthrough;
        LastBatchWasUiPassthroughOnly = allUiPassthrough && functionCalls.Count > 0;
        AddOfferedTools(context);
        return string.Join("\n", results);
    }

    private void AddOfferedTools(LLMContext context)
    {
        foreach (var function in _toolsetExtension.TakeOffered(context.TurnId))
        {
            var blockedOnChannel = !string.IsNullOrEmpty(context.CappedChannel)
                && CappedChannelSkillExclusions.Blocks(function.Name, context.CappedChannel, null);
            var alreadyOffered = context.AvailableFunctions.Any(
                f => string.Equals(f.Name, function.Name, StringComparison.OrdinalIgnoreCase));
            if (!blockedOnChannel && !alreadyOffered)
            {
                context.AvailableFunctions.Add(function);
            }
        }
    }

    private async Task LogOutsideToolsetOutcomeAsync(LLMContext context, LLMFunctionCall call)
    {
        if (!call.IsOutsideToolset)
        {
            return;
        }

        var skill = await GetSkillAsync(call.FunctionName);
        _logger.LogWarning(
            "Outside-toolset call {FunctionName} finished with Success {Success}, result kind {ResultKind}, "
            + "skill enabled {SkillEnabled} (turn {TurnId}, conversation {ConversationId}, model {ModelId})",
            call.FunctionName.ForLog(), call.Success, call.ResultKind, skill != null,
            context.TurnId, context.ConversationId.ForLog(), context.ModelId.ForLog());
    }

    private static void MarkSkippedByStop(LLMFunctionCall call)
    {
        call.SkippedByStop = true;
        call.Success = false;
        call.Result = TurnInterruptionDefaults.SkippedCallResult;
        call.ResultKind = LLMFunctionResultKind.Error;
    }

    // A propose_* skill only produces a dry run and then asks the user to confirm. The user's reply is
    // typically a bare "ja" / "yes" / "oui" carrying no domain word, so the paired apply_* skill would
    // be missing from the next turn's tool set and the model could only improvise prose. Recording the
    // pairing declared in the skill catalogue lets the toolset assembler offer that exact skill again.
    // Executing the apply skill (or any other redemption) drops the hint immediately.
    // Some skills preview and apply themselves through one name, toggled by an "apply" parameter, and
    // declare themselves as their own PairedApplySkill. For those, a preview call (apply absent or
    // false) leaves a hint naming itself instead of a different skill, and an apply call discards it.
    private async Task TrackProposalPairingAsync(LLMContext context, LLMFunctionCall call)
    {
        if (!call.Success || !Guid.TryParse(context.UserId, out var userId) || userId == Guid.Empty)
        {
            return;
        }

        try
        {
            var skill = await GetSkillAsync(call.FunctionName);

            if (IsSelfPaired(skill, call.FunctionName))
            {
                if (IsApplyInvocation(call))
                {
                    _pendingConfirmationStore.DiscardProposalHints(userId, call.FunctionName);
                }
                else
                {
                    _pendingConfirmationStore.CreateProposalHint(userId, call.FunctionName);
                    _turnScope.MarkProposalHint(call.FunctionName);
                }

                return;
            }

            if (IsPairedApplyTarget(call.FunctionName))
            {
                _pendingConfirmationStore.DiscardProposalHints(userId, call.FunctionName);
                return;
            }

            if (!string.IsNullOrWhiteSpace(skill?.PairedApplySkill))
            {
                _pendingConfirmationStore.CreateProposalHint(userId, skill!.PairedApplySkill!);
                _turnScope.MarkProposalHint(skill.PairedApplySkill!);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Tracking the proposal pairing of {FunctionName} failed", call.FunctionName.ForLog());
        }
    }

    private const string ApplyParameterName = "apply";
    private const string ParameterNameSeparator = ",";

    private static bool IsSelfPaired(AgentSkill? skill, string functionName)
    {
        return !string.IsNullOrWhiteSpace(skill?.PairedApplySkill)
            && string.Equals(skill!.PairedApplySkill, functionName, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsApplyInvocation(LLMFunctionCall call)
    {
        return SkillParameterReader.Read<bool>(call.Parameters, ApplyParameterName, false);
    }

    private bool IsPairedApplyTarget(string functionName)
    {
        return _skillCache != null && _skillCache.Values.Any(skill =>
            string.Equals(skill.PairedApplySkill, functionName, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<string> ExecuteFunctionAsync(LLMContext context, LLMFunctionCall call, CancellationToken stopToken)
    {
        if (SkillNameAliases.TryResolve(call.FunctionName, out var normalizedName))
        {
            _logger.LogInformation("Normalizing function name {Original} to {Normalized}", call.FunctionName.ForLog(), normalizedName);
            call.FunctionName = normalizedName;
        }

        _logger.LogInformation("Executing function {FunctionName} with parameters {ParameterNames}",
            call.FunctionName.ForLog(), string.Join(ParameterNameSeparator, (call.Parameters?.Keys ?? Enumerable.Empty<string>()).Select(k => k.ForLog())));

        var executionType = await GetExecutionTypeAsync(call.FunctionName);

        if (executionType == LlmExecutionTypes.FrontendOnly)
        {
            _logger.LogInformation("Executing {FunctionName} for LLM context (frontend handles UI)", call.FunctionName.ForLog());
            var skillResult = await ExecuteSkillAsync(context, call, stopToken);
            var firstLine = skillResult.Split('\n')[0];
            call.ResultKind = LLMFunctionResultKind.FrontendOnly;
            call.DataJson = new();
            return firstLine;
        }

        if (executionType == LlmExecutionTypes.UiPassthrough)
        {
            _logger.LogInformation("UI passthrough for {FunctionName} - frontend will handle via DOM manipulation", call.FunctionName.ForLog());
            call.ResultKind = LLMFunctionResultKind.UiPassthrough;
            var paramsJson = JsonSerializer.Serialize(call.Parameters);
            return $"Function '{call.FunctionName}' is being executed through the browser UI automatically. " +
                   $"Parameters: {paramsJson}. " +
                   "The action is performed via the Settings page in the user's browser. " +
                   "Inform the user that the action is being carried out.";
        }

        return await ExecuteSkillAsync(context, call, stopToken);
    }

    private async Task<string> ExecuteSkillAsync(LLMContext context, LLMFunctionCall call, CancellationToken stopToken)
    {
        if (_skillBridge == null)
        {
            _logger.LogWarning("No skill bridge available to execute {FunctionName}", call.FunctionName.ForLog());
            call.ResultKind = LLMFunctionResultKind.Error;
            return $"Function '{call.FunctionName}' is not available.";
        }

        var skillContext = BuildSkillContext(context);

        var skillCall = new Providers.LLMFunctionCall
        {
            FunctionName = call.FunctionName,
            Parameters = call.Parameters
        };

        var skillToken = stopToken.CanBeCanceled && _cancellableSkillPolicy.ReceivesStopToken(call.FunctionName)
            ? stopToken
            : CancellationToken.None;
        var result = await _skillBridge.ExecuteSkillFromLLMCallAsync(skillCall, skillContext, skillToken);
        if (skillToken.CanBeCanceled && stopToken.IsCancellationRequested && !result.Success)
        {
            MarkSkippedByStop(call);
            return call.Result!;
        }

        ApplyBridgeOutcome(call, result);
        if (result.ContainsThirdPartyContent)
        {
            context.ThirdPartyContentSeen = true;
        }

        if (result.Success)
        {
            if (result.Data != null)
            {
                return await BuildDataResponseAsync(context, call, result, skillContext);
            }

            call.ResultKind = LLMFunctionResultKind.MessageOnly;
            return ApplyVoiceModeInstructionOverride(context, result.Message);
        }

        if (result.ResultType == nameof(Klacks.Api.Domain.Enums.SkillResultType.Confirmation))
        {
            call.ResultKind = LLMFunctionResultKind.Confirmation;
            return $"Confirmation required: {result.Message}";
        }

        call.ResultKind = LLMFunctionResultKind.Error;
        return $"Error: {result.Message}";
    }

    /// <summary>
    /// Marks the turn after a call of a skill whose result is third-party text by its name, also when the call threw, so
    /// an exception after the skill already read the text cannot leave the turn unmarked. Never before the call: the
    /// skills of that tier include mutating ones (move_email_to_folder, delete_email), which must not hold themselves.
    /// </summary>
    /// <param name="context">The turn's context that carries the mark</param>
    /// <param name="skillName">Skill name after alias resolution</param>
    private static void MarkTurnWhenSkillReadsThirdPartyText(LLMContext context, string skillName)
    {
        if (UntrustedSkillOutputs.IsThirdPartyAuthored(skillName))
        {
            context.ThirdPartyContentSeen = true;
        }
    }

    private static SkillExecutionContext BuildSkillContext(LLMContext context)
    {
        return new SkillExecutionContext
        {
            UserId = Guid.TryParse(context.UserId, out var uid) ? uid : Guid.Empty,
            TenantId = Guid.Empty,
            UserName = context.UserId,
            UserPermissions = context.UserRights,
            AccessToken = context.AccessToken,
            CurrentPage = context.PageContext?.CurrentRoute,
            SelectedEntityIds = context.PageContext?.GetSelectedEntityIds(),
            UserLanguage = context.Language,
            SessionId = context.ConversationId,
            TurnId = context.TurnId,
            SupportsUiActions = true,
            UserConfirmation = AffirmationDetector.IsExplicitConfirmation(context.Message, context.Language)
                ? UserConfirmationEvidence.ExplicitConfirmationReply
                : UserConfirmationEvidence.None,
            InjectedMemoryIds = context.InjectedMemoryIds,
            ProviderId = context.ProviderId,
            ModelId = context.ModelId,
            CappedChannel = context.CappedChannel,
            ExplainDepth = context.ExplainDepth,
            ThirdPartyContentSeenInTurn = context.ThirdPartyContentSeen
        };
    }

    private void ApplyBridgeOutcome(LLMFunctionCall call, SkillBridgeResult result)
    {
        call.Success = result.Success;
        call.IsNavigation = result.ResultType == nameof(Klacks.Api.Domain.Enums.SkillResultType.Navigation);
        if (!string.IsNullOrEmpty(result.ConfirmationToken))
        {
            _turnScope.MarkIssued(result.ConfirmationToken);
        }

        call.ContainsExternalContent = result.ContainsExternalContent;
        call.ReplayedSkillName = result.ReplayedSkillName;
        call.RequiresConfirmation =
            result.ResultType == nameof(Klacks.Api.Domain.Enums.SkillResultType.Confirmation);
        call.IssuedConfirmationToken = call.RequiresConfirmation ? result.ConfirmationToken : null;

        if (!string.IsNullOrEmpty(result.UiActionSteps))
        {
            call.UiActionSteps = result.UiActionSteps;
            call.UiActionTrackingId = result.UiActionTrackingId;
            if (result.UiActionParameters != null)
            {
                call.Parameters = result.UiActionParameters;
            }
        }
    }

    private async Task<string> BuildDataResponseAsync(
        LLMContext context, LLMFunctionCall call, SkillBridgeResult result, SkillExecutionContext skillContext)
    {
        var dataJson = JsonSerializer.Serialize(result.Data, SerializerOptions);
        call.ResultKind = LLMFunctionResultKind.Data;
        call.DataJson.Add(dataJson);
        var response = $"{result.Message}\nData: {dataJson}";

        if (result.ResultType == nameof(Klacks.Api.Domain.Enums.SkillResultType.Navigation))
        {
            response = await ApplyNavigationResultAsync(call, skillContext, dataJson, response);
        }

        return ApplyVoiceModeInstructionOverride(context, response);
    }

    private async Task<string> ApplyNavigationResultAsync(
        LLMFunctionCall call, SkillExecutionContext skillContext, string dataJson, string response)
    {
        string? route = null;
        string? scrollTarget = null;
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(dataJson);
            if (doc.RootElement.TryGetProperty("Route", out var routeProp))
                route = routeProp.GetString();
            if (doc.RootElement.TryGetProperty("Target", out var targetProp))
                scrollTarget = targetProp.GetString();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Navigation result data of function {FunctionName} could not be parsed", call.FunctionName.ForLog());
        }

        if (route != null)
        {
            NavigationRoute = route;
        }
        if (!string.IsNullOrEmpty(scrollTarget))
        {
            NavigationTarget = scrollTarget;
        }

        if (call.FunctionName == SkillNames.NavigateTo)
        {
            var (knowledgeAppendix, appendixDataJson) = await BuildPageKnowledgeAppendixAsync(skillContext with { ExplainDepth = null }, route);
            if (knowledgeAppendix != null)
            {
                response = $"{response}\n{knowledgeAppendix}";
                if (appendixDataJson != null)
                {
                    call.DataJson.Add(appendixDataJson);
                }
            }
        }

        return response;
    }

    private static string ApplyVoiceModeInstructionOverride(LLMContext context, string response)
    {
        return context.IsVoiceMode
            && response.Contains(VoiceModeInstructionConstants.DetailCoverageMarker, StringComparison.Ordinal)
            ? response + VoiceModeInstructionConstants.VoiceAnswerOverride
            : response;
    }

    private const string PageKnowledgeIntroFormat =
        "[Server-included page knowledge ({0}, level={1}) for the destination page. " +
        "Curated {0} knowledge is the only authoritative source about this page: when the user asks what it is, " +
        "how it works, or how to create/edit something here, ground every detail in {0} knowledge and never " +
        "invent fields, elements, or steps. All depth levels (short, elements, effects) come from this same " +
        "curated source — switching level only changes which slice you see, never whether you may invent. " +
        "The block below is level={1} and you already have it, so do not re-fetch level={1}. For a short overview " +
        "call {0} with level=short, for data sources and the interplay with other pages call level=effects, then " +
        "answer from that result. If neither this block nor a fetched level covers the question, say the page " +
        "knowledge does not cover it rather than guessing. " +
        "If the user only asked to navigate, briefly confirm the navigation.]";

    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = false };

    private async Task<(string? Text, string? DataJson)> BuildPageKnowledgeAppendixAsync(SkillExecutionContext skillContext, string? route)
    {
        var explainSkillName = PageExplainSkillRoutes.ResolveSkillName(route);
        if (explainSkillName == null || _skillBridge == null)
        {
            return (null, null);
        }

        try
        {
            var explainCall = new Providers.LLMFunctionCall
            {
                FunctionName = explainSkillName,
                Parameters = new Dictionary<string, object>
                {
                    [KnowledgeHappenLevels.ParameterName] = KnowledgeHappenLevels.Elements
                }
            };

            var result = await _skillBridge.ExecuteSkillFromLLMCallAsync(explainCall, skillContext);
            if (!result.Success)
            {
                _logger.LogWarning("Page knowledge injection for {SkillName} failed: {Message}",
                    explainSkillName, result.Message);
                return (null, null);
            }

            var intro = string.Format(PageKnowledgeIntroFormat, explainSkillName, KnowledgeHappenLevels.Elements);
            if (result.Data == null)
            {
                return ($"{intro}\n{result.Message}", null);
            }

            var dataJson = JsonSerializer.Serialize(result.Data, SerializerOptions);
            return ($"{intro}\n{result.Message}\nData: {dataJson}", dataJson);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Page knowledge injection for route {Route} failed", route);
            return (null, null);
        }
    }
}
