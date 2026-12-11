// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Configuration keys describing the kind of deployment the running instance is.
/// </summary>

namespace Klacks.Api.Application.Constants;

public static class DeploymentConstants
{
    /// <summary>
    /// Boolean configuration key. True only on the public demo/Playground instance, where the seeded
    /// "admin@test.com" account staying active and known is intentional. Absent or false (the secure
    /// default) on every customer deployment.
    /// </summary>
    public const string IsPlaygroundConfigKey = "Deployment:IsPlayground";

    /// <summary>
    /// Setup code the on-prem installers generate (KLACKS_SETUP_CODE in .env, passed as Setup__FirstStartCode), valid
    /// until the own admin account exists. Required by the anonymous first start for every request that does not
    /// come straight from the machine itself; without it such requests cannot claim the installation. Once
    /// configured, requests from the machine itself need it too.
    /// </summary>
    public const string FirstStartCodeConfigKey = "Setup:FirstStartCode";

    /// <summary>
    /// ProblemDetails errorCode extension the frontend uses to tell "own admin setup required" apart
    /// from an ordinary 403 permission error and route to the setup screen instead.
    /// </summary>
    public const string SetupRequiredErrorCode = "SETUP_REQUIRED";
}
