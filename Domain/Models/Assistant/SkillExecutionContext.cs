// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Domain.Constants;
using Klacks.Api.Domain.Enums;

namespace Klacks.Api.Domain.Models.Assistant;

public record SkillExecutionContext
{
    public required Guid UserId { get; init; }
    public required Guid TenantId { get; init; }
    public required string UserName { get; init; }
    public required IReadOnlyList<string> UserPermissions { get; init; }
    public string? CurrentPage { get; init; }
    public IReadOnlyList<Guid>? SelectedEntityIds { get; init; }
    public string? UserTimezone { get; init; }

    /// <summary>
    /// UI language code of the calling user (e.g. "de", "en", "pt", "zh-CN"), copied from
    /// <see cref="LLMContext.Language"/> by the executor. Passed to
    /// <c>GetParameter</c> so an ambiguous date such as "03/04/2026" is read the way that user wrote
    /// it instead of the way the server's process culture would read it. Null on paths that do not
    /// know the language; the parser then keeps its default culture list.
    /// </summary>
    public string? UserLanguage { get; init; }
    public LLMProviderType? ProviderId { get; init; }
    public string? ModelId { get; init; }
    public string? SessionId { get; init; }
    public bool BypassAutonomyGate { get; init; }

    /// <summary>
    /// Whether the chat turn this call belongs to has already read text written by a third party outside the
    /// installation (web page, e-mail sender, messenger correspondent), taken from LLMContext.ThirdPartyContentSeen
    /// by LLMFunctionExecutor on every call of a chat turn. True makes the autonomy gate hold a mutating call that
    /// would otherwise run unasked; false means the turn tracked it and saw none. Null means "not a tracked chat
    /// turn": MCP, REST skill endpoints, the execute-function endpoints and the learning replay, which keep the
    /// risk-class decision alone. Never filled from the LLM's parameter dictionary.
    /// </summary>
    public bool? ThirdPartyContentSeenInTurn { get; init; }
    public bool SupportsUiActions { get; init; }

    /// <summary>
    /// Proof that the user themselves answered the question a held action raised, set ONLY by the chat loop when the
    /// user's own message of this turn is an explicit yes. Never filled from the LLM's parameter dictionary, and never
    /// by a client endpoint (execute-function, skills/execute), because those carry requests a model controls. None (the
    /// default, also on MCP and every background path) means a confirmation token cannot be redeemed by this call.
    /// </summary>
    public UserConfirmationEvidence UserConfirmation { get; init; }

    /// <summary>
    /// Channel a confirmation token issued by this call belongs to: Mcp for every call that arrives over the MCP
    /// endpoint (ExternalAgentAccessMode is set on all of them), Chat otherwise. Tokens are only redeemable on the
    /// channel that issued them.
    /// </summary>
    public string ConfirmationChannel => ExternalAgentAccessMode.HasValue
        ? PendingConfirmationChannels.Mcp
        : PendingConfirmationChannels.Chat;

    /// <summary>
    /// Join key to the chat turn (W1.1), copied from <see cref="LLMContext.TurnId"/> by the executor.
    /// Null on paths that are not a user-facing chat turn (background one-shots, evals).
    /// </summary>
    public Guid? TurnId { get; init; }

    /// <summary>
    /// The caller's bearer token, re-presented when a skill mutates state through the own REST API so
    /// that [Authorize], validation and the request log apply to it like to any other client. Null on
    /// paths that have no caller token; mutating skills must then fail closed rather than write
    /// directly.
    /// </summary>
    public BearerToken? AccessToken { get; init; }

    /// <summary>
    /// Owner the <see cref="AccessToken"/> was minted for on a background path, so long-running work can
    /// mint a fresh one between steps. An internal token deliberately lives only minutes; a plan whose
    /// steps involve LLM calls or a wizard run can outlast it, and the later steps would then fail with
    /// an authentication error rather than a domain one. Null for interactive callers — their token is
    /// the user's own and must never be silently replaced.
    /// </summary>
    public Guid? TokenRenewalOwnerId { get; init; }

    /// <summary>
    /// Access mode of an external agent calling through the MCP endpoint (Read or Write); null on every
    /// other path (chat, REST skill endpoint, background jobs). Wrapper skills that run other skills
    /// themselves (run_analysis' research sub-loop) use it to stay within what the caller may reach over
    /// MCP directly: the MCP exposure policy and, under Read, the read-mode policy.
    /// </summary>
    public PersonalAccessTokenAccessMode? ExternalAgentAccessMode { get; init; }

    /// <summary>
    /// Capped channel (CappedChannels) that dispatched this turn, set ONLY by the channel's own entry point and carried
    /// through ProcessLLMMessageCommand and LLMContext, never read from the LLM's parameter dictionary. Together with
    /// ExternalAgentAccessMode it tells SkillExecutorService, the plan and schedule authoring skills and the research
    /// sub-loop that CappedChannelSkillExclusions applies. Null on chat, REST and background paths.
    /// </summary>
    public string? CappedChannel { get; init; }

    /// <summary>
    /// Ids of memories already injected into the system prompt this turn (ambient retrieval). Null
    /// when unknown/not a chat turn. Consumed by GetAiMemoriesSkill to avoid duplicating full-text
    /// memory content the model already has in context.
    /// </summary>
    public IReadOnlyList<Guid>? InjectedMemoryIds { get; init; }

    /// <summary>
    /// UTC instant an inbound message (email or messenger) was received, set ONLY by the inbound action
    /// orchestrator from its own source record. Never filled from the LLM's parameter dictionary, so a model
    /// cannot claim an inbound origin or back-date a report; skills that record when something was reported
    /// (cover_absence) treat a set value as "reported via the inbound channel at this instant". Null everywhere else.
    /// </summary>
    public DateTime? InboundReceivedAtUtc { get; init; }

    /// <summary>
    /// The user's confirmed consent to overwrite the newer changes of a stale scenario, set ONLY by
    /// confirm_pending_action when it redeems a token of purpose PendingConfirmationPurposes.StaleScenarioOverwrite
    /// for accept_scenario. Never filled from the LLM's parameter dictionary, so neither a model nor a background path
    /// (plan step, scheduled task, inbound, proactive) can claim it. Null everywhere else.
    /// </summary>
    public StaleScenarioOverwriteAcknowledgement? StaleScenarioOverwriteAcknowledgement { get; init; }

    /// <summary>
    /// The facts the user was shown and confirmed, set ONLY by confirm_pending_action from the redeemed row. Never filled
    /// from the LLM's parameter dictionary and never on a background path, so neither a model nor a plan step, scheduled
    /// task, inbound or proactive run can claim it. A skill whose preview provider binds facts refuses to run without it
    /// and compares it with its own freshly computed plan right before it writes. Null everywhere else.
    /// </summary>
    public ConfirmationBinding? ConfirmedActionBinding { get; init; }

    /// <summary>
    /// Explanation depth of the calling user, copied from <see cref="LLMContext.ExplainDepth"/> by the executor.
    /// Knowledge happens choose their stages from it; null (background paths, page-knowledge injection) is treated
    /// like a beginner.
    /// </summary>
    public ExplainDepthProfile? ExplainDepth { get; init; }
}
