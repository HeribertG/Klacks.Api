// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Domain.Constants;

namespace Klacks.Api.Application.Constants;

/// <summary>
/// Setting keys that must not be written on the public Playground: the DeepL key, every STT and TTS provider key and
/// the STT engine / TTS provider choice, the local voice address and its licence consent keys, plus the update channel and the pinned update version (the demo admin must not
/// steer which release an updater would install), and the four OAuth connection settings (the demo admin must not change the trusted redirect list), and the outgoing and incoming
/// mail server settings (a visitor must not point the server at a mail host of their choice: sending and mailbox polling would then run from the operator's address), and the KLARA payroll connector settings (key, number field, wage type mapping: the connector writes into a real payroll). Voice, output mode, thresholds, transcription model and all other settings
/// are deliberately not listed because the UI and the app write them in normal operation.
/// </summary>
public static class PlaygroundBlockedSettingKeys
{
    public static readonly IReadOnlySet<string> Keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        Settings.DEEPL_API_KEY,
        Settings.ASSISTANT_STT_ENGINE,
        Settings.ASSISTANT_STT_API_KEY,
        Settings.ASSISTANT_STT_API_KEY_DEEPGRAM,
        Settings.ASSISTANT_STT_API_KEY_GROQ,
        Settings.ASSISTANT_STT_API_KEY_ASSEMBLYAI,
        Settings.ASSISTANT_TTS_PROVIDER,
        Settings.ASSISTANT_TTS_API_KEY_OPENAI,
        Settings.ASSISTANT_TTS_API_KEY_ELEVENLABS,
        Settings.ASSISTANT_TTS_API_KEY_GOOGLE,
        Settings.ASSISTANT_TTS_LOCAL_BASE_URL,
        Settings.ASSISTANT_TTS_LOCAL_LICENSE_ACCEPTED_BY,
        Settings.ASSISTANT_TTS_LOCAL_LICENSE_ACCEPTED_AT,
        Settings.ASSISTANT_TTS_LOCAL_LICENSE_VERSION,
        Settings.UPDATE_PINNED_VERSION,
        Settings.UPDATE_CHANNEL,
        SettingKeys.OAuthConnectionsMode,
        SettingKeys.OAuthAllowLoopback,
        SettingKeys.OAuthAllowWrite,
        SettingKeys.OAuthCustomRedirectTargets,
        Settings.APP_OUTGOING_SERVER,
        Settings.APP_OUTGOING_SERVER_PORT,
        Settings.APP_OUTGOING_SERVER_USERNAME,
        Settings.APP_OUTGOING_SERVER_PASSWORD,
        Settings.APP_OUTGOING_SERVER_TIMEOUT,
        Settings.APP_ENABLE_SSL,
        Settings.APP_AUTHENTICATION_TYPE,
        Settings.APP_REPLY_TO,
        Settings.APP_INCOMING_SERVER,
        Settings.APP_INCOMING_SERVER_PORT,
        Settings.APP_INCOMING_SERVER_USERNAME,
        Settings.APP_INCOMING_SERVER_PASSWORD,
        Settings.APP_INCOMING_SERVER_SSL,
        Settings.APP_INCOMING_SERVER_FOLDER,
        Settings.APP_INCOMING_SERVER_POLL_INTERVAL,
        Settings.KLARA_API_KEY,
        Settings.KLARA_EMPLOYEE_NUMBER_FIELD,
        Settings.KLARA_WAGE_TYPE_MAPPING,
    };

    public static bool IsBlocked(string? settingKey) => !string.IsNullOrEmpty(settingKey) && Keys.Contains(settingKey);
}
