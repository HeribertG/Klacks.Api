// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Derives the own-admin setup gate from the seeded admin account on every call (nothing is persisted): active while the
/// seeded admin is not deactivated, outside Development and the Playground. Also answers whether the first-start path
/// may claim the installation without signing in, and whether a first-start request must and does carry the setup
/// code the installer configured (Setup:FirstStartCode). The first start is open while the seeded admin is the only
/// administrator and either still has its seeded password hash or a setup code is configured: the code proves control
/// of the server, so an installation on which the seeded admin already signed in can still be claimed with it. With a
/// configured code every first-start request needs it, also one straight from the machine itself. While the gate is
/// active, the password sign-in and the SSO sign-in of the seeded admin are refused (login endpoint, OAuth
/// authorization page and OAuth2 callback ask) for every request that does not come straight from the machine
/// itself, with or without a configured code and whether or not the seeded admin has signed in before, so the public
/// password cannot be used over the network.
/// </summary>
/// <param name="userManagementService">Reads the seeded admin, its roles and the number of active administrators</param>
/// <param name="configuration">Provides the Playground switch (Deployment:IsPlayground) and the setup code (Setup:FirstStartCode)</param>
/// <param name="environment">Development never enforces the gate</param>

using Klacks.Api.Application.Constants;
using Klacks.Api.Domain.Constants;
using Klacks.Api.Domain.Helpers;
using Klacks.Api.Domain.Interfaces.Authentification;
using Klacks.Api.Domain.Models.Authentification;
using Klacks.Api.Domain.Services.Accounts;
using Microsoft.Extensions.Hosting;

namespace Klacks.Api.Application.Services.Authentication;

public class AdminSetupGateService : IAdminSetupGateService
{
    private const int SeedAdminOnlyAdministratorCount = 1;

    private readonly IUserManagementService _userManagementService;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;

    public AdminSetupGateService(
        IUserManagementService userManagementService,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        _userManagementService = userManagementService;
        _configuration = configuration;
        _environment = environment;
    }

    public async Task<bool> IsGateActiveAsync()
    {
        var isExempt = IsExempt();
        if (isExempt)
        {
            return false;
        }

        var seedAdmin = await _userManagementService.FindUserByIdAsync(SystemAccounts.SeedAdminUserId);
        var seedAdminStillActive = seedAdmin != null && seedAdmin.DeactivatedAt is null;

        return RequireOwnAdminGateDecision.Decide(isExempt, seedAdminStillActive);
    }

    public async Task<bool> IsFirstStartSetupOpenAsync()
    {
        if (IsExempt())
        {
            return false;
        }

        var seedAdmin = await _userManagementService.FindUserByIdNoTrackingAsync(SystemAccounts.SeedAdminUserId);
        if (seedAdmin == null || seedAdmin.DeactivatedAt is not null)
        {
            return false;
        }

        var claimableWithSetupCode = IsSetupCodeConfigured();
        if (!HasSeededPassword(seedAdmin) && !claimableWithSetupCode)
        {
            return false;
        }

        var seedAdminRoles = await _userManagementService.GetUserRolesAsync(seedAdmin);
        if (!seedAdminRoles.Contains(Roles.Admin, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        return await _userManagementService.CountActiveAdministratorsAsync() == SeedAdminOnlyAdministratorCount;
    }

    public async Task<bool> IsInstallationInUseAsync()
    {
        var seedAdmin = await _userManagementService.FindUserByIdNoTrackingAsync(SystemAccounts.SeedAdminUserId);

        return seedAdmin is not null && !HasSeededPassword(seedAdmin);
    }

    public bool IsFirstStartReachable(bool isLocalRequest) =>
        isLocalRequest || IsSetupCodeConfigured();

    public bool IsFirstStartCodeRequired(bool isLocalRequest) =>
        !isLocalRequest || IsSetupCodeConfigured();

    public bool IsFirstStartCodeAccepted(bool isLocalRequest, string? setupCode) =>
        !IsFirstStartCodeRequired(isLocalRequest)
        || FirstStartSetupCode.Matches(ConfiguredFirstStartCode(), setupCode);

    public async Task<bool> IsSeedAdminSignInRefusedAsync(string email, bool isLocalRequest)
    {
        var isExempt = IsExempt();
        if (isLocalRequest || isExempt || string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        var account = await _userManagementService.FindUserByEmailAsync(email.Trim());
        if (account is null || !string.Equals(account.Id, SystemAccounts.SeedAdminUserId, StringComparison.Ordinal))
        {
            return false;
        }

        return RequireOwnAdminGateDecision.Decide(isExempt, account.DeactivatedAt is null);
    }

    public Task<bool> IsExemptAsync()
    {
        return Task.FromResult(IsExempt());
    }

    private static bool HasSeededPassword(AppUser seedAdmin) =>
        string.Equals(seedAdmin.PasswordHash, SystemAccounts.SeedAdminInitialPasswordHash, StringComparison.Ordinal);

    private bool IsSetupCodeConfigured() => FirstStartSetupCode.IsConfigured(ConfiguredFirstStartCode());

    private string? ConfiguredFirstStartCode() => _configuration[DeploymentConstants.FirstStartCodeConfigKey];

    private bool IsExempt()
    {
        var isPlayground = _configuration.GetValue<bool>(DeploymentConstants.IsPlaygroundConfigKey, false);
        return isPlayground || _environment.IsDevelopment();
    }
}
