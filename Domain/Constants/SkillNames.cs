// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Domain.Constants;

/// <summary>
/// Canonical names of all Klacksy skills, shared by seeds, routing and tests.
/// </summary>
public static class SkillNames
{
    public const string NavigateTo = "navigate_to";
    public const string SearchAndNavigate = "search_and_navigate";
    public const string SearchInList = "search_in_list";
    public const string GetPageControls = "get_page_controls";
    public const string GetUserContext = "get_user_context";
    public const string ManagePendingNotes = "manage_pending_notes";
    public const string AddPersonalMemory = "add_personal_memory";
    public const string AddAiMemory = "add_ai_memory";
    public const string FetchNewEmails = "fetch_new_emails";
    public const string MarkEmailRead = "mark_email_read";
    public const string MoveEmailToFolder = "move_email_to_folder";
    public const string RestoreEmail = "restore_email";
    public const string ExplainShiftLifecycle = "explain_shift_lifecycle_order_to_shift";
    public const string ExplainFinalVsCorrectable = "explain_final_vs_correctable";
    public const string ExplainPlanningWizards = "explain_planning_wizards";
    public const string ExplainPlanningAssistant = "explain_planning_assistant";
    public const string ExplainShiftHolidayOptions = "explain_shift_holiday_options";
    public const string DiagnoseWorkBooking = "diagnose_work_booking";
    public const string DiagnosePlanningPeriod = "diagnose_planning_period";
    public const string ExplainWhyCannotBook = "explain_why_cannot_book";
    public const string ExplainPageSchedule = "explain_page_schedule";
    public const string GetErpDropPointSettings = "get_erp_drop_point_settings";
    public const string ExplainPageSettingsErpDropPoints = "explain_page_settings_erp_drop_points";
}
