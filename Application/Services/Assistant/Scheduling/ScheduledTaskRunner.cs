// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Executes due scheduled tasks deterministically. Per tick it reads the due tasks, decides per task
/// (fire / skip-stale) via <see cref="ScheduledTaskDuePolicy"/>, atomically claims the occurrence so it
/// cannot double-fire, runs the resolved action — a static reminder, or a single skill under a token
/// minted for the owner at fire time with the autonomy gate bypassed (consent was given when the
/// schedule was created) — delivers the result to the owner (always stashed as a durable pending note
/// first, additionally sent live and then acknowledged when the owner is connected) and records the
/// outcome. No LLM and no further user input are involved at
/// fire time. Rights come from the owner's CURRENT roles, not from a set frozen at authoring time, so a
/// revoked role takes effect on the next run; a task authored over MCP (ExternalAgentAccessMode set) is
/// capped at Authorised and runs with that access mode, like the MCP call that created it. Because nobody is there to confirm anything, skill actions
/// pass <see cref="IUnattendedSkillPolicy"/> first, judged against the owner's CURRENT autonomy level.
/// A refusal there disables the task instead of retrying it every tick — except when its cause is one
/// the owner can still fix from the outside (see <see cref="UnattendedDenyReasonClassification"/>),
/// which pauses the task and keeps both the owner's enabled intent and the schedule, so the owner can
/// lift it again. The policy states cause and remedy only; the sentence saying which of the two
/// follow-ups was applied — and how to undo it — is composed here, because only the caller knows.
/// A refusal to mint a token leaves the task untouched — that condition is usually temporary.
/// </summary>

using System.Text.Json;
using Klacks.Api.Domain.Constants;
using Klacks.Api.Domain.Enums;
using Klacks.Api.Domain.Interfaces.Assistant;
using Klacks.Api.Domain.Models.Assistant;
using Microsoft.Extensions.Logging;
using Klacks.Api.Domain.Common;

namespace Klacks.Api.Application.Services.Assistant.Scheduling;

public sealed class ScheduledTaskRunner : IScheduledTaskRunner
{
    private static readonly TimeSpan CatchUpWindow = TimeSpan.FromMinutes(15);
    private const int MaxResultLength = 500;
    private const string NoteTopic = "scheduled-task";

    private const string PauseFollowUpText =
        "The task was paused, not disabled: it stays switched on and keeps its schedule. Once the cause " +
        "above is fixed, ask me to schedule it again under the same name and it resumes.";

    private const string DisableFollowUpText =
        "The task was disabled and its schedule dropped; create it again once the cause above is fixed.";

    private readonly IScheduledTaskRepository _repository;
    private readonly ISkillExecutor _skillExecutor;
    private readonly IAssistantNotificationService _notification;
    private readonly IPendingUserNoteRepository _pendingNotes;
    private readonly IAgentRepository _agentRepository;
    private readonly IUnattendedSkillPolicy _unattendedPolicy;
    private readonly IAgentAutonomyPreferenceRepository _autonomyRepository;
    private readonly IInternalTokenIssuer _internalTokenIssuer;
    private readonly ILogger<ScheduledTaskRunner> _logger;
    private readonly ScheduledTaskDuePolicy _policy = new();

    public ScheduledTaskRunner(
        IScheduledTaskRepository repository,
        ISkillExecutor skillExecutor,
        IAssistantNotificationService notification,
        IPendingUserNoteRepository pendingNotes,
        IAgentRepository agentRepository,
        IUnattendedSkillPolicy unattendedPolicy,
        IAgentAutonomyPreferenceRepository autonomyRepository,
        IInternalTokenIssuer internalTokenIssuer,
        ILogger<ScheduledTaskRunner> logger)
    {
        _repository = repository;
        _skillExecutor = skillExecutor;
        _notification = notification;
        _pendingNotes = pendingNotes;
        _agentRepository = agentRepository;
        _unattendedPolicy = unattendedPolicy;
        _autonomyRepository = autonomyRepository;
        _internalTokenIssuer = internalTokenIssuer;
        _logger = logger;
    }

    public async Task RunDueAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var due = await _repository.GetDueAsync(now, cancellationToken);
        if (due.Count == 0)
        {
            return;
        }

        foreach (var task in due)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await ProcessOneAsync(task, now, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Scheduled task {TaskId} failed", task.Id);
            }
        }
    }

    private async Task ProcessOneAsync(ScheduledTask task, DateTime now, CancellationToken cancellationToken)
    {
        var decision = _policy.Decide(task.NextRunUtc, now, CatchUpWindow);
        if (decision == ScheduledTaskRunDecision.NotDue)
        {
            return;
        }

        var newNext = CronSchedule.GetNextOccurrenceUtc(task.CronExpression, task.TimeZoneId, now);

        var claimed = await _repository.TryClaimAsync(task.Id, task.NextRunUtc, newNext, cancellationToken);
        if (!claimed)
        {
            return;
        }

        if (decision == ScheduledTaskRunDecision.SkipStale)
        {
            _logger.LogInformation("Scheduled task {TaskId} occurrence skipped as stale; advanced to {Next}", task.Id, newNext);
            await RecordOutcomeAsync(
                task,
                now,
                ScheduledTaskRunStatus.Skipped,
                "Missed while the server was offline at the scheduled time; advanced to the next run.",
                newNext,
                incrementRun: false,
                ScheduledTaskFollowUp.None,
                cancellationToken);
            return;
        }

        var (status, body, followUp) = await ExecuteActionAsync(task, cancellationToken);
        await DeliverAsync(task, body, cancellationToken);
        await RecordOutcomeAsync(
            task,
            now,
            status,
            body,
            newNext,
            incrementRun: followUp != ScheduledTaskFollowUp.Pause,
            followUp,
            cancellationToken);
    }

    private async Task<(string Status, string Body, ScheduledTaskFollowUp FollowUp)> ExecuteActionAsync(ScheduledTask task, CancellationToken cancellationToken)
    {
        if (string.Equals(task.ActionType, ScheduledTaskActionTypes.Reminder, StringComparison.OrdinalIgnoreCase))
        {
            return (ScheduledTaskRunStatus.Ok, task.MessageText ?? string.Empty, ScheduledTaskFollowUp.None);
        }

        if (string.IsNullOrWhiteSpace(task.SkillName))
        {
            return (ScheduledTaskRunStatus.Error, "No skill configured for this task.", ScheduledTaskFollowUp.None);
        }

        // The run acts under a freshly minted token carrying the owner's CURRENT roles, not the
        // permission set frozen when the schedule was created — revoking a role now takes effect on the
        // next run. A refusal does NOT disable the task: a locked-out account gets unlocked and a
        // missing role gets granted, so the task must survive to run again once that happens.
        // A task authored over MCP keeps the MCP ceiling: the owner's current roles are capped at Authorised,
        // otherwise an Admin's Write token could schedule work that later runs with full Admin rights.
        var roleCeiling = task.ExternalAgentAccessMode.HasValue ? Roles.Authorised : null;
        var token = await _internalTokenIssuer.IssueForOwnerAsync(task.OwnerUserId, roleCeiling, cancellationToken);
        if (!token.Success)
        {
            _logger.LogWarning(
                "Scheduled task {TaskId} could not run skill {SkillName}: {Reason}",
                task.Id, task.SkillName, token.Reason);
            return (ScheduledTaskRunStatus.Error, token.Reason!, ScheduledTaskFollowUp.None);
        }

        var ownerPermissions = Permissions.ExpandRoles(token.Roles);
        var autonomyLevel = await GetAutonomyLevelAsync(task.OwnerUserId, cancellationToken);
        var parameters = ParseParameters(task.ParametersJson);
        var decision = _unattendedPolicy.Decide(new UnattendedSkillRequest(
            task.SkillName,
            ownerPermissions,
            autonomyLevel,
            UnattendedExecutionKind.ScheduledTask,
            task.AllowIrreversibleUnattended,
            parameters));

        if (!decision.Allowed)
        {
            var followUp = UnattendedDenyReasonClassification.IsOwnerFixable(decision.DenyReason)
                ? ScheduledTaskFollowUp.Pause
                : ScheduledTaskFollowUp.Disable;

            _logger.LogWarning(
                "Scheduled task {TaskId} refused before running skill {SkillName} ({DenyReason}, follow-up {FollowUp}): {Reason}",
                task.Id, task.SkillName, decision.DenyReason, followUp, decision.Reason);

            return (ScheduledTaskRunStatus.Error, DescribeRefusal(decision.Reason!, followUp), followUp);
        }

        var context = new SkillExecutionContext
        {
            UserId = task.OwnerUserId,
            TenantId = Guid.Empty,
            UserName = task.OwnerUserName,
            UserPermissions = ownerPermissions,
            AccessToken = token.Token,
            UserTimezone = task.TimeZoneId,
            SessionId = $"scheduled-task:{task.Id}",
            BypassAutonomyGate = true,
            ExternalAgentAccessMode = task.ExternalAgentAccessMode
        };

        var invocation = new SkillInvocation
        {
            SkillName = task.SkillName,
            Parameters = parameters
        };

        SkillResult result;
        using (ExecutionPrincipal.Begin(task.OwnerUserId))
        {
            result = await _skillExecutor.ExecuteAsync(invocation, context, cancellationToken);
        }

        var message = string.IsNullOrWhiteSpace(result.Message) ? "Done." : result.Message!;
        return result.Success
            ? (ScheduledTaskRunStatus.Ok, message, ScheduledTaskFollowUp.None)
            : (ScheduledTaskRunStatus.Error, message, ScheduledTaskFollowUp.None);
    }

    /// <summary>
    /// Appends the follow-up the runner actually applied to the policy's cause-and-remedy text, so the
    /// owner is told in one message why the run was refused, what to change and what state the task is
    /// in now. Without the second half a paused task reads exactly like a disabled one.
    /// </summary>
    /// <param name="policyReason">Cause and remedy as reported by the unattended policy.</param>
    /// <param name="followUp">What the runner did to the task after the refusal.</param>
    private static string DescribeRefusal(string policyReason, ScheduledTaskFollowUp followUp)
    {
        return followUp switch
        {
            ScheduledTaskFollowUp.Pause => $"{policyReason} {PauseFollowUpText}",
            ScheduledTaskFollowUp.Disable => $"{policyReason} {DisableFollowUpText}",
            _ => policyReason
        };
    }

    private async Task<AutonomyLevel> GetAutonomyLevelAsync(Guid ownerUserId, CancellationToken cancellationToken)
    {
        var row = await _autonomyRepository.GetAsync(ownerUserId.ToString(), cancellationToken);
        return row?.Level ?? AutonomyDefaults.DefaultLevel;
    }

    /// <summary>
    /// Stashes the result durably BEFORE attempting live delivery, then acknowledges the stashed note
    /// once the proactive message has been sent. Stashing only in the offline branch loses the message
    /// outright whenever the presence check is a false positive or the live send fails.
    /// </summary>
    private async Task DeliverAsync(ScheduledTask task, string body, CancellationToken cancellationToken)
    {
        var message = $"⏰ **{task.Name}**\n\n{body}".Trim();
        var userId = task.OwnerUserId.ToString();

        var note = await StashPendingNoteAsync(task, message, cancellationToken);

        if (!await _notification.IsUserConnectedAsync(userId))
        {
            return;
        }

        await _notification.SendProactiveMessageAsync(userId, message);
        await AcknowledgeStashedNoteAsync(note, cancellationToken);
    }

    private async Task<PendingUserNote?> StashPendingNoteAsync(ScheduledTask task, string message, CancellationToken cancellationToken)
    {
        var agent = await _agentRepository.GetDefaultAgentAsync(cancellationToken);
        if (agent is null)
        {
            _logger.LogWarning("No default agent; cannot stash pending note for scheduled task {TaskId}", task.Id);
            return null;
        }

        var note = new PendingUserNote
        {
            Id = Guid.NewGuid(),
            AgentId = agent.Id,
            UserId = task.OwnerUserId,
            Content = message,
            Topic = NoteTopic
        };

        await _pendingNotes.AddAsync(note, cancellationToken);
        return note;
    }

    /// <summary>
    /// Marks a stashed note delivered after the live send, so the assistant never relays it a second
    /// time. A failure here is logged and swallowed: the user already has the message, and aborting the
    /// run would additionally skip the outcome bookkeeping.
    /// </summary>
    private async Task AcknowledgeStashedNoteAsync(PendingUserNote? note, CancellationToken cancellationToken)
    {
        if (note?.UserId is not { } userId)
        {
            return;
        }

        try
        {
            await _pendingNotes.MarkDeliveredAsync(note.AgentId, userId, new[] { note.Id }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Pending note {NoteId} was delivered live but could not be marked delivered",
                note.Id);
        }
    }

    private async Task RecordOutcomeAsync(
        ScheduledTask task,
        DateTime now,
        string status,
        string resultText,
        DateTime? newNext,
        bool incrementRun,
        ScheduledTaskFollowUp followUp,
        CancellationToken cancellationToken)
    {
        task.LastRunUtc = now;
        task.LastStatus = status;
        task.LastResult = Truncate(resultText);
        task.NextRunUtc = newNext;

        if (incrementRun)
        {
            task.RunCount += 1;
        }

        // A pause keeps IsEnabled and NextRunUtc: the owner's on/off intent is untouched and the schedule
        // survives, so lifting the pause is a pure toggle instead of a recreation.
        if (followUp == ScheduledTaskFollowUp.Pause)
        {
            task.Pause(Truncate(resultText));
        }

        if (followUp == ScheduledTaskFollowUp.Disable || (task.MaxRuns is { } max && task.RunCount >= max))
        {
            task.IsEnabled = false;
            task.NextRunUtc = null;
        }

        await _repository.UpdateAsync(task, cancellationToken);
    }

    private static Dictionary<string, object> ParseParameters(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new Dictionary<string, object>();
        }

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, object>>(json) ?? new Dictionary<string, object>();
        }
        catch (JsonException)
        {
            return new Dictionary<string, object>();
        }
    }

    private static string Truncate(string value)
    {
        return value.Length <= MaxResultLength ? value : value[..MaxResultLength];
    }
}
