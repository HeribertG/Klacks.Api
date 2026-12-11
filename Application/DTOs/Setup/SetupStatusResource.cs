// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Application.DTOs.Setup;

public class SetupStatusResource
{
    public bool RequiresOwnAdmin { get; set; }

    public PasswordPolicyResource? PasswordPolicy { get; set; }

    public bool RequiresSetupCode { get; set; }

    public bool InstallationInUse { get; set; }
}
