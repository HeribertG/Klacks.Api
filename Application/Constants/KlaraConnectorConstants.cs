// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace Klacks.Api.Application.Constants;

/// <summary>
/// Fixed values of the KLARA payroll connector. The base address is a compile-time constant on purpose: KLARA has one
/// production environment and no sandbox, and an address an administrator could change would be a server-side request
/// target of their choice. Paths follow the KLARA OpenAPI contract (developer.klara.ch, read 2026-12-12).
/// PreviewMaxAgeMinutes bounds how old a dry run may be when it is confirmed; StalePendingMinutes is the time after which
/// a Pending ledger row can only be an interrupted send (well above the request timeout) and may be cleared by an
/// administrator.
/// </summary>
public static class KlaraConnectorConstants
{
    public const string BaseUrl = "https://api.klara.ch/";

    public const string HttpClientName = "KlaraPayroll";

    public const string ApiKeyHeader = "X-API-KEY";

    public const int RequestTimeoutSeconds = 30;

    public const long MaxResponseBytes = 8L * 1024 * 1024;

    public const string EmployeesShortInfoPath = "core/v1/employees/short-info?status=ALL";

    public const string AddableSalaryItemsPathFormat = "core/v1/payroll/employees/{0}/addable-salary-items?month={1}";

    public const string AddSalaryItemPathFormat = "core/v1/payroll/contracts/{0}/payslips/{1}/salary-items";

    public const string MonthQueryFormat = "MM.yyyy";

    public const string EmployeeStatusActive = "ACTIVE";

    public const string EditableFieldQuantity = "quantity";

    public const char EditableFieldsSeparator = ',';

    public const int QuantityDecimals = 2;

    public const int PreviewMaxAgeMinutes = 30;

    public const int StalePendingMinutes = 10;

    public const string RemarkFormat = "Klacks {0}..{1} {2}";

    public const int RemarkRunIdLength = 8;

    public const string SourceBaseHours = "base";

    public const string SourceSurchargeHours = "surcharge";

    public const string SourceAbsencePrefix = "absence:";

    public const string SourceSeparator = ",";

    public const string CsvFallbackFormatKey = PayrollExportConstants.FormatKeyKlaraCh;

    public const string UnknownActor = "Unknown";
}
