// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Rules shared by the KLARA dry run and the send: only whole calendar months within the payroll period limit, a
/// complete configuration (key, number field, readable mapping), which KLARA answers stop a whole run (401 and 403:
/// key refused; 429: rate limit; no reliable answer) and the hashes that bind a confirmation to the previewed lines.
/// </summary>
/// <param name="from">First day of the requested period</param>
/// <param name="until">Last day of the requested period</param>
/// <param name="result">A KLARA call result</param>
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Klacks.Api.Application.Constants;
using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Application.Exceptions;
using Klacks.Api.Domain.Constants;
using Klacks.Api.Domain.Enums;
using Klacks.Api.Domain.Exceptions;

namespace Klacks.Api.Application.Services.Exports.Klara;

public static class KlaraConnectorRules
{
    private const string FromAfterUntilMessage = "FromDate must not be after UntilDate.";
    private const string WholeMonthsMessage =
        "KLARA payslips are monthly: FromDate must be the first and UntilDate the last day of a month.";
    private const string ApiKeyMissingMessage = "The KLARA API key is not configured.";
    private const string NumberFieldMissingMessage = "The KLARA employee number field is not chosen.";
    private const string MappingInvalidMessage = "The stored KLARA wage type mapping cannot be read. Save it again.";
    private const string KeyRefusedMessageFormat = "KLARA refused the API key or its role (HTTP {0}).";
    private const string RateLimitedMessage = "KLARA reports its rate limit (HTTP 429). Try again later.";
    private const string UnavailableMessageFormat = "KLARA gave no reliable answer (HTTP {0}): {1}";
    private const string NoStatus = "none";
    private const string HashSeparator = "\n";
    private const string CompactGuidFormat = "N";

    private static readonly string PeriodTooLongMessage =
        $"The KLARA period must not exceed {PayrollExportConstants.MaxPeriodDays} days.";

    public static void ValidateWholeMonths(DateOnly from, DateOnly until)
    {
        if (from > until)
        {
            throw new InvalidRequestException(FromAfterUntilMessage);
        }

        var isMonthStart = from.Day == 1;
        var isMonthEnd = until.Day == DateTime.DaysInMonth(until.Year, until.Month);
        if (!isMonthStart || !isMonthEnd)
        {
            throw new InvalidRequestException(WholeMonthsMessage);
        }

        if (until.DayNumber - from.DayNumber + 1 > PayrollExportConstants.MaxPeriodDays)
        {
            throw new InvalidRequestException(PeriodTooLongMessage);
        }
    }

    public static void EnsureConfigured(KlaraConnectorConfiguration configuration)
    {
        if (!configuration.ApiKeySet)
        {
            throw new KlaraConnectorException(ApiKeyMissingMessage, KlaraConnectorErrorCodes.NotConfigured);
        }

        if (configuration.EmployeeNumberField is null)
        {
            throw new KlaraConnectorException(NumberFieldMissingMessage, KlaraConnectorErrorCodes.NotConfigured);
        }

        if (configuration.MappingInvalid)
        {
            throw new KlaraConnectorException(MappingInvalidMessage, KlaraConnectorErrorCodes.NotConfigured);
        }
    }

    /// <summary>
    /// The exception that stops the whole run for this answer, or null when the answer only concerns one line.
    /// </summary>
    public static KlaraConnectorException? RunStopperFor<T>(KlaraCallResult<T> result)
    {
        if (result.IsOk)
        {
            return null;
        }

        if (result.HttpStatus is (int)HttpStatusCode.Unauthorized or (int)HttpStatusCode.Forbidden)
        {
            return new KlaraConnectorException(
                string.Format(CultureInfo.InvariantCulture, KeyRefusedMessageFormat, result.HttpStatus),
                KlaraConnectorErrorCodes.KeyRefused);
        }

        if (result.HttpStatus == (int)HttpStatusCode.TooManyRequests)
        {
            return new KlaraConnectorException(RateLimitedMessage, KlaraConnectorErrorCodes.RateLimited);
        }

        if (result.Outcome == KlaraCallOutcome.Uncertain)
        {
            return new KlaraConnectorException(
                string.Format(
                    CultureInfo.InvariantCulture,
                    UnavailableMessageFormat,
                    result.HttpStatus?.ToString(CultureInfo.InvariantCulture) ?? NoStatus,
                    result.ErrorMessage),
                KlaraConnectorErrorCodes.Unavailable);
        }

        return null;
    }

    public static string SourceHashOf(IEnumerable<KlaraPreviewLineDto> builderLines)
    {
        return HashOf(builderLines.Select(l => $"{l.ContentHash}|{(int)l.BlockReason}|{l.Sources}"));
    }

    public static string PlanHashOf(IEnumerable<KlaraPreviewLineDto> sendableLines)
    {
        return HashOf(sendableLines.Select(l =>
            $"{l.ContentHash}|{l.KlaraEmployeeId}|{l.KlaraContractId}|{l.KlaraPayslipId}"));
    }

    public static string RemarkFor(DateOnly from, DateOnly until, Guid runId)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            KlaraConnectorConstants.RemarkFormat,
            from.ToString(DateTimeFormats.IsoDate, CultureInfo.InvariantCulture),
            until.ToString(DateTimeFormats.IsoDate, CultureInfo.InvariantCulture),
            runId.ToString(CompactGuidFormat)[..KlaraConnectorConstants.RemarkRunIdLength]);
    }

    private static string HashOf(IEnumerable<string> parts)
    {
        var payload = string.Join(HashSeparator, parts);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
    }
}
