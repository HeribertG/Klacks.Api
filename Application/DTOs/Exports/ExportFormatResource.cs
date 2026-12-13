// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Describes an available export format (order/Fibu family or payroll/country-pack family)
/// for the settings selection UI. LiveVerified is true only when a real import into the target
/// program is documented (ExportVerificationConstants); otherwise the Ui warns on selection.
/// </summary>
namespace Klacks.Api.Application.DTOs.Exports;

public class ExportFormatResource
{
    public string Key { get; set; } = string.Empty;

    public bool Fixed { get; set; }

    public bool Enabled { get; set; }

    public string Family { get; set; } = string.Empty;

    public string Brand { get; set; } = string.Empty;

    public bool LiveVerified { get; set; }
}
