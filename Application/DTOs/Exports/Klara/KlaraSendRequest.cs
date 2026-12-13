// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Application.DTOs.Exports.Klara;

/// <summary>
/// Confirms a KLARA dry run and sends its lines.
/// </summary>
/// <param name="RunId">The run returned by the dry run</param>
/// <param name="PlanHash">The plan hash returned by the dry run</param>
/// <param name="Confirmed">Must be true: the administrator confirmed that every item lands in the real payroll at once</param>
public class KlaraSendRequest
{
    public Guid RunId { get; set; }

    public string PlanHash { get; set; } = string.Empty;

    public bool Confirmed { get; set; }
}
