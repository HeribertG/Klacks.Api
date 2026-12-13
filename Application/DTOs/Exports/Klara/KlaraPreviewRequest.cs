// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Application.DTOs.Exports.Klara;

/// <summary>
/// Requests a KLARA dry run for whole calendar months.
/// </summary>
/// <param name="FromDate">First day of a month</param>
/// <param name="UntilDate">Last day of a month, not before FromDate</param>
public class KlaraPreviewRequest
{
    public DateOnly FromDate { get; set; }

    public DateOnly UntilDate { get; set; }
}
