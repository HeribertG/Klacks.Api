// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// HTTP adapter of KLARA's public payroll API. The HttpClient is the named client KlaraConnectorConstants.HttpClientName
/// with the fixed base address, an explicit timeout, no automatic redirect and no retry handler; this class never
/// repeats a call either. The API key is read from the settings for every call and sent only in the X-API-KEY header;
/// it is never logged, never put into a URL and never part of a result. Classification: 2xx with a readable body is Ok;
/// 400, 401, 403, 404 and 429 are Rejected (KLARA's error uuid and message are kept); every other answer (timeout,
/// connection failure, redirect, other 4xx, 5xx, unreadable or incomplete body) is Uncertain, because it does not tell
/// whether KLARA changed anything. A cancellation by the caller is rethrown.
/// </summary>
/// <param name="httpClient">The named KLARA client from IHttpClientFactory</param>
/// <param name="settingsStore">Reads the decrypted API key</param>
/// <param name="logger">Logs outcomes without key, headers or bodies</param>
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Mime;
using System.Text.Json;
using Klacks.Api.Application.Constants;
using Klacks.Api.Application.DTOs.Exports.Klara;
using Klacks.Api.Application.Interfaces.Exports.Klara;
using Klacks.Api.Domain.Enums;

namespace Klacks.Api.Infrastructure.Services.Exports.Klara;

public class KlaraPayrollClient : IKlaraPayrollClient
{
    private const string NotConfiguredMessage = "The KLARA API key is not configured.";
    private const string InvalidKeyMessage = "The stored KLARA API key contains characters that cannot be sent in a header.";
    private const string TimeoutMessage = "KLARA did not answer in time.";
    private const string ConnectionFailedMessage = "The connection to KLARA failed.";
    private const string UnreadableMessage = "KLARA's answer could not be read.";
    private const string UnexpectedStatusFormat = "KLARA answered with an unexpected status {0}.";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly HashSet<HttpStatusCode> RejectingStatuses =
    [
        HttpStatusCode.BadRequest,
        HttpStatusCode.Unauthorized,
        HttpStatusCode.Forbidden,
        HttpStatusCode.NotFound,
        HttpStatusCode.TooManyRequests,
    ];

    private readonly HttpClient _httpClient;
    private readonly IKlaraConnectorSettingsStore _settingsStore;
    private readonly ILogger<KlaraPayrollClient> _logger;

    public KlaraPayrollClient(
        HttpClient httpClient,
        IKlaraConnectorSettingsStore settingsStore,
        ILogger<KlaraPayrollClient> logger)
    {
        _httpClient = httpClient;
        _settingsStore = settingsStore;
        _logger = logger;
    }

    public Task<KlaraCallResult<IReadOnlyList<KlaraEmployee>>> ListEmployeesAsync(CancellationToken cancellationToken)
    {
        return SendAsync<IReadOnlyList<KlaraEmployee>, List<KlaraEmployee>>(
            () => new HttpRequestMessage(HttpMethod.Get, KlaraConnectorConstants.EmployeesShortInfoPath),
            list => list,
            cancellationToken);
    }

    public Task<KlaraCallResult<KlaraAddableSalaryItems>> GetAddableSalaryItemsAsync(
        long employeeId,
        DateOnly month,
        CancellationToken cancellationToken)
    {
        var path = string.Format(
            CultureInfo.InvariantCulture,
            KlaraConnectorConstants.AddableSalaryItemsPathFormat,
            employeeId,
            Uri.EscapeDataString(month.ToString(KlaraConnectorConstants.MonthQueryFormat, CultureInfo.InvariantCulture)));

        return SendAsync<KlaraAddableSalaryItems, KlaraAddableSalaryItems>(
            () => new HttpRequestMessage(HttpMethod.Get, path),
            items => items.ContractId > 0 && items.PayslipId > 0 ? items : null,
            cancellationToken);
    }

    public Task<KlaraCallResult<KlaraAddedSalaryItem>> AddSalaryItemAsync(
        long contractId,
        long payslipId,
        string code,
        decimal quantity,
        string remark,
        CancellationToken cancellationToken)
    {
        var path = string.Format(
            CultureInfo.InvariantCulture,
            KlaraConnectorConstants.AddSalaryItemPathFormat,
            contractId,
            payslipId);
        var body = new KlaraSalaryItemRequestBody(code, new KlaraSalaryItemValuesBody(quantity), remark);

        return SendAsync<KlaraAddedSalaryItem, KlaraAddedSalaryItem>(
            () => new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body, options: JsonOptions) },
            item => item.Id is > 0 ? item : null,
            cancellationToken);
    }

    private async Task<KlaraCallResult<TResult>> SendAsync<TResult, TBody>(
        Func<HttpRequestMessage> createRequest,
        Func<TBody, TResult?> accept,
        CancellationToken cancellationToken)
        where TResult : class
    {
        var apiKey = await _settingsStore.GetApiKeyAsync(cancellationToken);
        if (string.IsNullOrEmpty(apiKey))
        {
            return Failure<TResult>(KlaraCallOutcome.Rejected, null, null, NotConfiguredMessage);
        }

        using var request = createRequest();
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(MediaTypeNames.Application.Json));
        if (apiKey.Any(char.IsControl)
            || !request.Headers.TryAddWithoutValidation(KlaraConnectorConstants.ApiKeyHeader, apiKey))
        {
            return Failure<TResult>(KlaraCallOutcome.Rejected, null, null, InvalidKeyMessage);
        }

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning("KLARA {Method} timed out.", request.Method);
            return Failure<TResult>(KlaraCallOutcome.Uncertain, null, null, TimeoutMessage);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning("KLARA {Method} failed: {Error}.", request.Method, ex.HttpRequestError);
            return Failure<TResult>(KlaraCallOutcome.Uncertain, null, null, ConnectionFailedMessage);
        }

        using (response)
        {
            var status = (int)response.StatusCode;
            if (response.IsSuccessStatusCode)
            {
                var value = await ReadAsync(response, accept, cancellationToken);
                return value is null
                    ? Failure<TResult>(KlaraCallOutcome.Uncertain, status, null, UnreadableMessage)
                    : KlaraCallResult<TResult>.Ok(value, status);
            }

            var error = await ReadErrorAsync(response, cancellationToken);
            var outcome = RejectingStatuses.Contains(response.StatusCode) ? KlaraCallOutcome.Rejected : KlaraCallOutcome.Uncertain;
            var message = error?.Message
                ?? string.Format(CultureInfo.InvariantCulture, UnexpectedStatusFormat, status);
            _logger.LogWarning("KLARA {Method} answered HTTP {Status} ({Outcome}).", request.Method, status, outcome);
            return Failure<TResult>(outcome, status, error?.Uuid, message);
        }
    }

    private async Task<TResult?> ReadAsync<TResult, TBody>(
        HttpResponseMessage response,
        Func<TBody, TResult?> accept,
        CancellationToken cancellationToken)
        where TResult : class
    {
        try
        {
            var body = await response.Content.ReadFromJsonAsync<TBody>(JsonOptions, cancellationToken);
            return body is null ? null : accept(body);
        }
        catch (Exception ex) when (IsUnreadable(ex, cancellationToken))
        {
            _logger.LogWarning("KLARA answer body could not be read ({ExceptionType}).", ex.GetType().Name);
            return null;
        }
    }

    private async Task<KlaraErrorBody?> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<KlaraErrorBody>(JsonOptions, cancellationToken);
        }
        catch (Exception ex) when (IsUnreadable(ex, cancellationToken))
        {
            _logger.LogWarning("KLARA answer body could not be read ({ExceptionType}).", ex.GetType().Name);
            return null;
        }
    }

    private static bool IsUnreadable(Exception exception, CancellationToken cancellationToken) => exception switch
    {
        JsonException or NotSupportedException or HttpRequestException or IOException => true,
        OperationCanceledException => !cancellationToken.IsCancellationRequested,
        _ => false,
    };

    private static KlaraCallResult<T> Failure<T>(KlaraCallOutcome outcome, int? status, string? uuid, string message)
    {
        return new KlaraCallResult<T>(outcome, default, status, uuid, message);
    }
}
