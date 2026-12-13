// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Checks one KLARA code against the addable salary items of a payslip: the code must be listed (exact, ordinal) and
/// its editable fields must include quantity. Used by the dry run and again right before each POST.
/// </summary>
/// <param name="payslip">KLARA's addable-salary-items answer for the person and month</param>
/// <param name="code">The KLARA code of the line</param>
using Klacks.Api.Application.Constants;
using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Domain.Enums;

namespace Klacks.Api.Application.Services.Exports.Klara;

public static class KlaraAddableCheck
{
    public static KlaraLineBlockReason Check(KlaraAddableSalaryItems payslip, string code)
    {
        var item = payslip.SalaryItems?
            .FirstOrDefault(i => string.Equals(i.Code, code, StringComparison.Ordinal));
        if (item is null)
        {
            return KlaraLineBlockReason.CodeNotAddable;
        }

        var editable = (item.EditableFields ?? string.Empty)
            .Split(KlaraConnectorConstants.EditableFieldsSeparator, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return editable.Contains(KlaraConnectorConstants.EditableFieldQuantity, StringComparer.OrdinalIgnoreCase)
            ? KlaraLineBlockReason.None
            : KlaraLineBlockReason.QuantityNotEditable;
    }
}
