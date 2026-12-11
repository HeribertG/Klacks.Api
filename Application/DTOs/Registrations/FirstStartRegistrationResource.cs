// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Registration form of the anonymous first start: the own admin account plus the setup code the installer
/// printed. The code is checked for every request that does not come straight from the machine itself, and for every
/// request once a code is configured.
/// </summary>
/// <param name="SetupCode">Setup code from the installer (KLACKS_SETUP_CODE in .env)</param>

namespace Klacks.Api.Application.DTOs.Registrations;

public class FirstStartRegistrationResource : RegistrationResource
{
    public string SetupCode { get; set; } = string.Empty;
}
