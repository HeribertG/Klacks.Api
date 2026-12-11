// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/// <summary>
/// Maps the JSON document of an OAuth2/OIDC user-info endpoint to OAuth2UserInfo. Reads the standard OIDC claims and
/// the alternative names some OAuth2-only providers use. email_verified is read as a JSON boolean or as the strings
/// "true"/"false" (some providers send text); a missing or null claim stays null, any other value counts as false.
/// </summary>
/// <param name="userInfo">Root object of the user-info response</param>

using System.Text.Json;
using Klacks.Api.Domain.Interfaces.Authentification;

namespace Klacks.Api.Infrastructure.Services.Identity;

internal static class OAuth2UserInfoParser
{
    private const string SubjectClaim = "sub";
    private const string IdClaim = "id";
    private const string EmailClaim = "email";
    private const string EmailVerifiedClaim = "email_verified";
    private const string NameClaim = "name";
    private const string GivenNameClaim = "given_name";
    private const string FirstNameClaim = "first_name";
    private const string FamilyNameClaim = "family_name";
    private const string LastNameClaim = "last_name";
    private const string UsernameClaim = "username";
    private const string PictureClaim = "picture";
    private const string AvatarUrlClaim = "avatar_url";

    public static OAuth2UserInfo Parse(JsonElement userInfo)
    {
        return new OAuth2UserInfo
        {
            Id = GetStringProperty(userInfo, SubjectClaim, IdClaim),
            Email = GetStringProperty(userInfo, EmailClaim),
            EmailVerified = GetEmailVerified(userInfo),
            Name = GetStringProperty(userInfo, NameClaim),
            GivenName = GetStringProperty(userInfo, GivenNameClaim, FirstNameClaim),
            FamilyName = GetStringProperty(userInfo, FamilyNameClaim, LastNameClaim, UsernameClaim, SubjectClaim),
            Picture = GetStringProperty(userInfo, PictureClaim, AvatarUrlClaim)
        };
    }

    private static bool? GetEmailVerified(JsonElement userInfo)
    {
        if (userInfo.ValueKind != JsonValueKind.Object || !userInfo.TryGetProperty(EmailVerifiedClaim, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Null => null,
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.String => string.Equals(value.GetString()?.Trim(), bool.TrueString, StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }

    private static string? GetStringProperty(JsonElement element, params string[] propertyNames)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var name in propertyNames)
        {
            if (element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
            {
                return value.GetString();
            }
        }

        return null;
    }
}
