// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Finds the KLARA employee of a Klacks person: the Klacks IdNumber as invariant text must equal the chosen KLARA field
/// exactly (ordinal, no trimming, no substring, never by name), so 12 never matches 112 or 120. A person without a
/// positive IdNumber matches nobody. Exactly one hit is required, and that employee must be ACTIVE; DRAFT, INACTIVE and
/// a missing status block.
/// </summary>
/// <param name="employees">The whole KLARA employee list, read once per run</param>
/// <param name="field">The KLARA field chosen by the administrator</param>
/// <param name="idNumber">The Klacks IdNumber of the person</param>
using System.Globalization;
using Klacks.Api.Application.Constants;
using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Domain.Enums;

namespace Klacks.Api.Application.Services.Exports.Klara;

public static class KlaraEmployeeMatcher
{
    private const string NotActiveDetailFormat = "KLARA status: {0}";
    private const string MissingStatus = "none";

    public static KlaraEmployeeMatch Match(
        IReadOnlyList<KlaraEmployee> employees,
        KlaraEmployeeNumberField field,
        int idNumber)
    {
        if (idNumber <= 0)
        {
            return new KlaraEmployeeMatch(null, KlaraLineBlockReason.EmployeeNotFound, null);
        }

        var number = idNumber.ToString(CultureInfo.InvariantCulture);
        var hits = employees
            .Where(e => string.Equals(FieldOf(e, field), number, StringComparison.Ordinal))
            .ToList();

        if (hits.Count == 0)
        {
            return new KlaraEmployeeMatch(null, KlaraLineBlockReason.EmployeeNotFound, null);
        }

        if (hits.Count > 1)
        {
            return new KlaraEmployeeMatch(null, KlaraLineBlockReason.EmployeeAmbiguous, null);
        }

        var hit = hits[0];
        if (!string.Equals(hit.Status, KlaraConnectorConstants.EmployeeStatusActive, StringComparison.Ordinal))
        {
            var detail = string.Format(CultureInfo.InvariantCulture, NotActiveDetailFormat, hit.Status ?? MissingStatus);
            return new KlaraEmployeeMatch(hit, KlaraLineBlockReason.EmployeeNotActive, detail);
        }

        return new KlaraEmployeeMatch(hit, KlaraLineBlockReason.None, null);
    }

    private static string? FieldOf(KlaraEmployee employee, KlaraEmployeeNumberField field) => field switch
    {
        KlaraEmployeeNumberField.EmployeeNumber => employee.EmployeeNumber,
        KlaraEmployeeNumberField.PersonnelNumber => employee.PersonnelNumber,
        _ => null,
    };
}
