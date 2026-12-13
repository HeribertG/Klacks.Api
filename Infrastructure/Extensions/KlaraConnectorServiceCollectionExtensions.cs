// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Wires the KLARA payroll connector: the named HttpClient with the fixed base address, an explicit timeout, a primary
/// handler that does not follow redirects (a redirect would carry the X-API-KEY header elsewhere and could replay a POST)
/// and deliberately no retry or resilience handler (adding a salary item is not idempotent); plus the settings store,
/// the repositories and the three services. Only the global redacting logger of AddRedactedHttpClientLogging applies.
/// </summary>
using Klacks.Api.Application.Constants;
using Klacks.Api.Application.Interfaces.Exports.Klara;
using Klacks.Api.Application.Services.Exports.Klara;
using Klacks.Api.Infrastructure.Repositories.Exports;
using Klacks.Api.Infrastructure.Services.Exports.Klara;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Klacks.Api.Infrastructure.Extensions;

public static class KlaraConnectorServiceCollectionExtensions
{
    public static IServiceCollection AddKlaraPayrollConnector(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddHttpClient<IKlaraPayrollClient, KlaraPayrollClient>(KlaraConnectorConstants.HttpClientName, client =>
            {
                client.BaseAddress = new Uri(KlaraConnectorConstants.BaseUrl);
                client.Timeout = TimeSpan.FromSeconds(KlaraConnectorConstants.RequestTimeoutSeconds);
                client.MaxResponseContentBufferSize = KlaraConnectorConstants.MaxResponseBytes;
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });

        services.AddScoped<IKlaraConnectorSettingsStore, KlaraConnectorSettingsStore>();
        services.AddScoped<IKlaraSendRunRepository, KlaraSendRunRepository>();
        services.AddScoped<IKlaraSendLedgerRepository, KlaraSendLedgerRepository>();
        services.AddScoped<IKlaraPayrollPreviewService, KlaraPayrollPreviewService>();
        services.AddScoped<IKlaraPayrollSendService, KlaraPayrollSendService>();
        services.AddScoped<IKlaraConnectorAdministrationService, KlaraConnectorAdministrationService>();

        return services;
    }
}
