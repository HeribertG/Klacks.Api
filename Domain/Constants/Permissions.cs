// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Domain.Constants;

public static class Permissions
{
    public const string CanViewClients = "CanViewClients";
    public const string CanCreateClients = "CanCreateClients";
    public const string CanEditClients = "CanEditClients";
    public const string CanDeleteClients = "CanDeleteClients";

    public const string CanViewGroups = "CanViewGroups";
    public const string CanCreateGroups = "CanCreateGroups";
    public const string CanEditGroups = "CanEditGroups";
    public const string CanDeleteGroups = "CanDeleteGroups";

    /// <summary>
    /// Creates a subgroup under a visible group and edits name, description and validity of a visible group that has a
    /// parent (owner decision 2026-11-08). Narrower than CanCreateGroups/CanEditGroups: root groups, moving, location,
    /// payment interval and holiday calendar stay with those Admin rights. The Groups Post and Put handlers enforce the
    /// boundary for every caller without the Admin role.
    /// </summary>
    public const string CanEditSubgroups = "CanEditSubgroups";

    public const string CanViewContracts = "CanViewContracts";
    public const string CanCreateContracts = "CanCreateContracts";
    public const string CanEditContracts = "CanEditContracts";
    public const string CanDeleteContracts = "CanDeleteContracts";

    public const string CanViewShifts = "CanViewShifts";
    public const string CanCreateShifts = "CanCreateShifts";
    public const string CanEditShifts = "CanEditShifts";
    public const string CanDeleteShifts = "CanDeleteShifts";

    public const string CanViewSettings = "CanViewSettings";
    public const string CanEditSettings = "CanEditSettings";

    public const string CanPlan = "CanPlan";
    public const string CanViewSchedule = "CanViewSchedule";
    public const string CanEditSchedule = "CanEditSchedule";

    public const string CanUseAssistant = "CanUseAssistant";

    public const string CanEditClientNotes = "CanEditClientNotes";

    /// <summary>
    /// Governs the unattended behaviour of the assistant: autonomy level, proactive governance,
    /// recurring (cron) tasks and multi-step plans. Deliberately outside the Planer floor — CanPlan
    /// means "may plan shifts", not "may decide what the agent is allowed to do without being asked".
    /// </summary>
    public const string CanManageAutomation = "CanManageAutomation";

    /// <summary>
    /// Mints and revokes personal access tokens, the credential external MCP clients authenticate
    /// with, and connects external AI tools through the OAuth sign-in page. Admin only (owner decision
    /// 2026-11-22): connecting an external tool sends personnel data to a cloud provider, a data-flow
    /// decision of the responsible person. Kept as its own narrow right, so it can be re-opened to another
    /// role without touching its call sites.
    /// </summary>
    public const string CanManageAccessTokens = "CanManageAccessTokens";

    /// <summary>
    /// Configures the KLARA payroll connector and sends payroll quantities into the real KLARA payslips. Admin only
    /// (lead decision 2026-12-12 under the owner's build decision): it is the first outgoing payroll path, it sends
    /// personnel data to a third party and every item lands at once in a real payroll that Klacks cannot read back.
    /// Kept as its own narrow right, so it can be delegated later without touching its call sites.
    /// </summary>
    public const string CanSendPayrollToKlara = "CanSendPayrollToKlara";

    private static readonly string[] PlannerFloorPermissions =
    [
        CanViewClients, CanViewGroups, CanViewContracts, CanViewShifts,
        CanViewSchedule, CanEditSchedule, CanPlan,
        CanEditClientNotes, CanUseAssistant
    ];

    /// <summary>
    /// The rights every authenticated caller holds even without a role (display name "Planer"): read
    /// access to the core lists plus schedule/work/absence/note editing. Single source for the two
    /// paths that reach it — an unrecognised role string and an empty role list — so the floor can
    /// never drift apart between them.
    /// </summary>
    public static IReadOnlyList<string> PlannerFloor => PlannerFloorPermissions;

    /// <summary>
    /// The rights a role expands to. Roles are work areas (owner decision 2026-11-07): the Planer floor creates
    /// and maintains the plan; the supervisor (Authorised) additionally owns orders and shifts, deleting them
    /// included, and creates and maintains employees, which covers assigning their contracts and group
    /// memberships (both gated by CanEditClients); Admin additionally holds every setting, which includes the
    /// contract templates (Can*Contracts) and the group structure (Can*Groups), and deletes employees. Since the
    /// owner decision of 2026-11-08 every settings write is Admin work, including absence types, monthly target
    /// hours, individual periods, countries and states, whose generic CRUD Post/Put overrides demand Roles.Admin.
    /// The one exception in the group structure (owner decision 2026-11-08): the supervisor creates subgroups and
    /// changes name, description and validity of the groups below the roots of the visible subtree (CanEditSubgroups).
    /// Personal access tokens and connecting external AI tools (CanManageAccessTokens) are Admin only since the owner
    /// decision of 2026-11-22. The KLARA payroll connector (CanSendPayrollToKlara) is Admin only.
    /// </summary>
    /// <param name="role">The role name, typically one role claim of the caller</param>
    public static IReadOnlyList<string> GetPermissionsForRole(string role)
    {
        return role switch
        {
            Roles.Admin => new[]
            {
                CanViewClients, CanCreateClients, CanEditClients, CanDeleteClients,
                CanViewGroups, CanCreateGroups, CanEditGroups, CanDeleteGroups, CanEditSubgroups,
                CanViewContracts, CanCreateContracts, CanEditContracts, CanDeleteContracts,
                CanViewShifts, CanCreateShifts, CanEditShifts, CanDeleteShifts,
                CanViewSchedule, CanEditSchedule, CanPlan,
                CanViewSettings, CanEditSettings,
                CanUseAssistant, CanEditClientNotes,
                CanManageAutomation, CanManageAccessTokens, CanSendPayrollToKlara
            },
            Roles.Authorised => new[]
            {
                CanViewClients, CanCreateClients, CanEditClients,
                CanViewGroups, CanEditSubgroups,
                CanViewContracts,
                CanViewShifts, CanCreateShifts, CanEditShifts, CanDeleteShifts,
                CanViewSchedule, CanEditSchedule, CanPlan,
                CanUseAssistant, CanEditClientNotes,
                CanManageAutomation
            },
            // Also the fallback for any unrecognised role string, deliberately: an unknown role gets
            // the same Planer floor as a caller without any role at all, so a future or misspelled
            // role name can never silently produce a user with no rights.
            _ => PlannerFloorPermissions
        };
    }

    /// <summary>
    /// Turns role names into the rights list every skill path expects: the role names themselves —
    /// the Admin bypass in the skill executor matches on the role string, not on a granular right —
    /// followed by the granular permissions each role expands to, without duplicates. A caller
    /// without any role is not a caller without any rights: an empty (or blank-only) role list
    /// yields the Planer floor, with no role name in front of it.
    /// </summary>
    /// <param name="roles">Role names, typically the role claims of the caller</param>
    public static List<string> ExpandRoles(IEnumerable<string> roles)
    {
        var rights = new List<string>();

        foreach (var role in roles)
        {
            if (string.IsNullOrWhiteSpace(role))
            {
                continue;
            }

            if (!rights.Contains(role))
            {
                rights.Add(role);
            }

            foreach (var permission in GetPermissionsForRole(role))
            {
                if (!rights.Contains(permission))
                {
                    rights.Add(permission);
                }
            }
        }

        if (rights.Count == 0)
        {
            rights.AddRange(PlannerFloorPermissions);
        }

        return rights;
    }

    public static bool HasPermission(IReadOnlyList<string> userPermissions, string requiredPermission)
    {
        return userPermissions.Contains(requiredPermission) ||
               userPermissions.Contains(Roles.Admin);
    }

    public static bool HasAnyPermission(IReadOnlyList<string> userPermissions, params string[] requiredPermissions)
    {
        return userPermissions.Contains(Roles.Admin) ||
               requiredPermissions.Any(p => userPermissions.Contains(p));
    }

    public static bool HasAllPermissions(IReadOnlyList<string> userPermissions, params string[] requiredPermissions)
    {
        return userPermissions.Contains(Roles.Admin) ||
               requiredPermissions.All(p => userPermissions.Contains(p));
    }

    public static bool HasAllRequiredPermissions(IReadOnlyList<string> userPermissions, string? requiredPermission)
    {
        if (string.IsNullOrWhiteSpace(requiredPermission))
        {
            return true;
        }

        var required = requiredPermission.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return HasAllPermissions(userPermissions, required);
    }
}
