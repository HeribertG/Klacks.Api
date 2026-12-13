// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Domain.Common;
using Klacks.Api.Domain.Interfaces.Settings;
using Klacks.Api.Domain.Models.Associations;
using Klacks.Api.Domain.Models.Authentification;
using Klacks.Api.Domain.Models.CalendarSelections;
using Klacks.Api.Domain.Models.Email;
using Klacks.Api.Domain.Models.Geocoding;
using Klacks.Api.Domain.Models.Histories;
using Klacks.Api.Domain.Models.Inbound;
using Klacks.Api.Domain.Models.Imports;
using Klacks.Api.Domain.Models.Assistant;
using Klacks.Api.Domain.Models.Assistant.Escalation;
using Klacks.Api.Domain.Models.Exports;
using Klacks.Api.Domain.Models.Exports.Klara;
using Klacks.Api.Domain.Models.Schedules;
using Klacks.Api.Domain.Models.Scheduling;
using Klacks.Api.Domain.Models.Settings;
using Klacks.Api.Domain.Models.Reports;
using Klacks.Api.Domain.Models.Klacksy;
using Klacks.Api.Domain.Constants;
using Klacks.Api.Domain.Enums;
using Klacks.Api.Domain.Models.Staffs;
using Klacks.Api.Infrastructure.Persistence.Configurations;
using Klacks.Api.KnowledgeIndex.Domain;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using System.Reflection;
using System.Security.Claims;

namespace Klacks.Api.Infrastructure.Persistence;

public class DataBaseContext : IdentityDbContext
{
    private readonly IHttpContextAccessor httpContextAccessor;
    private readonly ISettingsEncryptionService? settingsEncryptionService;
    private readonly ISettingsChangeVersion? settingsChangeVersion;
    private bool _hasPendingSettingsChange;

    public DataBaseContext(
        DbContextOptions<DataBaseContext> options,
        IHttpContextAccessor httpContextAccessor,
        ISettingsEncryptionService? settingsEncryptionService = null,
        ISettingsChangeVersion? settingsChangeVersion = null)
        : base(options)
    {
        this.httpContextAccessor = httpContextAccessor;
        this.settingsEncryptionService = settingsEncryptionService;
        this.settingsChangeVersion = settingsChangeVersion;
    }

    public DbSet<Absence> Absence { get; set; }  

    public DbSet<Address> Address { get; set; }  

    public DbSet<AddressGeocodingState> AddressGeocodingStates { get; set; }

    public DbSet<Annotation> Annotation { get; set; }  

    public virtual DbSet<AppUser> AppUser { get; set; }

    public DbSet<UserAbsencePeriod> UserAbsencePeriod { get; set; }

    public DbSet<BreakPlaceholder> BreakPlaceholder { get; set; }  

    public DbSet<AbsenceDetail> AbsenceDetail { get; set; }  

    public DbSet<CalendarRule> CalendarRule { get; set; }  

    public DbSet<CalendarSelection> CalendarSelection { get; set; }  

    public DbSet<Client> Client { get; set; }  

    public DbSet<ClientImportBatch> ClientImportBatches { get; set; }

    public DbSet<GeocodedLocality> GeocodedLocalities { get; set; }

    public DbSet<ClientScheduleDetail> ClientScheduleDetail { get; set; }  

    public DbSet<Communication> Communication { get; set; }  

    public DbSet<CommunicationType> CommunicationType { get; set; }  

    public DbSet<Countries> Countries { get; set; }  

    public DbSet<Group> Group { get; set; }  

    public DbSet<GroupItem> GroupItem { get; set; }

    public DbSet<ClientShiftPreference> ClientShiftPreference { get; set; }

    public DbSet<ClientQualification> ClientQualification { get; set; }

    public DbSet<ClientSortPreference> ClientSortPreference { get; set; }

    public DbSet<Qualification> Qualification { get; set; }

    public DbSet<QualificationCountry> QualificationCountry { get; set; }

    public DbSet<ShiftRequiredQualification> ShiftRequiredQualification { get; set; }

    public DbSet<History> History { get; set; }

    public DbSet<Macro> Macro { get; set; }

    public DbSet<Membership> Membership { get; set; }  

    public DbSet<PostcodeCH> PostcodeCH { get; set; }  

    public virtual DbSet<RefreshToken> RefreshToken { get; set; }

    public DbSet<PersonalAccessToken> PersonalAccessTokens { get; set; }

    public DbSet<OAuthClient> OAuthClients { get; set; }

    public DbSet<SelectedCalendar> SelectedCalendar { get; set; }

    public DbSet<Settings> Settings { get; set; }

    public DbSet<Branch> Branch { get; set; }

    public DbSet<Shift> Shift { get; set; }

    public DbSet<ShiftDayAssignment> ShiftDayAssignments { get; set; }

    public DbSet<ScheduleCell> ScheduleCells { get; set; }

    public DbSet<ClientAvailabilityScheduleEntry> ClientAvailabilityScheduleEntries { get; set; }

    public DbSet<ContainerTemplate> ContainerTemplate { get; set; }

    public DbSet<ContainerTemplateItem> ContainerTemplateItem { get; set; }

    public DbSet<ContainerShiftOverride> ContainerShiftOverrides { get; set; }

    public DbSet<ContainerShiftOverrideItem> ContainerShiftOverrideItems { get; set; }

    public DbSet<WizardTrainingRun> WizardTrainingRuns { get; set; }

    public DbSet<ContainerLock> ContainerLock { get; set; }

    public DbSet<State> State { get; set; }

    public DbSet<Work> Work { get; set; }

    public DbSet<WorkSoftening> WorkSoftening { get; set; }

    public DbSet<PeriodAuditLog> PeriodAuditLog { get; set; }

    public DbSet<ExportLog> ExportLog { get; set; }

    public DbSet<ExportLogItem> ExportLogItem { get; set; }

    public DbSet<ExportFormatOverride> ExportFormatOverride { get; set; }

    public DbSet<KlaraSendRun> KlaraSendRun { get; set; }

    public DbSet<KlaraSendLedgerEntry> KlaraSendLedgerEntry { get; set; }

    public DbSet<SealedDay> SealedDay { get; set; }

    public DbSet<Break> Break { get; set; }

    public DbSet<WorkChange> WorkChange { get; set; }

    public DbSet<SurchargeItem> SurchargeItem { get; set; }

    public DbSet<Expenses> Expenses { get; set; }

    public DbSet<ScheduleNote> ScheduleNotes { get; set; }

    public DbSet<ScheduleCommand> ScheduleCommands { get; set; }

    public DbSet<AnalyseScenario> AnalyseScenarios { get; set; }

    public DbSet<AnalyseScenarioVariant> AnalyseScenarioVariants { get; set; }

    public DbSet<ReplacementRequest> ReplacementRequests { get; set; }

    public DbSet<WizardRunCapture> WizardRunCapture { get; set; }

    public DbSet<WizardRunCaptureWork> WizardRunCaptureWork { get; set; }

    public DbSet<ShiftExpenses> ShiftExpenses { get; set; }

    public DbSet<ScheduleChange> ScheduleChange { get; set; }

    public DbSet<ClientPeriodHours> ClientPeriodHours { get; set; }

    public DbSet<PeriodCapRule> PeriodCapRule { get; set; }

    public DbSet<HolidayWorkExemptionRule> HolidayWorkExemptionRule { get; set; }

    public DbSet<RestDayRotationRule> RestDayRotationRule { get; set; }

    public DbSet<CounterRule> CounterRule { get; set; }

    public DbSet<PlanningConstraint> PlanningConstraint { get; set; }

    public DbSet<CompensatoryRestObligation> CompensatoryRestObligation { get; set; }

    public DbSet<RestrictedTimeWindowRule> RestrictedTimeWindowRule { get; set; }

    public DbSet<CompanyRule> CompanyRule { get; set; }

    public DbSet<MacroAssignmentHistory> MacroAssignmentHistory { get; set; }

    public DbSet<IndividualPeriod> IndividualPeriod { get; set; }

    public DbSet<Period> Period { get; set; }

    public DbSet<MonthlyTargetHours> MonthlyTargetHours { get; set; }

    public DbSet<AssignedGroup> AssignedGroup { get; set; }  

    public DbSet<GroupVisibility> GroupVisibility { get; set; }

    public DbSet<Contract> Contract { get; set; }

    public DbSet<ClientContract> ClientContract { get; set; }

    public DbSet<ClientAvailability> ClientAvailability { get; set; }

    public DbSet<ClientImage> ClientImage { get; set; }

    // LLM DbSets
    public DbSet<LLMProvider> LLMProviders { get; set; }

    public DbSet<LLMModel> LLMModels { get; set; }

    public DbSet<LLMUsage> LLMUsages { get; set; }

    public DbSet<LLMPseudonym> LLMPseudonyms { get; set; }

    public DbSet<LLMConversation> LLMConversations { get; set; }

    public DbSet<LLMMessage> LLMMessages { get; set; }

    public DbSet<LLMSyncNotification> LLMSyncNotifications { get; set; }

    // Skill DbSets
    public DbSet<SkillUsageRecord> SkillUsageRecords { get; set; }

    // Identity Provider DbSets
    public DbSet<IdentityProvider> IdentityProviders { get; set; }

    public DbSet<IdentityProviderSyncLog> IdentityProviderSyncLogs { get; set; }

    // ERP Drop Point DbSets
    public DbSet<ErpDropPoint> ErpDropPoints { get; set; }

    public DbSet<ErpImportFile> ErpImportFiles { get; set; }

    // Agent Architecture DbSets
    public DbSet<Agent> Agents { get; set; }
    public DbSet<AgentSoulSection> AgentSoulSections { get; set; }
    public DbSet<AgentSoulHistory> AgentSoulHistories { get; set; }
    public DbSet<AgentMemory> AgentMemories { get; set; }
    public DbSet<AgentMemoryTag> AgentMemoryTags { get; set; }
    public DbSet<PendingUserNote> PendingUserNotes { get; set; }
    public DbSet<PendingRecipeRow> PendingRecipes { get; set; }
    public DbSet<PendingConfirmationRow> PendingConfirmations { get; set; }
    public DbSet<PendingCompanyRuleDraftRow> PendingCompanyRuleDrafts { get; set; }
    public DbSet<AssistantLastActionRow> AssistantLastActions { get; set; }
    public DbSet<Klacks.Api.Domain.Models.Authentification.OAuth2StateRow> OAuth2States { get; set; }
    public DbSet<Klacks.Api.Domain.Models.Authentification.OAuthAuthorizationCodeRow> OAuthAuthorizationCodes { get; set; }
    public DbSet<Klacks.Api.Domain.Models.Schedules.JobTerminalStateRow> JobTerminalStates { get; set; }
    public DbSet<PendingPlanningProfileDraftRow> PendingPlanningProfileDrafts { get; set; }
    public DbSet<PendingOrderReviewDraftRow> PendingOrderReviewDrafts { get; set; }
    public DbSet<RecentEntityRow> RecentEntities { get; set; }
    public DbSet<AgentSession> AgentSessions { get; set; }
    public DbSet<AgentSessionMessage> AgentSessionMessages { get; set; }
    public DbSet<AgentSkill> AgentSkills { get; set; }
    public DbSet<AgentSkillExecution> AgentSkillExecutions { get; set; }
    public DbSet<AgentRecipe> AgentRecipes { get; set; }
    public DbSet<ScheduledTask> ScheduledTasks { get; set; }
    public DbSet<SkillRelation> SkillRelations { get; set; }
    public DbSet<MemoryRelation> MemoryRelations { get; set; }
    public DbSet<AgentPlan> AgentPlans { get; set; }
    public DbSet<GoalCandidate> GoalCandidates { get; set; }
    public DbSet<AgentTriggerPreferenceRow> AgentTriggerPreferences { get; set; }
    public DbSet<UserIntroTourState> UserIntroTourStates { get; set; }
    public DbSet<ProactiveTriggerDispatchRow> AgentTriggerDispatches { get; set; }
    public DbSet<AgentAutonomyPreferenceRow> AgentAutonomyPreferences { get; set; }
    public DbSet<EscalationChain> EscalationChains { get; set; }
    public DbSet<EscalationStage> EscalationStages { get; set; }
    public DbSet<AgentCondition> AgentConditions { get; set; }
    public DbSet<AgentConditionEvent> AgentConditionEvents { get; set; }
    public DbSet<AgentConditionGroup> AgentConditionGroups { get; set; }
    public DbSet<AgentTriggerGovernance> AgentTriggerGovernances { get; set; }
    public DbSet<StandingApproval> StandingApprovals { get; set; }

    // Global Agent Rules DbSets
    public DbSet<GlobalAgentRule> GlobalAgentRules { get; set; }
    public DbSet<GlobalAgentRuleHistory> GlobalAgentRuleHistories { get; set; }

    // UI Control Registry DbSet
    public DbSet<UiControl> UiControls { get; set; }

    // Navigation Target Synonym DbSet
    public DbSet<NavigationTargetSynonym> NavigationTargetSynonyms { get; set; }

    // Skill and Recipe Phrase DbSet
    public DbSet<SkillPhrase> SkillPhrases { get; set; }

    // Klacksy Learning Loop DbSets
    public DbSet<SkillLearningCluster> SkillLearningClusters { get; set; }
    public DbSet<SkillLearningCase> SkillLearningCases { get; set; }
    public DbSet<SkillLearningCandidate> SkillLearningCandidates { get; set; }
    public DbSet<SkillLearningFitness> SkillLearningFitness { get; set; }
    public DbSet<SkillLearningGoldenCase> SkillLearningGoldenCases { get; set; }

    // Answer Grounding Shadow Run DbSet
    public DbSet<Klacks.Api.Domain.Models.Assistant.Grounding.AnswerGroundingFinding> AnswerGroundingFindings { get; set; }
    public DbSet<Klacks.Api.Domain.Models.Assistant.Grounding.AnswerGroundingDailyCounter> AnswerGroundingDailyCounters { get; set; }

    // Skill Selection Telemetry & Evaluation
    public DbSet<SkillSelectionTrajectory> SkillSelectionTrajectories { get; set; }
    public DbSet<EvalRun> EvalRuns { get; set; }
    public DbSet<EvalRunItem> EvalRunItems { get; set; }
    public DbSet<ProposedSkillChange> ProposedSkillChanges { get; set; }
    public DbSet<RecipeRun> RecipeRuns { get; set; }

    // Scheduling DbSets
    public DbSet<SchedulingRule> SchedulingRules { get; set; }

    public DbSet<SchedulingRuleRateRevision> SchedulingRuleRateRevisions { get; set; }

    // Report DbSets
    public DbSet<ReportTemplate> ReportTemplates { get; set; }

    // Email DbSets
    public DbSet<ReceivedEmail> ReceivedEmails { get; set; }
    public DbSet<EmailFolder> EmailFolders { get; set; }
    public DbSet<SpamRule> SpamRules { get; set; }
    public DbSet<InboundAnalysis> InboundAnalyses { get; set; }
    public DbSet<InboundClarification> InboundClarifications { get; set; }

    // Plugin DbSets
    public DbSet<PluginDoc> PluginDocs { get; set; }

    // Sentiment DbSets
    public DbSet<SentimentKeywordSet> SentimentKeywordSets { get; set; }

    // Knowledge Index DbSets
    public DbSet<KnowledgeEntry> KnowledgeEntries { get; set; }

    // Transcription Dictionary DbSets
    public DbSet<TranscriptionDictionaryEntry> TranscriptionDictionaryEntries { get; set; }

    // Custom STT Provider DbSets
    public DbSet<CustomSttProvider> CustomSttProviders { get; set; }

    // Klacksy DbSets
    public DbSet<KlacksyNavigationFeedback> KlacksyNavigationFeedback => Set<KlacksyNavigationFeedback>();

    // Auto-Update DbSets
    public DbSet<Klacks.Api.Domain.Models.Update.UpdateHistory> UpdateHistory => Set<Klacks.Api.Domain.Models.Update.UpdateHistory>();

    public override int SaveChanges()
    {
        OnBeforeSaving();
        var result = base.SaveChanges();
        BumpSettingsChangeVersionIfPending();
        return result;
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        OnBeforeSaving();
        var result = base.SaveChanges(acceptAllChangesOnSuccess);
        BumpSettingsChangeVersionIfPending();
        return result;
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        OnBeforeSaving();
        var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        BumpSettingsChangeVersionIfPending();
        return result;
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        OnBeforeSaving();
        var result = await base.SaveChangesAsync(cancellationToken);
        BumpSettingsChangeVersionIfPending();
        return result;
    }

    // Called after SaveChanges/SaveChangesAsync returns successfully (an exception skips this line,
    // so a rolled-back write never bumps the version). Skill chains and plan runs execute several
    // skills in one DI scope (SkillExecutorService.ExecuteChainAsync, PlanStepExecutor), so a settings
    // write and a later contract-data resolve can share the same scope and the same cached provider
    // instance; this version is how that provider notices its cache is stale. Detected against the
    // ChangeTracker instead of a specific write path so it also covers direct context writes and
    // ExecuteUpdateAsync-based writes that never go through ISettingsRepository.
    private void BumpSettingsChangeVersionIfPending()
    {
        if (_hasPendingSettingsChange)
        {
            _hasPendingSettingsChange = false;
            settingsChangeVersion?.Bump();
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.RegisterMultiLanguageDbFunctions();

        // The DataProtection key ring is served by DataProtectionKeyContext, but the table is owned
        // by this migration history so the schema stays in one place. Without this registration the
        // next migration would see the table as orphaned and drop it - taking every stored secret
        // with it.
        modelBuilder.Entity<DataProtectionKey>(entity =>
        {
            entity.ToTable(DataProtectionKeySchema.TableName);
            entity.Property(k => k.Id).HasColumnName(DataProtectionKeySchema.IdColumn);
            entity.Property(k => k.FriendlyName).HasColumnName(DataProtectionKeySchema.FriendlyNameColumn);
            entity.Property(k => k.Xml).HasColumnName(DataProtectionKeySchema.XmlColumn);
        });

        modelBuilder.HasSequence<int>("client_idnumber_seq", schema: "public")
            .StartsAt(1)
            .IncrementsBy(1);

        modelBuilder.ApplyConfigurationsFromAssembly(
            Assembly.GetExecutingAssembly(),
            type => type != typeof(IdentityProviderConfiguration)
                && type != typeof(LLMProviderConfiguration)
                && type != typeof(CustomSttProviderConfiguration));
        modelBuilder.ApplyConfiguration(new IdentityProviderConfiguration(settingsEncryptionService));
        modelBuilder.ApplyConfiguration(new LLMProviderConfiguration(settingsEncryptionService));
        modelBuilder.ApplyConfiguration(new CustomSttProviderConfiguration(settingsEncryptionService));

        modelBuilder.Entity<ContainerLock>(entity =>
        {
            entity.HasIndex(e => new { e.ResourceType, e.ResourceId }).IsUnique();
        });

        modelBuilder.Entity<KnowledgeEntry>(entity =>
        {
            entity.ToTable(KnowledgeIndex.Application.Constants.KnowledgeIndexConstants.TableName);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Kind).HasColumnName("kind");
            entity.Property(e => e.SourceId).HasColumnName("source_id");
            entity.Property(e => e.Text).HasColumnName("text");
            entity.Property(e => e.TextHash).HasColumnName("text_hash");
            entity.Property(e => e.RequiredPermission).HasColumnName("required_permission");
            entity.Property(e => e.ExposedEndpointKey).HasColumnName("exposed_endpoint_key");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
            entity.HasIndex(e => new { e.Kind, e.SourceId }).IsUnique().HasDatabaseName("knowledge_index_kind_source_unique");
        });

        modelBuilder.Entity<TranscriptionDictionaryEntry>(entity =>
        {
            entity.ToTable("transcription_dictionary_entries");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CorrectTerm).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Category).HasMaxLength(50);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Language).HasMaxLength(10);
            entity.Property(e => e.PhoneticVariants).HasColumnType("jsonb").HasDefaultValueSql("'[]'::jsonb");
            entity.HasIndex(e => e.Language)
                .HasDatabaseName("ix_transcription_dictionary_entries_language")
                .HasFilter("\"language\" IS NOT NULL");
            entity.HasQueryFilter(e => !e.IsDeleted);
        });

        modelBuilder.Entity<LLMSyncNotification>(entity =>
        {
            entity.ToTable("llm_sync_notifications");
            entity.Property(e => e.NewModelNames)
                .HasColumnType("jsonb")
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new List<string>());
            entity.Property(e => e.DeactivatedModelNames)
                .HasColumnType("jsonb")
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new List<string>());
            entity.Property(e => e.ModelTestResults)
                .HasColumnType("jsonb")
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<List<LLMModelTestResult>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new List<LLMModelTestResult>());
        });

        Plugins.PluginModelRegistry.Apply(modelBuilder);

        ProtectCreationAuditFieldsFromUpdates(modelBuilder);
    }

    private static void ProtectCreationAuditFieldsFromUpdates(ModelBuilder modelBuilder)
    {
        // Creation audit fields (CreateTime, CurrentUserCreated) belong to the original INSERT and
        // must never be touched by subsequent UPDATEs. Repositories that rebuild an entity from a
        // mapped DTO and then call entry.CurrentValues.SetValues(...) would otherwise reset both
        // columns to null, because the mapper ignores those fields and leaves them at their CLR
        // default. AfterSaveBehavior.Ignore tells EF to omit the columns from UPDATE statements.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(t => typeof(BaseEntity).IsAssignableFrom(t.ClrType)))
        {
            entityType.FindProperty(nameof(BaseEntity.CreateTime))
                ?.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
            entityType.FindProperty(nameof(BaseEntity.CurrentUserCreated))
                ?.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
        }
    }

    private void CascadeSoftDeleteWorkSoftenings(Domain.Models.Schedules.Work work, DateTime now, string currentUserName)
    {
        var matching = WorkSoftening
            .Where(ws => ws.ClientId == work.ClientId
                         && ws.CurrentDate == work.CurrentDate
                         && ws.AnalyseToken == work.AnalyseToken
                         && !ws.IsDeleted)
            .ToList();
        foreach (var ws in matching)
        {
            ws.IsDeleted = true;
            ws.DeletedTime = now;
            ws.CurrentUserDeleted = currentUserName;
        }
    }

    /// <summary>
    /// The actor name written to the CurrentUserCreated/Updated/Deleted audit columns: the caller's NameIdentifier
    /// claim, or AuditActorNames.Anonymous outside a request. Bulk ExecuteUpdate statements bypass OnBeforeSaving and
    /// use this to stamp the same actor.
    /// </summary>
    public string CurrentAuditActorName()
    {
        try
        {
            var claimValue = httpContextAccessor?.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(claimValue))
            {
                return claimValue;
            }
        }
        catch (ObjectDisposedException)
        {
        }

        return AuditActorNames.Anonymous;
    }

    private void OnBeforeSaving()
    {
        _hasPendingSettingsChange = ChangeTracker.Entries<Klacks.Api.Domain.Models.Settings.Settings>()
            .Any(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted);

        var entries = ChangeTracker.Entries();
        foreach (var entry in entries)
        {
            if (entry.Entity is not BaseEntity entityBase)
            {
                continue;
            }

            var now = DateTime.UtcNow;
            var currentUserName = CurrentAuditActorName();

            switch (entry.State)
            {
                case EntityState.Deleted:
                    entry.State = EntityState.Modified;
                    entry.CurrentValues[nameof(BaseEntity.IsDeleted)] = true;
                    entry.CurrentValues[nameof(BaseEntity.DeletedTime)] = now;
                    entry.CurrentValues[nameof(BaseEntity.CurrentUserDeleted)] = currentUserName!;

                    foreach (var property in entry.Properties)
                    {
                        property.IsModified = property.Metadata.Name == nameof(BaseEntity.IsDeleted) ||
                                             property.Metadata.Name == nameof(BaseEntity.DeletedTime) ||
                                             property.Metadata.Name == nameof(BaseEntity.CurrentUserDeleted);
                    }

                    if (entry.Entity is Domain.Models.Schedules.Work softDeletedWork)
                    {
                        CascadeSoftDeleteWorkSoftenings(softDeletedWork, now, currentUserName);
                    }

                    break;

                case EntityState.Added:
                    entityBase.CreateTime = entityBase is IKeepsExplicitCreateTime && entityBase.CreateTime != null
                        ? entityBase.CreateTime
                        : now;
                    entityBase.CurrentUserCreated = currentUserName!;

                    break;

                case EntityState.Modified:
                    entityBase.UpdateTime = now;
                    entityBase.CurrentUserUpdated = currentUserName!;

                    break;
            }
        }

        EnforceMacroCategoryUniqueness();
        ComputeClientPhoneticTokens();
    }

    // Only recompute when a name field actually changed: a soft delete arrives here as
    // EntityState.Modified with every property flagged unmodified, and touching PhoneticTokens
    // would silently widen that minimal update.
    private void ComputeClientPhoneticTokens()
    {
        var clientEntries = ChangeTracker.Entries<Domain.Models.Staffs.Client>()
            .Where(e => e.State == EntityState.Added
                        || (e.State == EntityState.Modified
                            && (e.Property(c => c.Name).IsModified
                                || e.Property(c => c.FirstName).IsModified
                                || e.Property(c => c.SecondName).IsModified
                                || e.Property(c => c.MaidenName).IsModified)))
            .ToList();

        foreach (var entry in clientEntries)
        {
            entry.Entity.PhoneticTokens = Domain.Services.Clients.ClientPhoneticTokenBuilder.BuildFor(entry.Entity);
        }
    }

    private void EnforceMacroCategoryUniqueness()
    {
        var macroEntries = ChangeTracker.Entries<Macro>()
            .Where(e => (e.State == EntityState.Added || e.State == EntityState.Modified)
                     && e.Entity.Category != MacroCategoryEnum.Unspecified
                     && e.Entity.Type != (int)MacroFunctionEnum.Custom)
            .ToList();

        foreach (var entry in macroEntries)
        {
            var category = entry.Entity.Category;
            var type = entry.Entity.Type;
            var currentId = entry.Entity.Id;

            var conflict = Macro
                .Where(m => m.Category == category && m.Type == type && m.Id != currentId && !m.IsDeleted)
                .FirstOrDefault();

            if (conflict is not null)
            {
                conflict.Category = MacroCategoryEnum.Unspecified;
            }
        }
    }
}
