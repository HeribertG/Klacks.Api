// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Authentication handler for personal access tokens. Validates bearer tokens carrying the
/// well-known PAT prefix via hash lookup, mirrors the login JWT claims for the token owner
/// and throttles last-used tracking; all other tokens fall through to the JWT handler. The principal
/// also carries the token id and its access mode (Read/Write), which the MCP surface enforces. A token only
/// works while its owner holds CanManageAccessTokens (Admin only), so tokens of every other account (manual, OAuth or
/// older ones, Supervisor tokens included) are refused like an invalid token. A token issued through the OAuth server is refused as well while the
/// OAuth connection mode is off.
/// </summary>
/// <param name="tokenRepository">Repository used for hash lookup and last-used updates</param>
/// <param name="userManager">Identity user manager used to load the token owner and roles</param>
/// <param name="oauthPolicy">Tells whether OAuth connections are switched off, which also stops OAuth-issued tokens</param>

using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Klacks.Api.Application.Interfaces.OAuth;
using Klacks.Api.Domain.Constants;
using Klacks.Api.Domain.Enums;
using Klacks.Api.Domain.Interfaces.Authentification;
using Klacks.Api.Domain.Models.Authentification;
using Klacks.Api.Domain.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Klacks.Api.Infrastructure.Authentication;

public class PatAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private const string InvalidTokenMessage = "Invalid or expired personal access token.";

    private readonly IPersonalAccessTokenRepository _tokenRepository;
    private readonly UserManager<AppUser> _userManager;
    private readonly IOAuthRedirectTrustPolicy _oauthPolicy;

    public PatAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IPersonalAccessTokenRepository tokenRepository,
        UserManager<AppUser> userManager,
        IOAuthRedirectTrustPolicy oauthPolicy)
        : base(options, logger, encoder)
    {
        _tokenRepository = tokenRepository;
        _userManager = userManager;
        _oauthPolicy = oauthPolicy;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var rawToken = ReadBearerToken();
        if (rawToken == null || !rawToken.StartsWith(PatConstants.TokenPrefix, StringComparison.Ordinal))
        {
            return AuthenticateResult.NoResult();
        }

        var tokenHash = PatTokenGenerator.HashToken(rawToken);
        var token = await _tokenRepository.GetByHashAsync(tokenHash, Context.RequestAborted);
        if (token == null || token.IsDeleted)
        {
            return AuthenticateResult.Fail(InvalidTokenMessage);
        }

        if (token.IsOAuthIssued && (await _oauthPolicy.GetSettingsAsync(Context.RequestAborted)).Mode == OAuthConnectionMode.Off)
        {
            Logger.LogInformation("Refused an OAuth-issued access token because OAuth connections are switched off");
            return AuthenticateResult.Fail(InvalidTokenMessage);
        }

        var utcNow = DateTime.UtcNow;
        if (token.ExpiresAt.HasValue && token.ExpiresAt.Value <= utcNow)
        {
            return AuthenticateResult.Fail(InvalidTokenMessage);
        }

        var user = await _userManager.FindByIdAsync(token.UserId);
        if (user == null)
        {
            return AuthenticateResult.Fail(InvalidTokenMessage);
        }

        // A personal access token bypasses the credential check entirely, so without this a
        // deactivated or locked-out owner would keep working through their tokens indefinitely.
        // The generic token message is reused on purpose: the state of an account must not be
        // readable from an unauthenticated request. Last-used is not touched for a refused token.
        if (user.DeactivatedAt is not null || await _userManager.IsLockedOutAsync(user))
        {
            Logger.LogWarning("Refused a personal access token for blocked account {UserId}", user.Id);
            return AuthenticateResult.Fail(InvalidTokenMessage);
        }

        var roles = await _userManager.GetRolesAsync(user);
        if (!Permissions.HasPermission(Permissions.ExpandRoles(roles), Permissions.CanManageAccessTokens))
        {
            Logger.LogWarning("Refused a personal access token of account {UserId} without token permission", user.Id);
            return AuthenticateResult.Fail(InvalidTokenMessage);
        }

        await UpdateLastUsedIfStaleAsync(token, utcNow);

        var principal = BuildPrincipal(user, roles, token, utcNow);

        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }

    private string? ReadBearerToken()
    {
        var header = Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(header))
        {
            return null;
        }

        if (!AuthenticationHeaderValue.TryParse(header, out var parsed))
        {
            return null;
        }

        if (!string.Equals(parsed.Scheme, JwtBearerDefaults.AuthenticationScheme, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return parsed.Parameter;
    }

    private async Task UpdateLastUsedIfStaleAsync(PersonalAccessToken token, DateTime utcNow)
    {
        if (token.LastUsedAt.HasValue && utcNow - token.LastUsedAt.Value < PatConstants.LastUsedUpdateInterval)
        {
            return;
        }

        await _tokenRepository.UpdateLastUsedAsync(token.Id, utcNow, Context.RequestAborted);
    }

    private ClaimsPrincipal BuildPrincipal(AppUser user, IList<string> roles, PersonalAccessToken token, DateTime utcNow)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Email, user.Email ?? string.Empty),
            new Claim(ClaimTypes.Name, user.UserName ?? string.Empty),
            new Claim(ClaimTypes.GivenName, user.FirstName),
            new Claim(ClaimTypes.Surname, user.LastName),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(JwtRegisteredClaimNames.Iat, new DateTimeOffset(utcNow).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new Claim(PatConstants.TokenIdClaimType, token.Id.ToString()),
            new Claim(PatConstants.AccessModeClaimType, token.AccessMode.ToString())
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var identity = new ClaimsIdentity(claims, Scheme.Name);

        return new ClaimsPrincipal(identity);
    }
}
