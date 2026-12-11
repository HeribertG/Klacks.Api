// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Domain.Models.Scheduling;

namespace Klacks.Api.Domain.Models.Assistant;

public class LLMContext
{
    public string Message { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;

    public List<string> UserRights { get; set; } = new();

    /// <summary>
    /// The caller's bearer token, carried so a mutating skill can re-present it on a self-call
    /// against the own REST API. Null on paths without a caller token.
    /// </summary>
    public BearerToken? AccessToken { get; set; }

    public List<LLMFunction> AvailableFunctions { get; set; } = new();

    public string? ConversationId { get; set; }

    /// <summary>
    /// Capped channel (CappedChannels) that dispatched this turn, copied from the command by the chat entry point and
    /// onto the SkillExecutionContext by LLMFunctionExecutor. Null for turns of a signed-in person.
    /// </summary>
    public string? CappedChannel { get; set; }

    /// <summary>
    /// Unique id of this chat turn, generated once at turn start and carried on the context so every
    /// consumer (trajectory capture, skill usage tracking, LLM usage row) writes the same key.
    /// This is the join key "turn -> chosen skill -> execution result" (W1.1).
    /// </summary>
    public Guid? TurnId { get; set; }

    /// <summary>
    /// True once a tool result of THIS turn carried text written by a third party outside the installation
    /// (UntrustedSkillOutputs.IsThirdPartyAuthored, or a wrapper relaying it). Set by LLMFunctionExecutor after each
    /// call, also after a call that threw, so a failing call cannot hide it. Copied onto every SkillExecutionContext of
    /// the turn; the autonomy gate then asks before any later mutating call. The context lives for exactly one chat
    /// turn on both chat loops.
    /// </summary>
    public bool ThirdPartyContentSeen { get; set; }

    public string? ModelId { get; set; }

    /// <summary>
    /// Provider type of the model resolved for this turn (W1.7). Set by both chat entry points so the
    /// skill executor can copy provider/model into skill_usage_records and every execution row carries
    /// the routing provenance of its turn.
    /// </summary>
    public Klacks.Api.Domain.Enums.LLMProviderType? ProviderId { get; set; }

    public string? Language { get; set; }

    public AssistantPageContext? PageContext { get; set; }

    /// <summary>
    /// Effective scheduling policy of the client currently in scope (PageContext.SelectedClientId),
    /// resolved in the Application layer when the turn is a scheduling task. Null when no client is in
    /// scope or the turn is not a scheduling task. Rendered as a tightly-scoped per-client rule block.
    /// </summary>
    public SchedulingPolicy? ScopedClientPolicy { get; set; }

    /// <summary>
    /// True when skill retrieval matched at least one non-always-on (domain) skill for this turn,
    /// i.e. the turn is a domain task rather than pure conversation. Used to omit the always-on world-model
    /// ontology block on purely conversational turns (token saving). Null means "unknown" → include the block
    /// (safe default; both chat paths compute this signal via ISkillToolsetAssembler).
    /// </summary>
    public bool? HasDomainSkillContext { get; set; }

    /// <summary>
    /// True when the message was sent from the hands-free voice conversation mode. Suppresses
    /// text-only affordances in the prompt (the SUGGESTION_FORMAT rule) since the user cannot
    /// interact with suggestion chips while speaking, and their generation delays the turn's end.
    /// </summary>
    public bool IsVoiceMode { get; set; }

    /// <summary>
    /// Ready-to-render system prompt block listing entities whose names were deterministically
    /// matched in the user message (canonical spelling plus visible id number), so the model
    /// copies the exact spelling into tool arguments instead of guessing. Null when no
    /// candidates were found; assembled in the Application layer (IEntityCandidateGrounder).
    /// </summary>
    public string? EntityGroundingBlock { get; set; }

    /// <summary>
    /// Ids of every agent memory already surfaced to the model as ambient context this turn (pinned,
    /// hybrid-matched and 1-hop expansion). Set once in PrepareContextAsync and read by
    /// LLMFunctionExecutor when building the SkillExecutionContext, so a same-turn get_ai_memories call
    /// can skip re-surfacing what the model already has. Null when memory retrieval did not run for
    /// this turn (e.g. no default agent, or the message was too short for semantic enrichment).
    /// </summary>
    public IReadOnlyList<Guid>? InjectedMemoryIds { get; set; }

    /// <summary>
    /// True for one-shot background calls (e.g. email intent extraction, spam classification) that are
    /// not a turn in a user-facing Klacksy conversation. Suppresses the entire Klacksy persona/tool-call
    /// system prompt, which otherwise pulls the model into an agentic role — announcing retries, apologizing
    /// for "confusion", or offering to call a tool — even though Message already carries complete,
    /// self-contained instructions and no tools are offered.
    /// </summary>
    public bool IsNonConversational { get; set; }

    /// <summary>
    /// Milliseconds the pre-LLM toolset assembly (skill loading, permission filter, retrieval and
    /// guarantee logic — retrieval being the dominant part) took for this turn. Set unconditionally
    /// by both chat entry points from SkillToolsetResult.AssemblyMs and persisted with the turn's
    /// usage row; null only on paths that never assign it (e.g. background one-shot calls).
    /// </summary>
    public long? ToolsetAssemblyMs { get; set; }

    /// <summary>
    /// Stopwatch timestamp taken when the turn started, i.e. before the toolset assembly. Used as the
    /// single clock behind the elapsedMs of every status event, so the browser sees one monotonic
    /// progress timeline across the layers instead of per-stage clocks starting at zero. Null on paths
    /// that never start a turn clock (background one-shot calls); elapsedMs is then omitted.
    /// </summary>
    public long? TurnStartTimestamp { get; set; }

    /// <summary>
    /// Name of the recipe forcing this turn's skill selection, null when none was resolved. Carried on
    /// the context rather than handed through the background-task signature because the context is the
    /// one object both chat entry points already share with the post-turn hooks: on the streaming path
    /// the plan is a local of the same method, on the non-streaming path it lives inside the multi-turn
    /// loop and would otherwise need a widened return tuple to escape.
    /// </summary>
    public string? ActiveRecipeName { get; set; }

    /// <summary>
    /// True when this turn ends on the recipe confirmation question rather than on an ask step or a tool
    /// call. Carried on the context for the same reason as <see cref="ActiveRecipeName"/>: the context is
    /// the one object both chat entry points share with the post-turn hooks.
    /// </summary>
    public bool RecipeAwaitingConfirmation { get; set; }

    /// <summary>
    /// True once THIS turn paused a recipe on an ask or confirmation step and persisted it for the next
    /// turn. Written by the recipe bookkeeping and read by whoever ends a turn without having it in reach:
    /// a stopped or interrupted turn must not record a correction anchor over a recipe that waits.
    /// </summary>
    public bool RecipePausedOnAsk { get; set; }

    /// <summary>
    /// True when THIS turn cleared a recipe's confirmation gate: the user affirmed the question the
    /// previous turn asked and the engine resumed the paused plan (TurnPreparationService). Written by
    /// the one place that makes that decision, so the learning pipeline no longer has to re-derive the
    /// confirmation from the message and can never disagree with the engine about it. Read by
    /// TrajectoryCaptureService, which resolves the preceding turn's pending gate as confirmed.
    /// </summary>
    public bool RecipeConfirmationAccepted { get; set; }

    /// <summary>
    /// True when THIS turn ABANDONED a recipe's confirmation gate: the user's reply to the question the
    /// previous turn asked was not an affirmation, so the engine aborted the run
    /// (TurnPreparationService). Mirror of <see cref="RecipeConfirmationAccepted"/> and carried for the
    /// same reason - the engine is the only place that knows a gate was abandoned, and the message alone
    /// cannot say it, since an ordinary turn that merely follows a gated one reads identically. Read by
    /// TrajectoryCaptureService, which then tells a plain refusal (declined, a verdict on the trigger)
    /// from a reply that took the conversation elsewhere (redirected, no verdict at all).
    /// </summary>
    public bool RecipeConfirmationDeclined { get; set; }

    /// <summary>
    /// True when a planning-profile setup or an order review is open in the conversation, copied by the chat entry
    /// points from SkillToolsetResult.DraftLoopOpen. While a loop is open the user's replies answer its questions
    /// ("Passt, übernimm alle Vorschläge, keine Spesen."), so TurnPreparationService matches a fresh recipe by keyword
    /// trigger only: the semantic fallback ranked such an answer into unrelated group recipes (live 2026-10-28).
    /// </summary>
    public bool DraftLoopOpen { get; set; }

    /// <summary>
    /// The recipe this turn's message matched but the user may not run because a step skill needs a right the user lacks
    /// (TurnPreparationService). Null on every turn that found nothing to refuse. Turn-scoped on purpose: it lives on the
    /// context, not on the recipe engine, which can serve several turns.
    /// </summary>
    public RecipeDenial? RecipeDenial { get; set; }

    /// <summary>
    /// Volatile system note of a correction turn: what the previous turn called, what the user
    /// corrected, the language to answer in and the pre-formulated opening sentence the answer must
    /// carry. Null on every ordinary turn. Set by both chat entry points before ILLMService runs,
    /// because the toolset - and therefore the note's content - is final before the loop starts.
    /// The note is combined into the turn's VOLATILE prompt rather than into the per-iteration note
    /// slot: the pending/recipe/plan notes are alternatives to each other, while a correction note
    /// applies to every iteration of the turn it belongs to. It therefore also counts against
    /// ConversationHistoryBudget.HistoryBudgetFor and shrinks a correction turn's history budget by its own length
    /// (~120 tokens), which is harmless - MinHistoryBudgetTokens remains the floor and the note lives
    /// exactly one turn.
    /// </summary>
    public string? CorrectionNote { get; set; }

    /// <summary>
    /// Ready-to-send clarification question of a correction whose re-routing produced two candidates
    /// within CorrectionAmbiguityTolerance. When set, the turn answers with exactly this text and makes
    /// no provider call at all - the one case in which the assistant asks before acting.
    /// </summary>
    public string? CorrectionClarificationReply { get; set; }

    /// <summary>
    /// True when the graceful-correction path engaged this turn. Written by all three context builders;
    /// read by TrajectoryCaptureService.MarkImplicitCorrectionAsync to tell "user corrected and we
    /// re-routed" from "user corrected and nothing happened" (CorrectionTypes.GracefulRerouted vs.
    /// Implicit) - the pending-confirmation gate itself reads <see cref="CorrectionUndoOffered"/> instead.
    /// </summary>
    public bool GracefulCorrectionApplied { get; set; }

    /// <summary>
    /// True only when this turn actually HELD a correction-undo token, i.e. the entry point's
    /// Create call returned without throwing. Deliberately narrower than
    /// <see cref="GracefulCorrectionApplied"/>: a correction turn that offers no undo (no inverse,
    /// zero candidates, a clarification, or a failed store write) leaves no fresh row of its own,
    /// so TurnPreparationService.ResolvePendingConfirmation must still settle whatever token an
    /// earlier turn left behind. Reading the wider flag there let a predecessor's undo survive a
    /// correction turn and be redeemed by an unrelated "yes" one turn later.
    /// </summary>
    public bool CorrectionUndoOffered { get; set; }

    /// <summary>
    /// Cancelled when the turn's owner asks for a cooperative stop. Distinct from the HTTP request token on
    /// purpose: a stop lets the turn finish cleanly and persist what happened. None on paths that offer no stop.
    /// </summary>
    public CancellationToken StopToken { get; set; }

    /// <summary>
    /// True when the turn-intent classifier read this turn as a confident question in an enabled locale while the
    /// mutation detector matched a state-changing word. Lifts only the detector's reason to force a tool call
    /// (ToolChoicePolicy.MutationForcesToolCall); navigation, recipe and confirmation forcing, the no-tool nudge and
    /// the completion-claim guards keep reading the raw detector signal. Set by every chat entry point from
    /// SkillToolsetResult.TurnIntentVetoesForcedToolCall.
    /// </summary>
    public bool TurnIntentVetoesForcedToolCall { get; set; }

    /// <summary>
    /// How this turn's skill retrieval was ordered, copied by the chat entry points from SkillToolsetResult.SkillRerank;
    /// TrajectoryCaptureService records it for the skill rerank threshold tuner. Null when no skill pass ran.
    /// </summary>
    public SkillRerankObservation? SkillRerank { get; set; }

    /// <summary>
    /// Explanation depth resolved for the user of this turn (persisted override, usage heuristic or beginner
    /// default). Set by every chat entry point via IExplainDepthResolver; rendered as a style block in the volatile
    /// prompt and copied onto the SkillExecutionContext. Null on paths without a resolvable user.
    /// </summary>
    public ExplainDepthProfile? ExplainDepth { get; set; }

    /// <summary>
    /// Volatile system note of the turn that follows an accepted explain offer: the curated content to explain from and
    /// the instruction to stay on it and to ask again whether to proceed. Null on every other turn. Set by both chat entry
    /// points through IGateExplainOfferService.PrepareTurnAsync before ILLMService runs and combined into the volatile
    /// prompt like CorrectionNote, so it applies to every iteration of its one turn.
    /// </summary>
    public string? ExplainOfferNote { get; set; }

    /// <summary>
    /// The explain offer the user accepted this turn (topic, gate skill, fingerprint of the held token), null when none.
    /// Read after the turn by IGateExplainOfferService.AugmentRepliesAsync to renew exactly the confirmation the offer was
    /// made at and to offer yes/no again.
    /// </summary>
    public ExplainOfferAcceptance? ExplainOfferAcceptance { get; set; }
}
