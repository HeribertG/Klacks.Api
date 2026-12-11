// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Warns once at startup when a setup code (Setup:FirstStartCode, KLACKS_SETUP_CODE in .env) is configured but cannot
/// work: shorter than the minimum it counts as not configured, longer than the input cap it can never be typed in
/// full. Only the fact is logged, never the code or its length.
/// </summary>
/// <param name="configuration">Provides the configured setup code</param>
/// <param name="logger">Startup logger</param>

using Klacks.Api.Application.Constants;
using Klacks.Api.Domain.Helpers;

namespace Klacks.Api.Infrastructure.Services;

public class FirstStartSetupCodeStartupReporter : IHostedService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<FirstStartSetupCodeStartupReporter> _logger;

    public FirstStartSetupCodeStartupReporter(
        IConfiguration configuration,
        ILogger<FirstStartSetupCodeStartupReporter> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var storedCode = _configuration[DeploymentConstants.FirstStartCodeConfigKey];

        if (FirstStartSetupCode.IsTooShort(storedCode))
        {
            _logger.LogWarning(
                "Setup code (KLACKS_SETUP_CODE) is ignored: it has fewer than {MinLength} characters, so the installation cannot be claimed with it",
                FirstStartSetupCode.MinNormalizedLength);
        }

        if (FirstStartSetupCode.IsTooLong(storedCode))
        {
            _logger.LogWarning(
                "Setup code (KLACKS_SETUP_CODE) is longer than {MaxLength} characters: an input of that length is refused, shorten the code",
                FirstStartSetupCode.MaxSuppliedLength);
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
