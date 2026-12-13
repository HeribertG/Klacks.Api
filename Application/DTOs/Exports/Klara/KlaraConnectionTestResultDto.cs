// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Application.DTOs.Exports.Klara;

/// <summary>
/// Result of the KLARA connection test, which only reads the employee list.
/// </summary>
/// <param name="EmployeeCount">Number of KLARA employees returned on success</param>
public class KlaraConnectionTestResultDto
{
    public bool Succeeded { get; set; }

    public int? HttpStatus { get; set; }

    public int EmployeeCount { get; set; }

    public string? Message { get; set; }
}
