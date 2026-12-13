// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Domain.Enums;

/// <summary>
/// The KLARA employee field the Klacks IdNumber is compared with, exactly and as text. KLARA carries both numbers as
/// free text; which one a company maintains is the administrator's choice.
/// </summary>
public enum KlaraEmployeeNumberField
{
    EmployeeNumber = 0,

    PersonnelNumber = 1,
}
