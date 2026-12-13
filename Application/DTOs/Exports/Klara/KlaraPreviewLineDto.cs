// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Domain.Enums;

namespace Klacks.Api.Application.DTOs.Exports.Klara;

/// <summary>
/// One line of the KLARA dry run: what would be sent for a person, month and KLARA code, and why not when it is
/// blocked. The sendable lines are stored with the run and sent exactly as previewed.
/// </summary>
/// <param name="Month">First day of the payslip month</param>
/// <param name="Sources">Klacks sources summed into the line (base, surcharge, absence:&lt;id&gt;)</param>
/// <param name="Quantity">Summed quantity, rounded to two decimals; the only value sent</param>
/// <param name="ContentHash">Hash of person, month, code, unit and quantity, to recognise changed figures</param>
/// <param name="BlockReason">None when the line would be sent</param>
/// <param name="BlockDetail">KLARA's message (and error uuid) or a Klacks explanation of the block</param>
/// <param name="CsvListAlreadyExported">The klara-ch CSV list of this period was already exported for the person; if it
/// was typed into KLARA by hand, sending would book the figures twice</param>
public class KlaraPreviewLineDto
{
    public Guid ClientId { get; set; }

    public int IdNumber { get; set; }

    public string ClientName { get; set; } = string.Empty;

    public DateOnly Month { get; set; }

    public string KlaraCode { get; set; } = string.Empty;

    public PayrollQuantityUnit Unit { get; set; }

    public decimal Quantity { get; set; }

    public string Sources { get; set; } = string.Empty;

    public string ContentHash { get; set; } = string.Empty;

    public long? KlaraEmployeeId { get; set; }

    public string? KlaraEmployeeName { get; set; }

    public long? KlaraContractId { get; set; }

    public long? KlaraPayslipId { get; set; }

    public KlaraLineBlockReason BlockReason { get; set; }

    public string? BlockDetail { get; set; }

    public bool CsvListAlreadyExported { get; set; }
}
