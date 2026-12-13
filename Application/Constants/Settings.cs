// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using Klacks.Api.Domain.Constants;

namespace Klacks.Api.Application.Constants
{
    public class Settings
    {
        public const string APP_NAME = "APP_NAME";
        public const string APP_ADDRESS_NAME = "APP_ADDRESS_NAME";
        public const string APP_ADDRESS_SUPPLEMENT = "APP_ADDRESS_SUPPLEMENT";
        public const string APP_ADDRESS_ADDRESS = "APP_ADDRESS_ADDRESS";
        public const string APP_ADDRESS_ZIP = "APP_ADDRESS_ZIP";
        public const string APP_ADDRESS_PLACE = "APP_ADDRESS_PLACE";
        public const string APP_ADDRESS_STATE = "APP_ADDRESS_STATE";
        public const string APP_ADDRESS_COUNTRY = "APP_ADDRESS_COUNTRY";
        public const string APP_ADDRESS_TIMEZONE = "APP_ADDRESS_TIMEZONE";
        public const string APP_ADDRESS_PHONE = "APP_ADDRESS_PHONE";
        public const string APP_ADDRESS_MAIL = "APP_ADDRESS_MAIL";

        public const string APP_AUTHENTICATION_TYPE = "authenticationType";
        public const string APP_ENABLE_SSL = "enabledSSL";
        public const string APP_DISPOSITION_NOTIFICATION = "dispositionNotification";
        public const string APP_REPLY_TO = "replyTo";
        public const string APP_OUTGOING_SERVER = "outgoingserver";
        public const string APP_OUTGOING_SERVER_TIMEOUT = "outgoingserverTimeout";
        public const string APP_READ_RECEIPT = "readReceipt";
        public const string APP_MARK = "mark";
        public const string APP_OUTGOING_SERVER_PORT = "outgoingserverPort";
        public const string APP_EMAIL_ADDRESS = "APP_ADDRESS_MAIL";
        public const string APP_SUBJECT = "subject";

        public const string APP_OUTGOING_SERVER_USERNAME = "outgoingserverUsername";
        public const string APP_OUTGOING_SERVER_PASSWORD = "outgoingserverPassword";

        public const string DEFAULT_WORKING_HOURS = "defaultWorkingHours";

        public const string SCHEDULING_MAX_WORK_DAYS = "SCHEDULING_MAX_WORK_DAYS";
        public const string SCHEDULING_MIN_REST_DAYS = "SCHEDULING_MIN_REST_DAYS";
        public const string SCHEDULING_MIN_PAUSE_HOURS = "SCHEDULING_MIN_PAUSE_HOURS";
        public const string SCHEDULING_MAX_OPTIMAL_GAP = "SCHEDULING_MAX_OPTIMAL_GAP";
        public const string SCHEDULING_MAX_DAILY_HOURS = "SCHEDULING_MAX_DAILY_HOURS";
        public const string SCHEDULING_MAX_WEEKLY_HOURS = "SCHEDULING_MAX_WEEKLY_HOURS";
        public const string SCHEDULING_MAX_CONSECUTIVE_DAYS = "SCHEDULING_MAX_CONSECUTIVE_DAYS";
        public const string SCHEDULING_MAX_CAPACITY_UTILIZATION = "SCHEDULING_MAX_CAPACITY_UTILIZATION";

        public const string ESCALATION_STAGE_MIN_MINUTES = "ESCALATION_STAGE_MIN_MINUTES";
        public const string ESCALATION_STAGE_MAX_MINUTES = "ESCALATION_STAGE_MAX_MINUTES";
        public const string ESCALATION_PREP_BUFFER_HOURS = "ESCALATION_PREP_BUFFER_HOURS";
        public const string PROACTIVE_APPROVAL_WINDOW_MINUTES = "PROACTIVE_APPROVAL_WINDOW_MINUTES";

        public const string REPLACEMENT_SHORT_NOTICE_HOURS = "REPLACEMENT_SHORT_NOTICE_HOURS";
        public const string REPLACEMENT_REQUEST_RETENTION_DAYS = "REPLACEMENT_REQUEST_RETENTION_DAYS";

        public const string REPORT_DEFAULT_TEMPLATES = "REPORT_DEFAULT_TEMPLATES";

        public const string SCHEDULE_EMAIL_SUBJECT_TEMPLATE = "SCHEDULE_EMAIL_SUBJECT_TEMPLATE";
        public const string SCHEDULE_EMAIL_BODY_TEMPLATE = "SCHEDULE_EMAIL_BODY_TEMPLATE";

        public const string PROMPT_TRANSLATIONS_PREFIX = "PROMPT_TRANSLATIONS_";

        public const string APP_INCOMING_SERVER = "incomingserver";
        public const string APP_INCOMING_SERVER_PORT = "incomingserverPort";
        public const string APP_INCOMING_SERVER_USERNAME = "incomingserverUsername";
        public const string APP_INCOMING_SERVER_PASSWORD = "incomingserverPassword";
        public const string APP_INCOMING_SERVER_SSL = "incomingserverSSL";
        public const string APP_INCOMING_SERVER_FOLDER = "incomingserverFolder";
        public const string APP_INCOMING_SERVER_POLL_INTERVAL = "incomingserverPollInterval";

        public const string WEB_SEARCH_PROVIDER = "WEB_SEARCH_PROVIDER";
        public const string WEB_SEARCH_API_KEY = "WEB_SEARCH_API_KEY";
        public const string WEB_SEARCH_MAX_RESULTS = "WEB_SEARCH_MAX_RESULTS";

        public const string SPAM_FILTER_SPAM_THRESHOLD = "SPAM_FILTER_SPAM_THRESHOLD";
        public const string SPAM_FILTER_UNCERTAIN_THRESHOLD = "SPAM_FILTER_UNCERTAIN_THRESHOLD";
        public const string SPAM_FILTER_LLM_ENABLED = "SPAM_FILTER_LLM_ENABLED";

        public const string EMAIL_ANALYSIS_ENABLED = "EMAIL_ANALYSIS_ENABLED";
        public const string MESSENGER_ANALYSIS_ENABLED = "MESSENGER_ANALYSIS_ENABLED";
        public const string INBOUND_CLARIFICATION_ENABLED = "INBOUND_CLARIFICATION_ENABLED";

        public const string DEEPL_API_KEY = "DEEPL_API_KEY";

        public const string KLARA_API_KEY = "KLARA_API_KEY";
        public const string KLARA_EMPLOYEE_NUMBER_FIELD = "KLARA_EMPLOYEE_NUMBER_FIELD";
        public const string KLARA_WAGE_TYPE_MAPPING = "KLARA_WAGE_TYPE_MAPPING";
        public const string OPENROUTESERVICE_API_KEY = SettingKeys.OpenRouteServiceApiKey;

        public const string ROUTE_MIN_TRAVEL_TIME_BY_CAR = SettingKeys.RouteMinTravelTimeByCar;
        public const string ROUTE_MIN_TRAVEL_TIME_BY_BICYCLE = SettingKeys.RouteMinTravelTimeByBicycle;
        public const string ROUTE_MIN_TRAVEL_TIME_BY_FOOT = SettingKeys.RouteMinTravelTimeByFoot;

        public const string INSTALLED_LANGUAGE_PREFIX = "INSTALLED_LANGUAGE_";

        public const string COMPANY_TAX_ID = "COMPANY_TAX_ID";
        public const string COMPANY_VAT_ID = "COMPANY_VAT_ID";
        public const string COMPANY_COMMERCIAL_REGISTER = "COMPANY_COMMERCIAL_REGISTER";

        public const string SCHEDULING_DEFAULT_WORK_ON_MONDAY = "SCHEDULING_DEFAULT_WORK_ON_MONDAY";
        public const string SCHEDULING_DEFAULT_WORK_ON_TUESDAY = "SCHEDULING_DEFAULT_WORK_ON_TUESDAY";
        public const string SCHEDULING_DEFAULT_WORK_ON_WEDNESDAY = "SCHEDULING_DEFAULT_WORK_ON_WEDNESDAY";
        public const string SCHEDULING_DEFAULT_WORK_ON_THURSDAY = "SCHEDULING_DEFAULT_WORK_ON_THURSDAY";
        public const string SCHEDULING_DEFAULT_WORK_ON_FRIDAY = "SCHEDULING_DEFAULT_WORK_ON_FRIDAY";
        public const string SCHEDULING_DEFAULT_WORK_ON_SATURDAY = "SCHEDULING_DEFAULT_WORK_ON_SATURDAY";
        public const string SCHEDULING_DEFAULT_WORK_ON_SUNDAY = "SCHEDULING_DEFAULT_WORK_ON_SUNDAY";
        public const string SCHEDULING_DEFAULT_PERFORMS_SHIFT_WORK = "SCHEDULING_DEFAULT_PERFORMS_SHIFT_WORK";

        public const string SCHEDULE_COMMAND_KEYWORD_FREE = "SCHEDULE_COMMAND_KEYWORD_FREE";
        public const string SCHEDULE_COMMAND_KEYWORD_EARLY = "SCHEDULE_COMMAND_KEYWORD_EARLY";
        public const string SCHEDULE_COMMAND_KEYWORD_LATE = "SCHEDULE_COMMAND_KEYWORD_LATE";
        public const string SCHEDULE_COMMAND_KEYWORD_NIGHT = "SCHEDULE_COMMAND_KEYWORD_NIGHT";
        public const string SCHEDULE_COMMAND_KEYWORD_NEG_FREE = "SCHEDULE_COMMAND_KEYWORD_NEG_FREE";
        public const string SCHEDULE_COMMAND_KEYWORD_NEG_EARLY = "SCHEDULE_COMMAND_KEYWORD_NEG_EARLY";
        public const string SCHEDULE_COMMAND_KEYWORD_NEG_LATE = "SCHEDULE_COMMAND_KEYWORD_NEG_LATE";
        public const string SCHEDULE_COMMAND_KEYWORD_NEG_NIGHT = "SCHEDULE_COMMAND_KEYWORD_NEG_NIGHT";

        public const string SCHEDULE_COMMAND_KEYWORD_FREE_DEFAULT = "FREE";
        public const string SCHEDULE_COMMAND_KEYWORD_EARLY_DEFAULT = "EARLY";
        public const string SCHEDULE_COMMAND_KEYWORD_LATE_DEFAULT = "LATE";
        public const string SCHEDULE_COMMAND_KEYWORD_NIGHT_DEFAULT = "NIGHT";
        public const string SCHEDULE_COMMAND_KEYWORD_NEG_FREE_DEFAULT = "-FREE";
        public const string SCHEDULE_COMMAND_KEYWORD_NEG_EARLY_DEFAULT = "-EARLY";
        public const string SCHEDULE_COMMAND_KEYWORD_NEG_LATE_DEFAULT = "-LATE";
        public const string SCHEDULE_COMMAND_KEYWORD_NEG_NIGHT_DEFAULT = "-NIGHT";

        public const string DATA_RETENTION_DAYS = "DATA_RETENTION_DAYS";
        public const int DATA_RETENTION_DAYS_DEFAULT = 3650;

        public const string ASSISTANT_STT_ENGINE = "ASSISTANT_STT_ENGINE";
        public const string ASSISTANT_STT_API_KEY = "ASSISTANT_STT_API_KEY";
        public const string ASSISTANT_STT_API_KEY_DEEPGRAM = "ASSISTANT_STT_API_KEY_DEEPGRAM";
        public const string ASSISTANT_STT_API_KEY_GROQ = "ASSISTANT_STT_API_KEY_GROQ";
        public const string ASSISTANT_STT_API_KEY_ASSEMBLYAI = "ASSISTANT_STT_API_KEY_ASSEMBLYAI";
        public const string ASSISTANT_TRANSCRIPTION_MODEL = "ASSISTANT_TRANSCRIPTION_MODEL";
        public const string ASSISTANT_TRANSCRIPTION_PROMPT = "ASSISTANT_TRANSCRIPTION_PROMPT";
        public const string ASSISTANT_ENHANCEMENT_ENABLED = "ASSISTANT_ENHANCEMENT_ENABLED";
        public const string ASSISTANT_OUTPUT_MODE = "ASSISTANT_OUTPUT_MODE";
        public const string ASSISTANT_TTS_PROVIDER = "ASSISTANT_TTS_PROVIDER";
        public const string ASSISTANT_TTS_VOICE = "ASSISTANT_TTS_VOICE";
        public const string ASSISTANT_TTS_API_KEY_OPENAI = "ASSISTANT_TTS_API_KEY_OPENAI";
        public const string ASSISTANT_TTS_API_KEY_ELEVENLABS = "ASSISTANT_TTS_API_KEY_ELEVENLABS";
        public const string ASSISTANT_TTS_API_KEY_GOOGLE = "ASSISTANT_TTS_API_KEY_GOOGLE";
        public const string ASSISTANT_TTS_LOCAL_BASE_URL = "ASSISTANT_TTS_LOCAL_BASE_URL";
        public const string ASSISTANT_TTS_LOCAL_LICENSE_ACCEPTED_BY = "ASSISTANT_TTS_LOCAL_LICENSE_ACCEPTED_BY";
        public const string ASSISTANT_TTS_LOCAL_LICENSE_ACCEPTED_AT = "ASSISTANT_TTS_LOCAL_LICENSE_ACCEPTED_AT";
        public const string ASSISTANT_TTS_LOCAL_LICENSE_VERSION = "ASSISTANT_TTS_LOCAL_LICENSE_VERSION";
        public const string ASSISTANT_SILENCE_THRESHOLD_MS = "ASSISTANT_SILENCE_THRESHOLD_MS";
        public const string ASSISTANT_BARGE_IN_ENABLED = "ASSISTANT_BARGE_IN_ENABLED";

        public const string ONBOARDING_STATE = "ONBOARDING_STATE";

        public const string UPDATE_AUTO_ENABLED = "UPDATE_AUTO_ENABLED";
        public const string UPDATE_CHANNEL = "UPDATE_CHANNEL";
        public const string UPDATE_CHECK_INTERVAL_HOURS = "UPDATE_CHECK_INTERVAL_HOURS";
        public const string UPDATE_MAINTENANCE_WINDOW_START = "UPDATE_MAINTENANCE_WINDOW_START";
        public const string UPDATE_MAINTENANCE_WINDOW_END = "UPDATE_MAINTENANCE_WINDOW_END";
        public const string UPDATE_NOTIFY_ONLY = "UPDATE_NOTIFY_ONLY";
        public const string UPDATE_BACKUP_RETENTION_COUNT = "UPDATE_BACKUP_RETENTION_COUNT";
        public const string UPDATE_PINNED_VERSION = "UPDATE_PINNED_VERSION";
        public const string UPDATER_CAPABILITIES = "UPDATER_CAPABILITIES";

        public const string SLACK_OWNER_BRIDGE_WATERMARK = "SLACK_OWNER_BRIDGE_WATERMARK";

        public const string AGENT_CONDITION_DIGEST_LAST_RUN_DATE = "AGENT_CONDITION_DIGEST_LAST_RUN_DATE";

        public const string KLACKSY_LEARNING_MIN_OCCURRENCES = "KLACKSY_LEARNING_MIN_OCCURRENCES";
        public const string KLACKSY_LEARNING_MIN_USERS = "KLACKSY_LEARNING_MIN_USERS";
        public const string KLACKSY_LEARNING_PRUNE_DAYS = "KLACKSY_LEARNING_PRUNE_DAYS";
        public const string KLACKSY_LEARNING_RETENTION_DAYS = "KLACKSY_LEARNING_RETENTION_DAYS";
        public const string KLACKSY_LEARNING_MIN_GOLDEN_CASES = "KLACKSY_LEARNING_MIN_GOLDEN_CASES";
        /// <summary>
        /// Collect, Gate or AutoApply; missing or unknown means Collect. Gate mutates the live catalogue for
        /// minutes per proposal and is only for installations without real users; it measures only when
        /// explicitly triggered.
        /// </summary>
        public const string KLACKSY_LEARNING_MODE = "KLACKSY_LEARNING_MODE";
        public const string KLACKSY_LEARNING_GATE_MIN_NET_GAIN = "KLACKSY_LEARNING_GATE_MIN_NET_GAIN";

        /// <summary>
        /// Optional override for the model whose full eval runs the learning loop reads as "the" reference
        /// run. The database also receives full eval runs of other models (nightly comparisons, other eval
        /// invocations); without a reference model the loop could pick up a run of a model nobody intended to
        /// learn from. Empty or missing falls back to the database's own default model (llm_models.is_default);
        /// if that is also absent, the learning loop has no reference run at all rather than guess one.
        /// </summary>
        public const string KLACKSY_LEARNING_REFERENCE_MODEL = "KLACKSY_LEARNING_REFERENCE_MODEL";

        /// <summary>
        /// The learned margin threshold of the Adaptive skill rerank (invariant culture), written by
        /// SkillRerankThresholdTuner and restored at startup. One value per installation; missing means the
        /// configured start value (KnowledgeIndex:SkillRerankMarginThreshold) is still in force.
        /// </summary>
        public const string KLACKSY_SKILL_RERANK_MARGIN = "KLACKSY_SKILL_RERANK_MARGIN";
    }
}

