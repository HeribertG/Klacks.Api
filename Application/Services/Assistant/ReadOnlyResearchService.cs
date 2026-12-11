// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Runs a bounded, read-only tool loop with the cheapest available model to answer analysis-style
/// questions ("analyze the month / roster") without spending the outer turn's context or premium model
/// budget. The intermediate tool results stay inside this loop; only a compact English synthesis is
/// returned. The toolset is hard-filtered to read-only skills that persist nothing (IReadOnlyToolsetFilter) and
/// every tool call is re-checked against that allow-list before execution, so no mutating skill can ever run
/// here. It inherits the caller's <see cref="SkillExecutionContext"/> (user id, permissions, MCP access mode), so
/// it can read nothing the caller cannot - an MCP caller only gets the skills it could call over MCP directly.
/// Tool results are framed by the shared ToolResultFormatter (untrusted flag and notice for external content)
/// and the result is tainted when any executed tool returned external content. A tool-call iteration without
/// prose is recorded in the history with the same neutral sentence the chat loop uses (AnswerPlaceholder),
/// and a model echoing such a stand-in never becomes the returned synthesis.
/// </summary>
/// <param name="cheapestModelResolver">Resolves the cheapest enabled model and its provider.</param>
/// <param name="skillRegistry">Source of the skills the caller is permitted to use.</param>
/// <param name="toolsetFilter">Hard read-only filter applied to the permitted skills.</param>
/// <param name="skillBridge">Executes read-only tool calls and exports skills as LLM functions.</param>

using Klacks.Api.Application.Interfaces.Assistant;
using Klacks.Api.Domain.Constants;
using Klacks.Api.Domain.Interfaces.Assistant;
using Klacks.Api.Domain.Models.Assistant;
using Klacks.Api.Domain.Services.Assistant;
using Klacks.Api.Domain.Services.Assistant.Providers;
using Klacks.Api.Domain.Services.Assistant.Skills;
using ProviderMessage = Klacks.Api.Domain.Services.Assistant.Providers.LLMMessage;

namespace Klacks.Api.Application.Services.Assistant;

public class ReadOnlyResearchService : IReadOnlyResearchService
{
    private const string ToolChoiceAuto = "auto";
    private const string AssistantRole = "assistant";
    private const string UserRole = "user";
    private const string ToolNotAvailableMarker = "not available (read-only research only)";

    private readonly ICheapestModelResolver _cheapestModelResolver;
    private readonly ISkillRegistry _skillRegistry;
    private readonly IReadOnlyToolsetFilter _toolsetFilter;
    private readonly ILLMSkillBridge _skillBridge;
    private readonly ILogger<ReadOnlyResearchService> _logger;

    public ReadOnlyResearchService(
        ICheapestModelResolver cheapestModelResolver,
        ISkillRegistry skillRegistry,
        IReadOnlyToolsetFilter toolsetFilter,
        ILLMSkillBridge skillBridge,
        ILogger<ReadOnlyResearchService> logger)
    {
        _cheapestModelResolver = cheapestModelResolver;
        _skillRegistry = skillRegistry;
        _toolsetFilter = toolsetFilter;
        _skillBridge = skillBridge;
        _logger = logger;
    }

    public async Task<ReadOnlyResearchResult> ResearchAsync(
        string question,
        SkillExecutionContext context,
        CancellationToken cancellationToken = default)
    {
        var (model, provider) = await _cheapestModelResolver.ResolveAsync(cancellationToken);
        if (model == null || provider == null)
        {
            _logger.LogWarning("Read-only research aborted: no enabled model/provider available");
            return new ReadOnlyResearchResult(
                ReadOnlyResearchConstants.NoModelAvailableMessage, 0, 0, [], ModelAvailable: false);
        }

        var (functions, allowedNames) = BuildReadOnlyToolset(context);

        var runningHistory = new List<ProviderMessage>();
        var currentMessage = question;
        var toolsUsed = new List<string>();
        var toolCallCount = 0;
        var iterationsUsed = 0;
        var containsExternalContent = false;
        var containsThirdPartyContent = false;
        string lastContent = string.Empty;

        for (var iteration = 0; iteration < ReadOnlyResearchConstants.MaxIterations; iteration++)
        {
            iterationsUsed = iteration + 1;

            var response = await provider.ProcessAsync(
                BuildRequest(model, currentMessage, runningHistory, functions, forceSynthesis: false),
                cancellationToken);

            if (!response.Success)
            {
                _logger.LogWarning("Read-only research provider error on iteration {Iteration}: {Error}",
                    iterationsUsed, response.Error);
                break;
            }

            if (AnswerPlaceholder.Visible(response.Content) is { Length: > 0 } visibleContent)
            {
                lastContent = visibleContent;
            }

            if (response.FunctionCalls.Count == 0)
            {
                return BuildResult(lastContent, iterationsUsed, toolCallCount, toolsUsed, containsExternalContent, containsThirdPartyContent);
            }

            runningHistory.Add(new ProviderMessage { Role = UserRole, Content = currentMessage });
            runningHistory.Add(new ProviderMessage
            {
                Role = AssistantRole,
                Content = AnswerPlaceholder.ForToolCallTurn(response.Content, response.FunctionCalls)
            });

            var (toolResults, executedExternalContent, executedThirdPartyContent) = await ExecuteToolCallsAsync(
                response.FunctionCalls, allowedNames, context, toolsUsed, cancellationToken);
            containsExternalContent |= executedExternalContent;
            containsThirdPartyContent |= executedThirdPartyContent;
            currentMessage = ToolResultFormatter.Format(toolResults, ReadOnlyResearchConstants.MaxToolResultChars);

            toolCallCount = toolsUsed.Count;

            if (toolCallCount >= ReadOnlyResearchConstants.MaxToolCalls)
            {
                _logger.LogInformation("Read-only research hit tool-call budget ({Budget})",
                    ReadOnlyResearchConstants.MaxToolCalls);
                break;
            }
        }

        var synthesis = await RunFinalSynthesisAsync(
            model, provider, currentMessage, runningHistory, lastContent, cancellationToken);

        return BuildResult(synthesis, iterationsUsed, toolCallCount, toolsUsed, containsExternalContent, containsThirdPartyContent);
    }

    private (List<LLMFunction> Functions, HashSet<string> AllowedNames) BuildReadOnlyToolset(
        SkillExecutionContext context)
    {
        var userPermissions = context.UserPermissions;
        var permitted = _skillRegistry.GetSkillsForUser(userPermissions);
        var readOnly = _toolsetFilter.Filter(
                permitted, ReadOnlyResearchConstants.RunAnalysisSkillName, context.ExternalAgentAccessMode)
            .Where(descriptor => !CappedChannelSkillExclusions.Blocks(descriptor.Name, context)
                                 && !string.Equals(descriptor.Name, ToolSearchConstants.SkillName, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var allowedNames = readOnly
            .Select(descriptor => descriptor.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var functions = _skillBridge.GetSkillsAsLLMFunctions(userPermissions)
            .Where(function => allowedNames.Contains(function.Name))
            .ToList();

        return (functions, allowedNames);
    }

    private async Task<(List<ToolResultEntry> Entries, bool ContainsExternalContent, bool ContainsThirdPartyContent)> ExecuteToolCallsAsync(
        IReadOnlyList<LLMFunctionCall> calls,
        HashSet<string> allowedNames,
        SkillExecutionContext context,
        List<string> toolsUsed,
        CancellationToken cancellationToken)
    {
        var entries = new List<ToolResultEntry>();
        var containsExternalContent = false;
        var containsThirdPartyContent = false;

        foreach (var call in calls)
        {
            if (!allowedNames.Contains(call.FunctionName))
            {
                _logger.LogWarning(
                    "Read-only research blocked non-read-only tool call {FunctionName}", call.FunctionName);
                entries.Add(new ToolResultEntry(call.FunctionName, ToolNotAvailableMarker));
                continue;
            }

            var result = await _skillBridge.ExecuteSkillFromLLMCallAsync(
                new LLMFunctionCall { FunctionName = call.FunctionName, Parameters = call.Parameters },
                context,
                cancellationToken);

            toolsUsed.Add(call.FunctionName);
            var entry = new ToolResultEntry(
                call.FunctionName,
                string.IsNullOrEmpty(result.Message) ? null : result.Message,
                result.ContainsExternalContent);
            containsExternalContent |= ToolResultFormatter.IsUntrusted(entry);
            containsThirdPartyContent |= result.ContainsThirdPartyContent
                || UntrustedSkillOutputs.IsThirdPartyAuthored(call.FunctionName);
            entries.Add(entry);
        }

        return (entries, containsExternalContent, containsThirdPartyContent);
    }

    private async Task<string> RunFinalSynthesisAsync(
        LLMModel model,
        ILLMProvider provider,
        string currentMessage,
        List<ProviderMessage> runningHistory,
        string fallbackContent,
        CancellationToken cancellationToken)
    {
        var response = await provider.ProcessAsync(
            BuildRequest(model, currentMessage, runningHistory, functions: [], forceSynthesis: true),
            cancellationToken);

        if (response.Success && AnswerPlaceholder.Visible(response.Content) is { Length: > 0 } synthesis)
        {
            return synthesis;
        }

        return fallbackContent;
    }

    private static LLMProviderRequest BuildRequest(
        LLMModel model,
        string message,
        List<ProviderMessage> history,
        List<LLMFunction> functions,
        bool forceSynthesis)
    {
        var systemPrompt = forceSynthesis
            ? ReadOnlyResearchConstants.SystemPrompt + "\n\n" + ReadOnlyResearchConstants.SynthesisInstruction
            : ReadOnlyResearchConstants.SystemPrompt;

        return new LLMProviderRequest
        {
            Message = message,
            SystemPrompt = systemPrompt,
            ModelId = model.ApiModelId,
            ConversationHistory = history,
            AvailableFunctions = functions,
            Temperature = ReadOnlyResearchConstants.Temperature,
            MaxTokens = ReadOnlyResearchConstants.MaxResponseTokens,
            SupportedParameters = model.SupportedParameters,
            CostPerInputToken = model.CostPerInputToken,
            CostPerOutputToken = model.CostPerOutputToken,
            ToolChoice = forceSynthesis ? null : ToolChoiceAuto
        };
    }

    private static ReadOnlyResearchResult BuildResult(
        string synthesis,
        int iterationsUsed,
        int toolCallCount,
        List<string> toolsUsed,
        bool containsExternalContent,
        bool containsThirdPartyContent)
    {
        var text = string.IsNullOrWhiteSpace(synthesis)
            ? ReadOnlyResearchConstants.NoFindingsMessage
            : synthesis.Trim();

        return new ReadOnlyResearchResult(
            text,
            iterationsUsed,
            toolCallCount,
            toolsUsed.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            ModelAvailable: true,
            ContainsExternalContent: containsExternalContent,
            ContainsThirdPartyContent: containsThirdPartyContent);
    }
}
