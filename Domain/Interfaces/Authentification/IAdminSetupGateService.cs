// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Domain.Interfaces.Authentification;

/// <summary>
/// Reports whether a freshly deployed instance still requires its own admin account before the
/// seeded "admin@test.com" account may keep being used for anything beyond that setup step.
/// </summary>
public interface IAdminSetupGateService
{
    /// <summary>
    /// True while the instance is not the Playground and the seeded admin account is not yet
    /// deactivated.
    /// </summary>
    Task<bool> IsGateActiveAsync();

    /// <summary>
    /// True when this environment (Development or Playground) never enforces the own-admin setup gate,
    /// regardless of whether the seeded admin account has already been deactivated.
    /// </summary>
    Task<bool> IsExemptAsync();

    /// <summary>
    /// True while the installation may still be claimed without signing in: the gate is active, the seeded admin
    /// holds the Admin role, no other active account holds the Admin role, and either the seeded admin still has its
    /// seeded password hash or a setup code is configured. With a configured code the answer does not depend
    /// on the hash, so an installation on which the seeded admin already signed in can still be claimed with the
    /// code. Who may use that state is decided by IsFirstStartReachable and IsFirstStartCodeAccepted. Reads the
    /// database fresh on every call; callers that act on the answer re-check it under the administrator-role lock.
    /// </summary>
    Task<bool> IsFirstStartSetupOpenAsync();

    /// <summary>
    /// True when the seeded admin no longer has its seeded password hash: somebody signed in with it or changed its
    /// password, so the installation is already worked with. The sign-in page then stays the entry page and the
    /// first-start page is opened by its address. Reads the database fresh on every call.
    /// </summary>
    Task<bool> IsInstallationInUseAsync();

    /// <summary>
    /// True when a first-start request from this origin can be accepted at all: always for a request straight from the
    /// machine itself, otherwise only when a setup code is configured. A code with fewer than
    /// FirstStartSetupCode.MinNormalizedLength characters counts as not configured.
    /// </summary>
    /// <param name="isLocalRequest">The request comes straight from the machine itself, without a proxy</param>
    bool IsFirstStartReachable(bool isLocalRequest);

    /// <summary>
    /// True when a first-start request from this origin has to carry the setup code: every request that does not come
    /// straight from the machine itself, and every request at all once a setup code is configured.
    /// </summary>
    /// <param name="isLocalRequest">The request comes straight from the machine itself, without a proxy</param>
    bool IsFirstStartCodeRequired(bool isLocalRequest);

    /// <summary>
    /// True when the request needs no setup code (IsFirstStartCodeRequired is false), otherwise only when the supplied
    /// code matches the configured setup code (constant-time comparison); false whenever a code is required but none
    /// is configured.
    /// </summary>
    /// <param name="isLocalRequest">The request comes straight from the machine itself, without a proxy</param>
    /// <param name="setupCode">Code the visitor typed</param>
    bool IsFirstStartCodeAccepted(bool isLocalRequest, string? setupCode);

    /// <summary>
    /// True when a sign-in with this e-mail must be refused before the password is checked: the account is the seeded
    /// admin, the request does not come straight from the machine itself and the gate is active (not exempt, seeded
    /// admin not deactivated), whether or not a setup code is configured and whether or not the seeded admin has
    /// signed in before. The SSO callback asks the same question for the account it matched.
    /// With a code the installation is claimed through the first-start page; otherwise the seeded admin signs in
    /// from the machine itself only. Checking before the password also keeps Identity from rehashing the seeded hash,
    /// which would close the first start of an installation without a setup code. Always false in Development and on
    /// the Playground.
    /// </summary>
    /// <param name="email">E-mail address typed on the sign-in page, or of the account an SSO callback matched</param>
    /// <param name="isLocalRequest">The request comes straight from the machine itself, without a proxy</param>
    Task<bool> IsSeedAdminSignInRefusedAsync(string email, bool isLocalRequest);
}
