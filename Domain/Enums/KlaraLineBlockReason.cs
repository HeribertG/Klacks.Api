// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Domain.Enums;

/// <summary>
/// Why a line of the KLARA dry run is not sent. None marks a line that would be sent.
/// </summary>
public enum KlaraLineBlockReason
{
    None = 0,

    /// <summary>The Klacks source (base hours, surcharge hours or an absence) has no KLARA code.</summary>
    UnmappedWageType = 1,

    /// <summary>The unit of the Klacks quantity differs from the unit the administrator declared for the KLARA code.</summary>
    UnitMismatch = 2,

    /// <summary>The summed quantity is zero or negative; only positive quantities are sent.</summary>
    QuantityNotPositive = 3,

    /// <summary>No KLARA employee carries the Klacks number in the chosen field.</summary>
    EmployeeNotFound = 4,

    /// <summary>More than one KLARA employee carries the Klacks number in the chosen field.</summary>
    EmployeeAmbiguous = 5,

    /// <summary>The KLARA employee is not active (inactive, draft or without status).</summary>
    EmployeeNotActive = 6,

    /// <summary>KLARA has no payslip for the month (404).</summary>
    NoPayslip = 7,

    /// <summary>KLARA refused the month (400), e.g. a sealed payslip or an employee who has left.</summary>
    PayslipRejected = 8,

    /// <summary>KLARA resolved a payslip of another month than the requested one.</summary>
    PayslipMonthMismatch = 9,

    /// <summary>The KLARA code is not among the addable salary items of the payslip.</summary>
    CodeNotAddable = 10,

    /// <summary>The KLARA salary item does not allow a quantity.</summary>
    QuantityNotEditable = 11,

    /// <summary>The same person, month and code was already sent by Klacks with the same quantity.</summary>
    AlreadySent = 12,

    /// <summary>An earlier send of the same person, month and code has an unknown outcome and must be cleared first.</summary>
    EarlierSendUncertain = 13,

    /// <summary>Something was already sent for the person and month and the figures changed: a supplement, which goes
    /// through the CSV list klara-ch and is entered in KLARA by hand.</summary>
    SupplementNotSent = 14,
}
