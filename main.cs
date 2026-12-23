using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    // =========================================================================
    // PROJECT & UPDATE CONSTANTS
    // =========================================================================
    private const string ScriptVersion = "2.2.1";
    private const string DefaultUpdateChannel = "stable";
    private const string GitHubRepoOwner = "neoshadow02";
    private const string GitHubRepoName = "sbot_giveaway";
    private const string GitHubRepoUrl = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName;
    private const string GitHubLatestReleaseUrl = "https://api.github.com/repos/" + GitHubRepoOwner + "/" + GitHubRepoName + "/releases/latest";
    private const string GitHubDevCommitUrl = "https://api.github.com/repos/" + GitHubRepoOwner + "/" + GitHubRepoName + "/commits/dev";
    private const string GitHubDevCommitsListUrl = "https://api.github.com/repos/" + GitHubRepoOwner + "/" + GitHubRepoName + "/commits?sha=dev&per_page=20";
    private const string GitHubReleasesListUrl = "https://api.github.com/repos/" + GitHubRepoOwner + "/" + GitHubRepoName + "/releases?per_page=15";
    private const string GitHubReleasesFallbackUrl = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/releases/latest";
    private const string GitHubDevBranchUrl = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/tree/dev";
    private const string GitHubDevCommitsWebUrl = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/commits/dev";
    private const string GitHubReleasesWebUrl = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/releases";
    private const string GitHubReleaseUrlPrefix = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/";
    private const string GitHubRawFileUrlTemplate = "https://raw.githubusercontent.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/{0}/{1}";
    private const bool RequireSha256Verification = true; // Strict supply-chain integrity check against SHA256SUMS
    private const string Sha256SumsFileName = "SHA256SUMS";
    private const int MaxSha256SumsBytes = 64 * 1024;

    private const string GlobalPrefix = "sbot_giveaway_";
    private const string LegacyGlobalPrefix = "GIVEAWAY_";
    private const string LogTag = "[Giveaway]";
    private const string PluginsRootFolderName = "plugins";
    private const string PluginUpdatesFolderName = "updates";
    private const string PluginDataFolderName = "data";
    private const string PluginBackupsFolderName = "backups";
    private const string PluginSettingsFileName = "settings.json";
    private const int MaxSettingsBackups = 10;
    private const string PluginReadmeLinkFileName = "readme.lnk";
    private const string PluginReadmeUrlFallbackFileName = "readme.url";
    private const string GitHubTokenFileName = "github_token.txt";
    private const string GitHubTokenEnvVar = "SBOT_GIVEAWAY_GITHUB_TOKEN";
    private const string StreamElementsJwtFileName = "streamelements_jwt.txt";
    private const string StreamElementsJwtEnvVar = "SBOT_GIVEAWAY_SE_JWT";
    private const string StreamElementsApiHost = "api.streamelements.com";
    private const string DefaultTickTimerName = "[Giveaway] - Timer - Tick";
    private const string DefaultTickTimerId = "d7a807d4-37f7-5b15-9942-34a1c3f90b10";

    private const int UpdateCheckIntervalHours = 24;
    private const int ManualUpdateCooldownSeconds = 15;
    private const int UpdateCheckTimeoutMs = 8000;
    private const int UpdateDownloadTimeoutMs = 15000;
    private const int StreamElementsTimeoutMs = 5000;
    private const int MaxChatMessageLength = 490;
    private const int MaxReleaseJsonBytes = 512 * 1024;             // 512 KB
    private const int MaxChangelogJsonBytes = 512 * 1024;           // 512 KB
    private const int MaxStreamElementsJsonBytes = 128 * 1024;      // 128 KB
    private const int MaxImportDownloadBytes = 2 * 1024 * 1024;     // 2 MB
    private const int MaxImportDecompressedBytes = 4 * 1024 * 1024; // 4 MB
    private const int MaxPrizeLength = 120;
    private const int MaxReelParticipants = 60;

    // =========================================================================
    // PERSISTENT GLOBAL VARIABLE KEYS
    // =========================================================================
    private const string VarLanguage = GlobalPrefix + "giveawayLanguage";
    private const string VarStateJson = GlobalPrefix + "state_json";
    private const string VarOverlayVisible = GlobalPrefix + "overlay_visible";
    private const string VarRuntimeExcludedUsers = GlobalPrefix + "runtime_excluded_users";

    // Config globals
    private const string VarDefaultPrize = GlobalPrefix + "giveawayDefaultPrize";
    private const string VarDefaultDurationMin = GlobalPrefix + "giveawayDefaultDurationMin";
    private const string VarAutoDrawOnClose = GlobalPrefix + "giveawayAutoDrawOnClose";
    private const string VarDrawDurationMs = GlobalPrefix + "giveawayDrawDurationMs";
    private const string VarOverlayAutoShow = GlobalPrefix + "giveawayOverlayAutoShow";
    private const string VarOverlayAutoHideSec = GlobalPrefix + "giveawayOverlayAutoHideSec";
    private const string VarWinnerActionName = GlobalPrefix + "giveawayWinnerActionName";
    private const string VarJoinCommand = GlobalPrefix + "giveawayJoinCommand";
    private const string VarTickTimerId = GlobalPrefix + "giveawayTickTimerId";

    // Deck Sync (Elgato Stream Deck & Streamer.bot Online Decks)
    private const string VarStreamDeckEnabled = GlobalPrefix + "giveawayStreamDeckEnabled";
    private const string VarStreamDeckButtonId = GlobalPrefix + "giveawayStreamDeckButtonId";
    private const string VarStreamDeckIndicatorButtonId = GlobalPrefix + "giveawayStreamDeckIndicatorButtonId";
    private const string VarStreamDeckInvertState = GlobalPrefix + "giveawayStreamDeckInvertState";
    private const string VarOnlineDeckEnabled = GlobalPrefix + "giveawayOnlineDeckEnabled";
    private const string VarOnlineDeckId = GlobalPrefix + "giveawayOnlineDeckId";
    private const string VarOnlineDeckItemId = GlobalPrefix + "giveawayOnlineDeckItemId";
    private const string VarOnlineDeckIndicatorItemId = GlobalPrefix + "giveawayOnlineDeckIndicatorItemId";
    private const string VarOnlineDeckInvertState = GlobalPrefix + "giveawayOnlineDeckInvertState";
    private const string VarDeckIndicatorTitleFormat = GlobalPrefix + "giveawayDeckIndicatorTitleFormat";
    private const string VarDeckIndicatorIdleTitle = GlobalPrefix + "giveawayDeckIndicatorIdleTitle";

    private const string VarTicketCost = GlobalPrefix + "giveawayTicketCost";
    private const string VarMinTicketsPerUser = GlobalPrefix + "giveawayMinTicketsPerUser";
    private const string VarMaxTicketsPerUser = GlobalPrefix + "giveawayMaxTicketsPerUser";
    private const string VarAllowTopUp = GlobalPrefix + "giveawayAllowTopUp";
    private const string VarSubMultiplier = GlobalPrefix + "giveawaySubMultiplier";
    private const string VarVipMultiplier = GlobalPrefix + "giveawayVipMultiplier";
    private const string VarFollowerMultiplier = GlobalPrefix + "giveawayFollowerMultiplier";
    private const string VarMultiplierMode = GlobalPrefix + "giveawayMultiplierMode";

    private const string VarCurrencySystem = GlobalPrefix + "giveawayCurrencySystem";
    private const string VarCurrencyVarName = GlobalPrefix + "giveawayCurrencyVarName";
    private const string VarCurrencyLabel = GlobalPrefix + "giveawayCurrencyLabel";
    private const string VarStreamElementsChannelId = GlobalPrefix + "giveawayStreamElementsChannelId";
    private const string VarRefundOnCancel = GlobalPrefix + "giveawayRefundOnCancel";

    private const string VarExcludedGroups = GlobalPrefix + "giveawayExcludedGroups";
    private const string VarExcludedUsers = GlobalPrefix + "giveawayExcludedUsers";
    private const string VarExcludeBroadcaster = GlobalPrefix + "giveawayExcludeBroadcaster";
    private const string VarRequireFollower = GlobalPrefix + "giveawayRequireFollower";
    private const string VarMinFollowDays = GlobalPrefix + "giveawayMinFollowDays";
    private const string VarMinFollowMinutes = GlobalPrefix + "giveawayMinFollowMinutes";
    private const string VarRequireSubscriber = GlobalPrefix + "giveawayRequireSubscriber";
    private const string VarRequireVip = GlobalPrefix + "giveawayRequireVip";
    private const string VarRankSystemName = GlobalPrefix + "giveawayRankSystemName";
    private const string VarRequiredRank = GlobalPrefix + "giveawayRequiredRank";

    private const string VarRequireClaim = GlobalPrefix + "giveawayRequireClaim";
    private const string VarClaimCommand = GlobalPrefix + "giveawayClaimCommand";
    private const string VarClaimTimeoutSec = GlobalPrefix + "giveawayClaimTimeoutSec";
    private const string VarAutoRerollOnClaimTimeout = GlobalPrefix + "giveawayAutoRerollOnClaimTimeout";

    private const string VarAnnounceEntries = GlobalPrefix + "giveawayAnnounceEntries";
    private const string VarReminderSeconds = GlobalPrefix + "giveawayReminderSeconds";

    // Standard updater & debug globals
    private const string VarCheckForUpdates = GlobalPrefix + "giveawayCheckForUpdates";
    private const string VarUpdateNotifyChat = GlobalPrefix + "giveawayUpdateNotifyChat";
    private const string VarUpdateChannel = GlobalPrefix + "giveawayUpdateChannel";
    private const string VarDebugMode = GlobalPrefix + "giveawayDebugMode";
    private const string VarScriptVersion = GlobalPrefix + "script_version";
    private const string VarLatestVersion = GlobalPrefix + "latest_version";
    private const string VarUpdateAvailable = GlobalPrefix + "update_available";
    private const string VarLastUpdateCheckIso = GlobalPrefix + "last_update_check_iso";
    private const string VarLastManualUpdateIso = GlobalPrefix + "last_manual_update_iso";
    private const string VarInstalledDevSha = GlobalPrefix + "installed_dev_sha";
    private const string VarLatestDevSha = GlobalPrefix + "latest_dev_sha";

    // =========================================================================
    // RUNTIME LOCKS, REGEXES & IN-FLIGHT GUARDS
    // =========================================================================
    private static readonly object StateLock = new object();
    private static readonly object UiLock = new object();
    private static Window ActiveSettingsWindow;
    private static readonly Dictionary<string, List<ChangelogEntry>> ChangelogCache = new Dictionary<string, List<ChangelogEntry>>(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, bool> InFlightPurchases = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

    private static PluginSettings CachedSettings;
    private static DateTime CachedSettingsWriteUtc = DateTime.MinValue;
    private static string CachedSettingsPath = "";

    // Snapshot of the current action's args per thread so concurrent Execute C# Method calls
    // (such as the 1-second TimerTick) on Streamer.bot's shared CPHInline singleton instance
    // can NEVER overwrite this.args mid-execution.
    [ThreadStatic]
    private static Dictionary<string, object> _threadArgs;

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(200);
    private static readonly Regex StrictTagNameRegex = new Regex(
        @"^[vV]?\d+\.\d+(?:\.\d+){0,2}(?:-[0-9A-Za-z.-]+)?$",
        RegexOptions.Compiled,
        RegexTimeout);
    private static readonly Regex StrictCleanVersionRegex = new Regex(
        @"^\d+\.\d+(?:\.\d+){0,2}$",
        RegexOptions.Compiled,
        RegexTimeout);
    private static readonly Regex StrictCommitShaRegex = new Regex(
        @"^[0-9a-fA-F]{7,64}$",
        RegexOptions.Compiled,
        RegexTimeout);
    private static readonly Regex StrictUpdateFolderNameRegex = new Regex(
        @"^(?:\d+\.\d+(?:\.\d+){0,2}|dev-[0-9a-fA-F]{7,12})$",
        RegexOptions.Compiled,
        RegexTimeout);
    private static readonly Regex SafeChannelIdRegex = new Regex(
        @"^[A-Za-z0-9_-]{8,64}$",
        RegexOptions.Compiled,
        RegexTimeout);
    private static readonly Regex SafeLoginRegex = new Regex(
        @"^[A-Za-z0-9_]{1,50}$",
        RegexOptions.Compiled,
        RegexTimeout);
    private static readonly Regex SafeVarNameRegex = new Regex(
        @"^[A-Za-z0-9_.-]{1,64}$",
        RegexOptions.Compiled,
        RegexTimeout);
    private static readonly Regex SafeTemplateKeyRegex = new Regex(
        @"^[a-z0-9_-]{1,32}$",
        RegexOptions.Compiled,
        RegexTimeout);

    private static readonly string[] CustomMessageKeys = new string[]
    {
        "langMsgOpened",
        "langMsgOpenedFree",
        "langMsgAlreadyOpen",
        "langMsgNotOpen",
        "langMsgNotActive",
        "langMsgClosed",
        "langMsgStatusOpen",
        "langMsgStatusClosed",
        "langMsgStatusPendingClaim",
        "langMsgStatusClaimed",
        "langMsgCancelled",
        "langMsgReset",
        "langMsgReminder",
        "langMsgUserExcludedAdmin",
        "langMsgUserUnexcludedAdmin",
        "langMsgJoined",
        "langMsgJoinedFree",
        "langMsgInvalidTicketCount",
        "langMsgAlreadyEntered",
        "langMsgMaxTicketsReached",
        "langMsgInsufficientCurrency",
        "langMsgCurrencyError",
        "langMsgMyTickets",
        "langMsgNotEntered",
        "langMsgExcluded",
        "langMsgRequireFollower",
        "langMsgRequireFollowAge",
        "langMsgFollowInfoMissing",
        "langMsgRequireSub",
        "langMsgRequireVip",
        "langMsgRequireRank",
        "langMsgRankCheckEligible",
        "langMsgRankCheckNotEligible",
        "langMsgRankCheckDisabled",
        "langMsgRankSystemNotFound",
        "langMsgNoParticipants",
        "langMsgNoEligibleReroll",
        "langMsgDrawing",
        "langMsgWinnerClaim",
        "langMsgWinnerInstant",
        "langMsgClaimed",
        "langMsgClaimTimeout",
        "langMsgClaimTimeoutReroll",
        "langMsgTemplateNotFound",
        "langMsgTemplateList",
        "langMsgNoTemplates",
        "langMsgPermissionDenied",
        "langMsgUpdateAvailable",
        "langMsgUpdateUpToDate",
        "langMsgUpdateCheckFailed",
        "langMsgUpdateDenied",
        "langMsgUpdateDownloadSuccess",
        "langMsgUpdateDownloadFileOnly",
        "langMsgUpdateDownloadFailed",
        "langMsgUpdateDownloadDenied"
    };

    // =========================================================================
    // STATE DATA MODELS (SERIALIZED TO GIVEAWAY_state_json)
    // =========================================================================
    public class MultirankEntry
    {
        public string Rank { get; set; }
        public int Points { get; set; }
    }

    private class GiveawayParticipant
    {
        public string UserKey { get; set; }
        public string UserId { get; set; }
        public string UserLogin { get; set; }
        public string DisplayName { get; set; }
        public string Platform { get; set; }
        public int Tickets { get; set; }
        public int PaidAmount { get; set; }
        public double Multiplier { get; set; }
        public double EffectiveWeight { get; set; }
        public bool IsSub { get; set; }
        public bool IsVip { get; set; }
        public bool IsFollower { get; set; }
        public string JoinedUtc { get; set; }
    }

    private class GiveawayWinner
    {
        public string UserKey { get; set; }
        public string UserId { get; set; }
        public string UserLogin { get; set; }
        public string DisplayName { get; set; }
        public int Tickets { get; set; }
        public double Multiplier { get; set; }
        public double EffectiveWeight { get; set; }
        public double ChancePct { get; set; }
        public bool IsSub { get; set; }
        public bool IsVip { get; set; }
        public bool Claimed { get; set; }
        public string DrawnUtc { get; set; }
    }

    private class GiveawayState
    {
        public string Status { get; set; } // IDLE, OPEN, CLOSED, DRAWING, PENDING_CLAIM, CLAIMED
        public string RoundId { get; set; }
        public string TemplateKey { get; set; }
        public string Prize { get; set; }
        public string JoinCommand { get; set; }
        public string ClaimCommand { get; set; }
        public bool RequireClaim { get; set; }
        public int ClaimTimeoutSec { get; set; }
        public bool? AutoDrawOnClose { get; set; }
        public bool? AutoRerollOnClaimTimeout { get; set; }
        public string WinnerActionName { get; set; }
        public string CurrencySystem { get; set; }
        public string CurrencyLabel { get; set; }
        public int TicketCost { get; set; }
        public int MinTickets { get; set; }
        public int MaxTickets { get; set; }
        public bool AllowTopUp { get; set; }
        public double SubMultiplier { get; set; }
        public double VipMultiplier { get; set; }
        public double FollowerMultiplier { get; set; }
        public string MultiplierMode { get; set; }
        public bool RequireFollower { get; set; }
        public int MinFollowMinutes { get; set; }
        public bool RequireSubscriber { get; set; }
        public bool RequireVip { get; set; }
        public string RankSystemName { get; set; }
        public string RequiredRank { get; set; }
        public string StartedUtc { get; set; }
        public string EndUtc { get; set; }
        public string ClaimDeadlineUtc { get; set; }
        public string OverlayHideUtc { get; set; }
        public List<GiveawayParticipant> Participants { get; set; }
        public List<string> DrawnUserKeys { get; set; }
        public List<int> SentReminders { get; set; }
        public GiveawayWinner CurrentWinner { get; set; }

        public GiveawayState()
        {
            Status = "IDLE";
            Participants = new List<GiveawayParticipant>();
            DrawnUserKeys = new List<string>();
            SentReminders = new List<int>();
        }
    }

    // =========================================================================
    // 00 - CORE ENTRY POINTS & SETTINGS SYNC
    // =========================================================================
    public bool Execute()
    {
        return InitGiveaway();
    }

    public bool InitGiveaway()
    {
        bool ownedScope = BeginArgsScope(out Dictionary<string, object> prevArgs);
        try
        {
            EnsurePluginDirectoryAndReadmeLink();
            PluginSettings settings = LoadSettings();
            string lang = GetLanguage();
            SyncSettingsFromArgs(lang);
            SetVar(VarScriptVersion, ScriptVersion);
            SyncDecksOnInit();
            CPH.LogInfo($"{LogTag} Initialized v{ScriptVersion} (Language: {lang}, Channel: {settings.UpdateChannel}).");
            TryRunScheduledUpdateCheck(lang);
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in InitGiveaway: {SanitizeLogText(ex.Message)}");
        }
        finally
        {
            if (ownedScope) EndArgsScope(prevArgs);
        }
        return true;
    }

    private void DebugLog(string message)
    {
        try
        {
            bool debug = HasSettingsFile()
                ? LoadSettings().DebugMode
                : ParseBoolLoose(GetGlobalStringRaw(VarDebugMode), false);
            if (debug && !string.IsNullOrEmpty(message))
                CPH.LogInfo($"{LogTag} [DEBUG] {SanitizeLogText(message)}");
        }
        catch { }
    }

    // =========================================================================
    // 01 - CENTRAL CONTROL ROUTER (!giveaway <subcommand>)
    // =========================================================================
    public bool HandleGiveawayCommand()
    {
        bool ownedScope = BeginArgsScope(out Dictionary<string, object> prevArgs);
        try
        {
            string lang = GetLanguage();
            SyncSettingsFromArgs(lang);

            string rawInput = ResolveCommandInput();
            string[] tokens = rawInput.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            DebugLog($"v{ScriptVersion} HandleGiveawayCommand: resolved='{SanitizeLogText(rawInput)}' (tokens={tokens.Length}, argsCount={(_threadArgs != null ? _threadArgs.Count : -1)})");
            if (tokens.Length == 0)
            {
                return ShowGiveawayStatus(lang);
            }

            string sub = StripInvisibleChatChars(tokens[0], true).ToLowerInvariant();
            string rest = tokens.Length > 1 ? rawInput.Substring(tokens[0].Length).Trim() : "";

            switch (sub)
            {
                case "status":
                case "info":
                    return ShowGiveawayStatus(lang);

                case "create":
                    return OpenGiveawayInternal(lang, rest);

                case "start":
                    return StartGiveawayInternal(lang, rest, false);

                case "templates":
                case "presets":
                case "vorlagen":
                case "list":
                    return ShowTemplatesListInternal(lang);

                case "close":
                case "stop":
                    return CloseGiveawayInternal(lang, false);

                case "draw":
                case "roll":
                    return DrawWinnerInternal(lang, false, false);

                case "reroll":
                case "redraw":
                    return DrawWinnerInternal(lang, true, false);

                case "cancel":
                case "abort":
                    return CancelGiveawayInternal(lang);

                case "reset":
                case "clear":
                    return ResetGiveawayInternal(lang);

                case "exclude":
                case "ban":
                    return ModifyRuntimeExclusion(lang, rest, true);

                case "unexclude":
                case "unban":
                    return ModifyRuntimeExclusion(lang, rest, false);

                case "show":
                    return SetOverlayVisibilityAdmin(lang, true);

                case "hide":
                    return SetOverlayVisibilityAdmin(lang, false);

                case "toggle":
                    return ToggleOverlayVisibilityInternal(lang);

                case "update":
                    {
                        if (!HasBroadcasterPermission(out string uUpd))
                        {
                            SafeSendMessage(Msg("langMsgUpdateDenied", lang).Replace("%user%", SanitizeUserName(uUpd)));
                            return true;
                        }
                        if (IsManualUpdateRateLimited())
                        {
                            CPH.LogInfo($"{LogTag} Manual update check throttled (cooldown active).");
                            return true;
                        }
                        ParseUpdateDownloadFlags(rest, out bool _, out bool _, out string chOv);
                        SetVar(VarLastManualUpdateIso, GetUtcNow().ToString("o", CultureInfo.InvariantCulture));
                        RunUpdateCheck(lang, true, chOv);
                        return true;
                    }

                case "getupdate":
                case "downloadupdate":
                    {
                        ParseUpdateDownloadFlags(rest, out bool forceDl, out bool fullDl, out string chOv);
                        bool allowDowngrade = string.Equals(chOv, "stable", StringComparison.OrdinalIgnoreCase);
                        HandleGetUpdateCommand(lang, forceDl, fullDl, chOv, allowDowngrade);
                        return true;
                    }

                default:
                    CPH.LogWarn($"{LogTag} Unknown !giveaway subcommand '{SanitizeLogText(sub)}' (rawInput='{SanitizeLogText(GetArgString("rawInput"))}', input0='{SanitizeLogText(GetArgString("input0"))}', message='{SanitizeLogText(GetArgString("message"))}', command='{SanitizeLogText(GetArgString("command"))}'). Showing status.");
                    return ShowGiveawayStatus(lang);
            }
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in HandleGiveawayCommand: {SanitizeLogText(ex.Message)}");
            return true;
        }
        finally
        {
            if (ownedScope) EndArgsScope(prevArgs);
        }
    }

    // =========================================================================
    // 02 - GIVEAWAY LIFECYCLE (OPEN, CLOSE, DRAW, REROLL, CLAIM, CANCEL, RESET)
    // =========================================================================
    public bool OpenGiveaway()
    {
        bool ownedScope = BeginArgsScope(out Dictionary<string, object> prevArgs);
        try
        {
            string lang = GetLanguage();
            SyncSettingsFromArgs(lang);
            return OpenGiveawayInternal(lang, ResolveCommandInput());
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in OpenGiveaway: {SanitizeLogText(ex.Message)}");
            return true;
        }
        finally
        {
            if (ownedScope) EndArgsScope(prevArgs);
        }
    }

    private struct CreateArgToken
    {
        public string Value;
        public bool IsQuoted;
    }

    private List<CreateArgToken> TokenizeCreateArgs(string input)
    {
        var result = new List<CreateArgToken>();
        if (string.IsNullOrWhiteSpace(input)) return result;

        int i = 0;
        int len = input.Length;
        while (i < len)
        {
            while (i < len && char.IsWhiteSpace(input[i])) i++;
            if (i >= len) break;

            char c = input[i];
            if (c == '"' || c == '\'' || c == '\u201E' || c == '\u201C')
            {
                char closeChar = c == '\u201E' ? '\u201C' : (c == '\u201C' ? '\u201D' : c);
                int closeIdx = input.IndexOf(closeChar, i + 1);
                if (closeIdx > i)
                {
                    string val = input.Substring(i + 1, closeIdx - i - 1).Trim();
                    result.Add(new CreateArgToken { Value = val, IsQuoted = true });
                    i = closeIdx + 1;
                    continue;
                }
                else
                {
                    string val = StripSurroundingQuotes(input.Substring(i).Trim());
                    if (!string.IsNullOrEmpty(val))
                        result.Add(new CreateArgToken { Value = val, IsQuoted = true });
                    break;
                }
            }

            int start = i;
            while (i < len && !char.IsWhiteSpace(input[i])) i++;
            string tok = input.Substring(start, i - start).Trim();
            if (!string.IsNullOrEmpty(tok))
                result.Add(new CreateArgToken { Value = tok, IsQuoted = false });
        }

        return result;
    }

    private bool OpenGiveawayInternal(string lang, string inputArgs)
    {
        if (!HasAdminPermission(out string callerName))
        {
            SafeSendMessage(Msg("langMsgPermissionDenied", lang).Replace("%user%", SanitizeUserName(callerName)));
            return true;
        }

        TryRunScheduledUpdateCheck(lang);

        int durationMin = GetConfigInt("giveawayDefaultDurationMin", VarDefaultDurationMin, 5, 0, 1440);
        string prize = GetConfigString("giveawayDefaultPrize", VarDefaultPrize, "Mystery Prize");
        string currencySystem = NormalizeCurrencySystem(GetConfigString("giveawayCurrencySystem", VarCurrencySystem, "uservar"));
        int ticketCost = GetConfigInt("giveawayTicketCost", VarTicketCost, 100, 0, 10000000);
        if (currencySystem == "none") ticketCost = 0;

        // Global by default; rank gating is enabled only when ranksystem + rank are passed to !giveaway create
        string rankSystemName = "";
        string requiredRank = "";

        // Unified syntax:
        //   !giveaway create
        //   !giveaway create <dauer> [kosten] [ranksystem] [rank]
        //   !giveaway create "Titel" [dauer] [kosten] [ranksystem] [rank]
        List<CreateArgToken> argTokens = TokenizeCreateArgs(inputArgs);
        if (argTokens.Count > 0)
        {
            int idx = 0;
            bool firstIsDuration = !argTokens[0].IsQuoted &&
                int.TryParse(argTokens[0].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int directDur) &&
                directDur >= 0 && directDur <= 1440;

            if (!firstIsDuration)
            {
                if (!string.IsNullOrWhiteSpace(argTokens[0].Value))
                    prize = argTokens[0].Value;
                idx = 1;
            }

            if (idx < argTokens.Count &&
                !argTokens[idx].IsQuoted &&
                int.TryParse(argTokens[idx].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedMin) &&
                parsedMin >= 0 && parsedMin <= 1440)
            {
                durationMin = parsedMin;
                idx++;
            }

            if (idx < argTokens.Count &&
                !argTokens[idx].IsQuoted &&
                int.TryParse(argTokens[idx].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedCost) &&
                parsedCost >= 0 && parsedCost <= 10000000)
            {
                ticketCost = currencySystem == "none" ? 0 : parsedCost;
                idx++;
            }

            if (idx < argTokens.Count)
            {
                rankSystemName = (argTokens[idx].Value ?? "").Trim();
                idx++;
            }

            if (idx < argTokens.Count)
            {
                if (idx == argTokens.Count - 1)
                {
                    requiredRank = (argTokens[idx].Value ?? "").Trim();
                }
                else
                {
                    var sbRank = new StringBuilder();
                    for (int r = idx; r < argTokens.Count; r++)
                    {
                        if (r > idx) sbRank.Append(' ');
                        sbRank.Append(argTokens[r].Value);
                    }
                    requiredRank = sbRank.ToString().Trim();
                }
            }
            else if (!string.IsNullOrEmpty(rankSystemName))
            {
                requiredRank = (GetConfigString("giveawayRequiredRank", VarRequiredRank, "") ?? "").Trim();
            }
        }

        prize = SanitizePrize(prize);

        int minTickets = GetConfigInt("giveawayMinTicketsPerUser", VarMinTicketsPerUser, 1, 1, 1000);
        int maxTickets = GetConfigInt("giveawayMaxTicketsPerUser", VarMaxTicketsPerUser, 10, minTickets, 10000);
        bool allowTopUp = IsConfigBoolTrue("giveawayAllowTopUp", VarAllowTopUp, true);

        double subMult = GetConfigDouble("giveawaySubMultiplier", VarSubMultiplier, 2.0, 1.0, 100.0);
        double vipMult = GetConfigDouble("giveawayVipMultiplier", VarVipMultiplier, 1.5, 1.0, 100.0);
        double folMult = GetConfigDouble("giveawayFollowerMultiplier", VarFollowerMultiplier, 1.0, 1.0, 100.0);
        string multMode = NormalizeMultiplierMode(GetConfigString("giveawayMultiplierMode", VarMultiplierMode, "highest"));

        bool reqFollower = IsConfigBoolTrue("giveawayRequireFollower", VarRequireFollower, false);
        int minFollowDays = GetConfigInt("giveawayMinFollowDays", VarMinFollowDays, 0, 0, 10000);
        int minFollowMinutes = GetConfigInt("giveawayMinFollowMinutes", VarMinFollowMinutes, 0, 0, 10000000);
        int totalMinFollowMinutes = (minFollowDays * 1440) + minFollowMinutes;
        if (totalMinFollowMinutes > 0) reqFollower = true;

        bool reqSub = IsConfigBoolTrue("giveawayRequireSubscriber", VarRequireSubscriber, false);
        bool reqVip = IsConfigBoolTrue("giveawayRequireVip", VarRequireVip, false);

        bool reqClaim = IsConfigBoolTrue("giveawayRequireClaim", VarRequireClaim, true);
        string claimCmd = NormalizeCommandToken(GetConfigString("giveawayClaimCommand", VarClaimCommand, "!claim"), "!claim");
        int claimTimeout = GetConfigInt("giveawayClaimTimeoutSec", VarClaimTimeoutSec, 60, 10, 600);
        string joinCmd = NormalizeCommandToken(GetConfigString("giveawayJoinCommand", VarJoinCommand, "!join"), "!join");
        string currencyLabel = SanitizeLabel(GetConfigString("giveawayCurrencyLabel", VarCurrencyLabel, "Rubine"), "Points");

        return OpenGiveawayWithResolvedConfig(
            lang, "", prize, durationMin, currencySystem, currencyLabel, ticketCost,
            minTickets, maxTickets, allowTopUp, subMult, vipMult, folMult, multMode,
            reqFollower, totalMinFollowMinutes, reqSub, reqVip, rankSystemName, requiredRank,
            reqClaim, claimCmd, claimTimeout, joinCmd, null, null, null);
    }

    public bool StartGiveaway()
    {
        bool ownedScope = BeginArgsScope(out Dictionary<string, object> prevArgs);
        try
        {
            string lang = GetLanguage();
            SyncSettingsFromArgs(lang);
            string tplArg = GetArgString("giveawayTemplate");
            string prizeOverride = GetArgString("giveawayPrize").Trim();
            string input = !string.IsNullOrWhiteSpace(tplArg) ? tplArg.Trim() : ResolveCommandInput();
            return StartGiveawayInternal(lang, input, false, string.IsNullOrEmpty(prizeOverride) ? null : prizeOverride);
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in StartGiveaway: {SanitizeLogText(ex.Message)}");
            return true;
        }
        finally
        {
            if (ownedScope) EndArgsScope(prevArgs);
        }
    }

    private bool StartGiveawayInternal(string lang, string inputArgs, bool skipPermissionCheck, string explicitPrizeOverride = null)
    {
        if (!skipPermissionCheck && !HasAdminPermission(out string callerName))
        {
            SafeSendMessage(Msg("langMsgPermissionDenied", lang).Replace("%user%", SanitizeUserName(callerName)));
            return true;
        }

        PluginSettings settings = LoadSettings();
        List<CreateArgToken> argTokens = TokenizeCreateArgs(inputArgs);

        if (argTokens.Count == 0)
        {
            GiveawayTemplate defaultTpl = FindTemplateByKey(settings, settings.DefaultTemplateKey);
            if (defaultTpl != null)
            {
                return OpenGiveawayFromTemplate(lang, settings, defaultTpl, explicitPrizeOverride, null, null);
            }
            // No default template configured -> start with global defaults (respecting explicit prize override if provided)
            string fallbackArgs = !string.IsNullOrWhiteSpace(explicitPrizeOverride)
                ? "\"" + explicitPrizeOverride.Replace("\"", "'") + "\""
                : "";
            return OpenGiveawayInternal(lang, fallbackArgs);
        }

        string requestedKey = StripInvisibleChatChars(argTokens[0].Value, true).Trim();
        GiveawayTemplate tpl = FindTemplateByKey(settings, requestedKey);
        if (tpl == null)
        {
            if (settings.Templates == null || settings.Templates.Count == 0)
            {
                SafeSendMessage(Msg("langMsgNoTemplates", lang));
            }
            else
            {
                string availableList = FormatTemplateSummaryList(settings);
                SafeSendMessage(Msg("langMsgTemplateNotFound", lang)
                    .Replace("%template%", SanitizePrize(requestedKey))
                    .Replace("%templates%", availableList));
            }
            return true;
        }

        // Optional inline overrides after template key:
        //   !giveaway start <key> [dauer] [kosten]
        //   !giveaway start <key> "Titel" [dauer] [kosten]
        string overridePrize = !string.IsNullOrWhiteSpace(explicitPrizeOverride) ? explicitPrizeOverride : null;
        int? overrideDuration = null;
        int? overrideCost = null;

        if (argTokens.Count > 1)
        {
            int idx = 1;
            bool nextIsDuration = !argTokens[idx].IsQuoted &&
                int.TryParse(argTokens[idx].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int directDur) &&
                directDur >= 0 && directDur <= 1440;

            if (!nextIsDuration)
            {
                if (!string.IsNullOrWhiteSpace(argTokens[idx].Value))
                    overridePrize = argTokens[idx].Value;
                idx++;
            }

            if (idx < argTokens.Count &&
                !argTokens[idx].IsQuoted &&
                int.TryParse(argTokens[idx].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedMin) &&
                parsedMin >= 0 && parsedMin <= 1440)
            {
                overrideDuration = parsedMin;
                idx++;
            }

            if (idx < argTokens.Count &&
                !argTokens[idx].IsQuoted &&
                int.TryParse(argTokens[idx].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedCost) &&
                parsedCost >= 0 && parsedCost <= 10000000)
            {
                overrideCost = parsedCost;
            }
        }

        return OpenGiveawayFromTemplate(lang, settings, tpl, overridePrize, overrideDuration, overrideCost);
    }

    private bool ShowTemplatesListInternal(string lang)
    {
        if (!HasAdminPermission(out string callerName))
        {
            SafeSendMessage(Msg("langMsgPermissionDenied", lang).Replace("%user%", SanitizeUserName(callerName)));
            return true;
        }

        PluginSettings settings = LoadSettings();
        if (settings.Templates == null || settings.Templates.Count == 0)
        {
            SafeSendMessage(Msg("langMsgNoTemplates", lang));
            return true;
        }

        SafeSendMessage(Msg("langMsgTemplateList", lang)
            .Replace("%templates%", FormatTemplateSummaryList(settings)));
        return true;
    }

    private string FormatTemplateSummaryList(PluginSettings settings)
    {
        if (settings == null || settings.Templates == null || settings.Templates.Count == 0)
            return "-";

        var parts = new List<string>();
        string defKey = settings.DefaultTemplateKey ?? "";
        for (int i = 0; i < settings.Templates.Count; i++)
        {
            GiveawayTemplate t = settings.Templates[i];
            if (t == null || string.IsNullOrEmpty(t.Key)) continue;
            bool isDef = !string.IsNullOrEmpty(defKey) && string.Equals(t.Key, defKey, StringComparison.OrdinalIgnoreCase);
            parts.Add(isDef ? (t.Key + " [Default]") : t.Key);
        }
        return parts.Count > 0 ? string.Join(", ", parts) : "-";
    }

    private bool OpenGiveawayFromTemplate(
        string lang,
        PluginSettings settings,
        GiveawayTemplate tpl,
        string overridePrize,
        int? overrideDuration,
        int? overrideCost)
    {
        TryRunScheduledUpdateCheck(lang);

        string prize = SanitizePrize(!string.IsNullOrWhiteSpace(overridePrize) ? overridePrize : tpl.Prize);
        int durationMin = ClampInt(overrideDuration.HasValue ? overrideDuration.Value : tpl.DurationMin, 0, 1440);

        string globalCurrency = NormalizeCurrencySystem(GetConfigString("giveawayCurrencySystem", VarCurrencySystem, settings != null ? settings.CurrencySystem : "uservar"));
        string currencySystem = string.IsNullOrWhiteSpace(tpl.CurrencySystem)
            ? globalCurrency
            : NormalizeCurrencySystem(tpl.CurrencySystem);

        int rawCost = overrideCost.HasValue ? overrideCost.Value : tpl.TicketCost;
        int ticketCost = currencySystem == "none" ? 0 : ClampInt(rawCost, 0, 10000000);

        int minTickets = ClampInt(tpl.MinTicketsPerUser, 1, 1000);
        int maxTickets = ClampInt(tpl.MaxTicketsPerUser, minTickets, 10000);
        bool allowTopUp = tpl.AllowTopUp;

        double subMult = ClampDouble(tpl.SubMultiplier, 1.0, 100.0);
        double vipMult = ClampDouble(tpl.VipMultiplier, 1.0, 100.0);
        double folMult = ClampDouble(tpl.FollowerMultiplier, 1.0, 100.0);
        string multMode = NormalizeMultiplierMode(tpl.MultiplierMode);

        int minFollowDays = ClampInt(tpl.MinFollowDays, 0, 10000);
        int minFollowMinutes = ClampInt(tpl.MinFollowMinutes, 0, 10000000);
        int totalMinFollowMinutes = (minFollowDays * 1440) + minFollowMinutes;
        bool reqFollower = tpl.RequireFollower || totalMinFollowMinutes > 0;

        bool reqSub = tpl.RequireSubscriber;
        bool reqVip = tpl.RequireVip;
        string rankSystemName = StripControlChars(tpl.RankSystemName ?? "").Trim();
        string requiredRank = StripControlChars(tpl.RequiredRank ?? "").Trim();

        bool reqClaim = tpl.RequireClaim;
        int claimTimeout = ClampInt(tpl.ClaimTimeoutSec, 10, 600);

        string globalJoin = NormalizeCommandToken(GetConfigString("giveawayJoinCommand", VarJoinCommand, settings != null ? settings.JoinCommand : "!join"), "!join");
        string globalClaim = NormalizeCommandToken(GetConfigString("giveawayClaimCommand", VarClaimCommand, settings != null ? settings.ClaimCommand : "!claim"), "!claim");
        string joinCmd = string.IsNullOrWhiteSpace(tpl.JoinCommand)
            ? globalJoin
            : NormalizeCommandToken(tpl.JoinCommand, globalJoin);
        string claimCmd = string.IsNullOrWhiteSpace(tpl.ClaimCommand)
            ? globalClaim
            : NormalizeCommandToken(tpl.ClaimCommand, globalClaim);

        string currencyLabel = SanitizeLabel(GetConfigString("giveawayCurrencyLabel", VarCurrencyLabel, settings != null ? settings.CurrencyLabel : "Rubine"), "Points");
        string winnerAction = StripControlChars(tpl.WinnerActionName ?? "").Trim();

        return OpenGiveawayWithResolvedConfig(
            lang, tpl.Key ?? "", prize, durationMin, currencySystem, currencyLabel, ticketCost,
            minTickets, maxTickets, allowTopUp, subMult, vipMult, folMult, multMode,
            reqFollower, totalMinFollowMinutes, reqSub, reqVip, rankSystemName, requiredRank,
            reqClaim, claimCmd, claimTimeout, joinCmd, tpl.AutoDrawOnClose, tpl.AutoRerollOnClaimTimeout, winnerAction);
    }

    private bool OpenGiveawayWithResolvedConfig(
        string lang,
        string activeTemplateKey,
        string prize,
        int durationMin,
        string currencySystem,
        string currencyLabel,
        int ticketCost,
        int minTickets,
        int maxTickets,
        bool allowTopUp,
        double subMult,
        double vipMult,
        double folMult,
        string multMode,
        bool reqFollower,
        int totalMinFollowMinutes,
        bool reqSub,
        bool reqVip,
        string rankSystemName,
        string requiredRank,
        bool reqClaim,
        string claimCmd,
        int claimTimeout,
        string joinCmd,
        bool? autoDrawOnClose,
        bool? autoRerollOnClaimTimeout,
        string winnerActionName)
    {
        GiveawayState state;
        DateTime nowUtc = GetUtcNow();
        lock (StateLock)
        {
            GiveawayState existing = LoadStateUnsafe();
            if (existing.Status == "OPEN" || existing.Status == "DRAWING" || existing.Status == "PENDING_CLAIM")
            {
                SafeSendMessage(Msg("langMsgAlreadyOpen", lang).Replace("%prize%", existing.Prize ?? ""));
                return true;
            }

            state = new GiveawayState
            {
                Status = "OPEN",
                RoundId = Guid.NewGuid().ToString("N").Substring(0, 12),
                TemplateKey = activeTemplateKey ?? "",
                Prize = prize,
                JoinCommand = joinCmd,
                ClaimCommand = claimCmd,
                RequireClaim = reqClaim,
                ClaimTimeoutSec = claimTimeout,
                AutoDrawOnClose = autoDrawOnClose,
                AutoRerollOnClaimTimeout = autoRerollOnClaimTimeout,
                WinnerActionName = winnerActionName,
                CurrencySystem = currencySystem,
                CurrencyLabel = currencyLabel,
                TicketCost = ticketCost,
                MinTickets = minTickets,
                MaxTickets = maxTickets,
                AllowTopUp = allowTopUp,
                SubMultiplier = subMult,
                VipMultiplier = vipMult,
                FollowerMultiplier = folMult,
                MultiplierMode = multMode,
                RequireFollower = reqFollower,
                MinFollowMinutes = totalMinFollowMinutes,
                RequireSubscriber = reqSub,
                RequireVip = reqVip,
                RankSystemName = rankSystemName,
                RequiredRank = requiredRank,
                StartedUtc = nowUtc.ToString("o", CultureInfo.InvariantCulture),
                EndUtc = durationMin > 0 ? nowUtc.AddMinutes(durationMin).ToString("o", CultureInfo.InvariantCulture) : "",
                ClaimDeadlineUtc = ""
            };

            SaveStateUnsafe(state);
        }

        if (durationMin > 0)
            SetTickTimerEnabled(true);
        else
            SetTickTimerEnabled(false);

        if (IsConfigBoolTrue("giveawayOverlayAutoShow", VarOverlayAutoShow, true))
        {
            SetOverlayVisibleAndSync(true);
        }
        else
        {
            SyncDeckOverlayButtons(CPH.GetGlobalVar<bool>(VarOverlayVisible, true));
        }

        BroadcastStateEvent("GIVEAWAY_STATE", state, lang);

        string msgKey = state.TicketCost > 0 ? "langMsgOpened" : "langMsgOpenedFree";
        string timeText = durationMin > 0 ? FormatDurationShort(durationMin * 60) : "∞";
        SafeSendMessage(Msg(msgKey, lang)
            .Replace("%prize%", state.Prize)
            .Replace("%command%", state.JoinCommand)
            .Replace("%cost%", state.TicketCost.ToString(CultureInfo.InvariantCulture))
            .Replace("%currency%", state.CurrencyLabel)
            .Replace("%maxTickets%", state.MaxTickets.ToString(CultureInfo.InvariantCulture))
            .Replace("%duration%", timeText));

        return true;
    }

    public bool JoinGiveaway()
    {
        bool ownedScope = BeginArgsScope(out Dictionary<string, object> prevArgs);
        try
        {
            string lang = GetStoredLanguageFast();

            // Shared chat protection: never allow guest channel viewers into our giveaway
            if (IsArgTrue("isFromSharedChatGuest"))
                return true;

            string userId = GetArgString("userId");
            string userLogin = GetArgString("userName");
            string displayName = GetArgString("user");
            if (string.IsNullOrEmpty(displayName)) displayName = !string.IsNullOrEmpty(userLogin) ? userLogin : "Viewer";
            if (string.IsNullOrEmpty(userLogin)) userLogin = displayName.ToLowerInvariant();
            string safeDisplay = SanitizeUserName(displayName);
            string platform = DetectPlatform();
            string userKey = BuildUserKey(platform, userId, userLogin);
            string commandUsed = GetArgString("command");
            DebugLog($"JoinGiveaway: user='{displayName}' ({userKey}), cmd='{commandUsed}'");

            // 1. Check giveaway state & deadline
            GiveawayState snapshot;
            int existingTickets = 0;
            lock (StateLock)
            {
                snapshot = LoadStateUnsafe();
                if (snapshot.Status != "OPEN")
                {
                    DebugLog($"JoinGiveaway rejected for '{displayName}': status='{snapshot.Status}' (not OPEN).");
                    SafeSendMessage(Msg("langMsgNotOpen", lang).Replace("%user%", safeDisplay));
                    return true;
                }

                // Validate configured join command when a command token was provided
                if (!string.IsNullOrEmpty(commandUsed))
                {
                    string expectedJoin = NormalizeCommandToken(snapshot.JoinCommand, "!join");
                    string usedJoin = commandUsed.Trim();
                    bool matchesJoin = string.Equals(usedJoin, expectedJoin, StringComparison.OrdinalIgnoreCase)
                        || (string.Equals(expectedJoin, "!join", StringComparison.OrdinalIgnoreCase)
                            && string.Equals(usedJoin, "!enter", StringComparison.OrdinalIgnoreCase));
                    if (!matchesJoin)
                        return true;
                }

                if (TryParseIsoUtc(snapshot.EndUtc, out DateTime endUtc) && GetUtcNow() >= endUtc)
                {
                    SafeSendMessage(Msg("langMsgNotOpen", lang).Replace("%user%", safeDisplay));
                    return true;
                }

                GiveawayParticipant existing = FindParticipant(snapshot, userKey);
                if (existing != null) existingTickets = existing.Tickets;
            }

            // 2. Exclusions (Broadcaster, Groups like "Bots", configured/runtime user list)
            if (IsUserExcluded(userId, userLogin, displayName, platform))
            {
                CPH.LogInfo($"{LogTag} Excluded user '{SanitizeLogText(userLogin)}' blocked from joining.");
                SafeSendMessage(Msg("langMsgExcluded", lang).Replace("%user%", safeDisplay));
                return true;
            }

            // 3. Parse requested ticket count
            string rawInput = ResolveCommandInput();
            int requestedTickets = snapshot.MinTickets;
            if (!string.IsNullOrWhiteSpace(rawInput))
            {
                string firstToken = StripInvisibleChatChars(
                    rawInput.Trim().Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)[0], true);
                if (!int.TryParse(firstToken, NumberStyles.Integer, CultureInfo.InvariantCulture, out requestedTickets) || requestedTickets <= 0)
                {
                    SafeSendMessage(Msg("langMsgInvalidTicketCount", lang)
                        .Replace("%user%", safeDisplay)
                        .Replace("%min%", snapshot.MinTickets.ToString(CultureInfo.InvariantCulture))
                        .Replace("%max%", snapshot.MaxTickets.ToString(CultureInfo.InvariantCulture)));
                    return true;
                }
            }

            if (existingTickets > 0 && !snapshot.AllowTopUp)
            {
                SafeSendMessage(Msg("langMsgAlreadyEntered", lang)
                    .Replace("%user%", safeDisplay)
                    .Replace("%tickets%", existingTickets.ToString(CultureInfo.InvariantCulture)));
                return true;
            }

            int remainingAllowed = snapshot.MaxTickets - existingTickets;
            if (remainingAllowed <= 0)
            {
                SafeSendMessage(Msg("langMsgMaxTicketsReached", lang)
                    .Replace("%user%", safeDisplay)
                    .Replace("%maxTickets%", snapshot.MaxTickets.ToString(CultureInfo.InvariantCulture)));
                return true;
            }

            if (requestedTickets < snapshot.MinTickets && existingTickets == 0)
            {
                SafeSendMessage(Msg("langMsgInvalidTicketCount", lang)
                    .Replace("%user%", safeDisplay)
                    .Replace("%min%", snapshot.MinTickets.ToString(CultureInfo.InvariantCulture))
                    .Replace("%max%", snapshot.MaxTickets.ToString(CultureInfo.InvariantCulture)));
                return true;
            }

            if (requestedTickets > remainingAllowed)
            {
                SafeSendMessage(Msg("langMsgMaxTicketsReached", lang)
                    .Replace("%user%", safeDisplay)
                    .Replace("%maxTickets%", snapshot.MaxTickets.ToString(CultureInfo.InvariantCulture)));
                return true;
            }

            // 4. Eligibility criteria (Follower, Follow Age, Subscriber, VIP)
            bool isSub = ResolveUserIsSubscriber(userId, userLogin, platform);
            bool isVip = ResolveUserIsVip(userId, userLogin, platform);
            bool hasFollowInfo = TryResolveFollowInfo(out bool isFollower, out int followAgeMinutes);

            if (snapshot.RequireFollower || snapshot.MinFollowMinutes > 0)
            {
                if (!hasFollowInfo)
                {
                    CPH.LogWarn($"{LogTag} Follower/Follow-Age check enabled, but %isFollowing% argument is missing! Add Streamer.bot sub-action 'Twitch -> Followers -> Get Follow Age Info for Target' (Source: User) above 'Execute C# Method: JoinGiveaway'.");
                    SafeSendMessage(Msg("langMsgFollowInfoMissing", lang).Replace("%user%", safeDisplay));
                    return true;
                }
                if (!isFollower)
                {
                    SafeSendMessage(Msg("langMsgRequireFollower", lang).Replace("%user%", safeDisplay));
                    return true;
                }
                if (snapshot.MinFollowMinutes > 0 && followAgeMinutes < snapshot.MinFollowMinutes)
                {
                    SafeSendMessage(Msg("langMsgRequireFollowAge", lang)
                        .Replace("%user%", safeDisplay)
                        .Replace("%required%", FormatFollowRequirement(snapshot.MinFollowMinutes)));
                    return true;
                }
            }

            if (snapshot.RequireSubscriber && !isSub)
            {
                SafeSendMessage(Msg("langMsgRequireSub", lang).Replace("%user%", safeDisplay));
                return true;
            }

            if (snapshot.RequireVip && !isVip)
            {
                SafeSendMessage(Msg("langMsgRequireVip", lang).Replace("%user%", safeDisplay));
                return true;
            }

            if (!string.IsNullOrEmpty(snapshot.RankSystemName) && !string.IsNullOrEmpty(snapshot.RequiredRank))
            {
                bool rankEligible = EvaluateMultirankEligibility(
                    snapshot.RankSystemName,
                    snapshot.RequiredRank,
                    userLogin,
                    out string currentRank,
                    out int currentPoints,
                    out int requiredPoints,
                    out int pointsNeeded,
                    out bool systemFound);

                if (!systemFound)
                {
                    CPH.LogWarn($"{LogTag} Multirank system '{SanitizeLogText(snapshot.RankSystemName)}' is not initialized (GlobalVar missing or empty).");
                    SafeSendMessage(Msg("langMsgRankSystemNotFound", lang)
                        .Replace("%user%", safeDisplay)
                        .Replace("%system%", SanitizeUserName(snapshot.RankSystemName)));
                    return true;
                }

                if (!rankEligible)
                {
                    SafeSendMessage(Msg("langMsgRequireRank", lang)
                        .Replace("%user%", safeDisplay)
                        .Replace("%system%", SanitizeUserName(snapshot.RankSystemName))
                        .Replace("%rank%", SanitizeUserName(currentRank))
                        .Replace("%required%", SanitizeUserName(snapshot.RequiredRank))
                        .Replace("%points%", currentPoints.ToString(CultureInfo.InvariantCulture))
                        .Replace("%requiredPoints%", requiredPoints.ToString(CultureInfo.InvariantCulture))
                        .Replace("%needed%", pointsNeeded.ToString(CultureInfo.InvariantCulture)));
                    return true;
                }
            }

            // 5. Acquire per-user in-flight guard (prevents concurrent double-spend across HTTP calls)
            lock (StateLock)
            {
                if (InFlightPurchases.ContainsKey(userKey))
                    return true;
                InFlightPurchases[userKey] = true;
            }

            int totalCost = snapshot.TicketCost * requestedTickets;
            bool currencyDeducted = false;
            try
            {
                // 6. Currency check & deduction (HTTP runs strictly OUTSIDE StateLock!)
                if (totalCost > 0 && snapshot.CurrencySystem != "none")
                {
                    string errCode;
                    int currentBalance;
                    if (!TryDeductCurrency(snapshot.CurrencySystem, platform, userLogin, displayName, totalCost, out currentBalance, out errCode))
                    {
                        if (errCode == "INSUFFICIENT")
                        {
                            SafeSendMessage(Msg("langMsgInsufficientCurrency", lang)
                                .Replace("%user%", safeDisplay)
                                .Replace("%cost%", totalCost.ToString(CultureInfo.InvariantCulture))
                                .Replace("%balance%", currentBalance.ToString(CultureInfo.InvariantCulture))
                                .Replace("%currency%", snapshot.CurrencyLabel));
                        }
                        else
                        {
                            SafeSendMessage(Msg("langMsgCurrencyError", lang).Replace("%user%", safeDisplay));
                        }
                        return true;
                    }
                    currencyDeducted = true;
                }

                // 7. Commit participant entry atomically under StateLock
                GiveawayState committedState = null;
                GiveawayParticipant committedEntry = null;
                double totalWeight = 0.0;
                int totalTicketsAll = 0;
                bool needRefund = false;
                string rejectMsgKey = null;

                lock (StateLock)
                {
                    GiveawayState liveState = LoadStateUnsafe();
                    bool expiredNow = TryParseIsoUtc(liveState.EndUtc, out DateTime liveEndUtc) && GetUtcNow() >= liveEndUtc;
                    if (liveState.Status != "OPEN" || liveState.RoundId != snapshot.RoundId || expiredNow)
                    {
                        needRefund = currencyDeducted;
                        rejectMsgKey = "langMsgNotOpen";
                    }
                    else
                    {
                        GiveawayParticipant entry = FindParticipant(liveState, userKey);
                        int curTickets = entry != null ? entry.Tickets : 0;
                        if (curTickets + requestedTickets > liveState.MaxTickets || (curTickets > 0 && !liveState.AllowTopUp))
                        {
                            needRefund = currencyDeducted;
                            rejectMsgKey = curTickets > 0 && !liveState.AllowTopUp ? "langMsgAlreadyEntered" : "langMsgMaxTicketsReached";
                        }
                        else
                        {
                            double mult = ComputeRoleMultiplier(liveState, isSub, isVip, isFollower);
                            if (entry == null)
                            {
                                entry = new GiveawayParticipant
                                {
                                    UserKey = userKey,
                                    UserId = userId,
                                    UserLogin = userLogin,
                                    DisplayName = safeDisplay,
                                    Platform = platform,
                                    Tickets = requestedTickets,
                                    PaidAmount = totalCost,
                                    Multiplier = mult,
                                    EffectiveWeight = requestedTickets * mult,
                                    IsSub = isSub,
                                    IsVip = isVip,
                                    IsFollower = isFollower,
                                    JoinedUtc = GetUtcNow().ToString("o", CultureInfo.InvariantCulture)
                                };
                                liveState.Participants.Add(entry);
                            }
                            else
                            {
                                entry.DisplayName = safeDisplay;
                                entry.Tickets += requestedTickets;
                                entry.PaidAmount += totalCost;
                                entry.IsSub = entry.IsSub || isSub;
                                entry.IsVip = entry.IsVip || isVip;
                                entry.IsFollower = entry.IsFollower || isFollower;
                                entry.Multiplier = ComputeRoleMultiplier(liveState, entry.IsSub, entry.IsVip, entry.IsFollower);
                                entry.EffectiveWeight = entry.Tickets * entry.Multiplier;
                            }

                            SaveStateUnsafe(liveState);
                            committedState = liveState;
                            committedEntry = entry;
                            ComputePoolTotals(liveState, out totalTicketsAll, out totalWeight);
                        }
                    }
                }

                if (needRefund)
                {
                    TryRefundCurrency(snapshot.CurrencySystem, platform, userLogin, displayName, totalCost);
                }

                if (rejectMsgKey != null)
                {
                    SafeSendMessage(Msg(rejectMsgKey, lang)
                        .Replace("%user%", safeDisplay)
                        .Replace("%maxTickets%", snapshot.MaxTickets.ToString(CultureInfo.InvariantCulture)));
                    return true;
                }

                double chancePct = totalWeight > 0 ? Math.Round((committedEntry.EffectiveWeight / totalWeight) * 100.0, 1) : 100.0;
                BroadcastEntryEvent(committedState, committedEntry, requestedTickets, chancePct, totalTicketsAll, totalWeight, lang);

                if (IsConfigBoolTrue("giveawayAnnounceEntries", VarAnnounceEntries, true))
                {
                    string joinKey = totalCost > 0 ? "langMsgJoined" : "langMsgJoinedFree";
                    SafeSendMessage(Msg(joinKey, lang)
                        .Replace("%user%", safeDisplay)
                        .Replace("%added%", requestedTickets.ToString(CultureInfo.InvariantCulture))
                        .Replace("%tickets%", committedEntry.Tickets.ToString(CultureInfo.InvariantCulture))
                        .Replace("%cost%", totalCost.ToString(CultureInfo.InvariantCulture))
                        .Replace("%currency%", committedState.CurrencyLabel)
                        .Replace("%multiplier%", FormatMultiplier(committedEntry.Multiplier))
                        .Replace("%chance%", chancePct.ToString("0.0", CultureInfo.InvariantCulture)));
                }
            }
            finally
            {
                lock (StateLock)
                {
                    InFlightPurchases.Remove(userKey);
                }
            }
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in JoinGiveaway: {SanitizeLogText(ex.Message)}");
        }
        finally
        {
            if (ownedScope) EndArgsScope(prevArgs);
        }
        return true;
    }

    public bool CheckMyTickets()
    {
        bool ownedScope = BeginArgsScope(out Dictionary<string, object> prevArgs);
        try
        {
            string lang = GetStoredLanguageFast();
            if (IsArgTrue("isFromSharedChatGuest")) return true;

            string userId = GetArgString("userId");
            string userLogin = GetArgString("userName");
            string displayName = GetArgString("user");
            if (string.IsNullOrEmpty(displayName)) displayName = !string.IsNullOrEmpty(userLogin) ? userLogin : "Viewer";
            if (string.IsNullOrEmpty(userLogin)) userLogin = displayName.ToLowerInvariant();
            string safeDisplay = SanitizeUserName(displayName);
            string userKey = BuildUserKey(DetectPlatform(), userId, userLogin);

            GiveawayState state;
            GiveawayParticipant entry;
            int totalTickets;
            double totalWeight;
            lock (StateLock)
            {
                state = LoadStateUnsafe();
                if (state.Status == "IDLE")
                {
                    SafeSendMessage(Msg("langMsgNotActive", lang).Replace("%user%", safeDisplay));
                    return true;
                }
                entry = FindParticipant(state, userKey);
                ComputePoolTotals(state, out totalTickets, out totalWeight);
            }

            if (entry == null)
            {
                SafeSendMessage(Msg("langMsgNotEntered", lang)
                    .Replace("%user%", safeDisplay)
                    .Replace("%command%", state.JoinCommand));
                return true;
            }

            double chancePct = totalWeight > 0 ? Math.Round((entry.EffectiveWeight / totalWeight) * 100.0, 1) : 0.0;
            SafeSendMessage(Msg("langMsgMyTickets", lang)
                .Replace("%user%", safeDisplay)
                .Replace("%tickets%", entry.Tickets.ToString(CultureInfo.InvariantCulture))
                .Replace("%maxTickets%", state.MaxTickets.ToString(CultureInfo.InvariantCulture))
                .Replace("%multiplier%", FormatMultiplier(entry.Multiplier))
                .Replace("%chance%", chancePct.ToString("0.0", CultureInfo.InvariantCulture))
                .Replace("%totalParticipants%", state.Participants.Count.ToString(CultureInfo.InvariantCulture)));
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in CheckMyTickets: {SanitizeLogText(ex.Message)}");
        }
        finally
        {
            if (ownedScope) EndArgsScope(prevArgs);
        }
        return true;
    }

    public bool CheckGiveawayRank()
    {
        bool ownedScope = BeginArgsScope(out Dictionary<string, object> prevArgs);
        try
        {
            string lang = GetStoredLanguageFast();
            if (IsArgTrue("isFromSharedChatGuest")) return true;

            string targetArg = GetArgString("input0").Trim().TrimStart('@');
            string userLogin = GetArgString("userName");
            string displayName = GetArgString("user");
            if (string.IsNullOrEmpty(displayName)) displayName = !string.IsNullOrEmpty(userLogin) ? userLogin : "Viewer";
            if (string.IsNullOrEmpty(userLogin)) userLogin = displayName.ToLowerInvariant();

            string targetLogin = !string.IsNullOrEmpty(targetArg) ? targetArg.ToLowerInvariant() : userLogin;
            string targetDisplay = !string.IsNullOrEmpty(targetArg) ? targetArg : displayName;
            string safeTarget = SanitizeUserName(targetDisplay);

            string rankSystemName = "";
            string requiredRank = "";
            lock (StateLock)
            {
                GiveawayState state = LoadStateUnsafe();
                if (state != null && state.Status != "IDLE" && !string.IsNullOrEmpty(state.RankSystemName))
                {
                    rankSystemName = state.RankSystemName;
                    requiredRank = state.RequiredRank ?? "";
                }
            }

            if (string.IsNullOrEmpty(rankSystemName))
            {
                rankSystemName = (GetConfigString("giveawayRankSystemName", VarRankSystemName, "") ?? "").Trim();
                requiredRank = (GetConfigString("giveawayRequiredRank", VarRequiredRank, "") ?? "").Trim();
            }

            if (string.IsNullOrEmpty(rankSystemName))
            {
                SafeSendMessage(Msg("langMsgRankCheckDisabled", lang).Replace("%user%", safeTarget));
                return true;
            }

            bool eligible = EvaluateMultirankEligibility(
                rankSystemName,
                requiredRank,
                targetLogin,
                out string currentRank,
                out int currentPoints,
                out int requiredPoints,
                out int pointsNeeded,
                out bool systemFound);

            if (!systemFound)
            {
                SafeSendMessage(Msg("langMsgRankSystemNotFound", lang)
                    .Replace("%user%", safeTarget)
                    .Replace("%system%", SanitizeUserName(rankSystemName)));
                return true;
            }

            string templateKey = eligible ? "langMsgRankCheckEligible" : "langMsgRankCheckNotEligible";
            SafeSendMessage(Msg(templateKey, lang)
                .Replace("%user%", safeTarget)
                .Replace("%system%", SanitizeUserName(rankSystemName))
                .Replace("%rank%", SanitizeUserName(currentRank))
                .Replace("%required%", SanitizeUserName(requiredRank))
                .Replace("%points%", currentPoints.ToString(CultureInfo.InvariantCulture))
                .Replace("%requiredPoints%", requiredPoints.ToString(CultureInfo.InvariantCulture))
                .Replace("%needed%", pointsNeeded.ToString(CultureInfo.InvariantCulture)));
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in CheckGiveawayRank: {SanitizeLogText(ex.Message)}");
        }
        finally
        {
            if (ownedScope) EndArgsScope(prevArgs);
        }
        return true;
    }

    private bool EvaluateMultirankEligibility(
        string rankSystemName,
        string requiredRank,
        string userLogin,
        out string currentRank,
        out int currentPoints,
        out int requiredPoints,
        out int pointsNeeded,
        out bool systemFound)
    {
        currentRank = "-";
        currentPoints = 0;
        requiredPoints = 0;
        pointsNeeded = 0;
        systemFound = false;

        if (string.IsNullOrEmpty(rankSystemName))
            return true;

        string json = "";
        try
        {
            json = CPH.GetGlobalVar<string>(rankSystemName, true) ?? "";
        }
        catch
        {
            json = "";
        }

        if (string.IsNullOrWhiteSpace(json))
            return false;

        List<MultirankEntry> ranks = null;
        try
        {
            ranks = JsonConvert.DeserializeObject<List<MultirankEntry>>(json);
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Failed to parse Multirank system '{SanitizeLogText(rankSystemName)}': {SanitizeLogText(ex.Message)}");
            return false;
        }

        if (ranks == null || ranks.Count == 0)
            return false;

        systemFound = true;
        ranks.Sort((a, b) =>
        {
            if (a == null && b == null) return 0;
            if (a == null) return 1;
            if (b == null) return -1;
            return b.Points.CompareTo(a.Points);
        });

        string pointsVarName = "watchtimePoints_" + rankSystemName;
        try
        {
            currentPoints = CPH.GetTwitchUserVar<int>(userLogin, pointsVarName, true);
        }
        catch
        {
            currentPoints = 0;
        }

        currentRank = ranks[ranks.Count - 1] != null && !string.IsNullOrEmpty(ranks[ranks.Count - 1].Rank)
            ? ranks[ranks.Count - 1].Rank
            : "-";
        for (int i = 0; i < ranks.Count; i++)
        {
            if (ranks[i] != null && currentPoints >= ranks[i].Points)
            {
                currentRank = ranks[i].Rank ?? "-";
                break;
            }
        }

        if (string.IsNullOrWhiteSpace(requiredRank))
            return true;

        string trimmedRequired = requiredRank.Trim();
        MultirankEntry reqEntry = null;
        for (int i = 0; i < ranks.Count; i++)
        {
            if (ranks[i] != null && !string.IsNullOrEmpty(ranks[i].Rank) &&
                string.Equals(ranks[i].Rank.Trim(), trimmedRequired, StringComparison.OrdinalIgnoreCase))
            {
                reqEntry = ranks[i];
                break;
            }
        }

        if (reqEntry != null)
        {
            requiredPoints = reqEntry.Points;
            pointsNeeded = Math.Max(0, requiredPoints - currentPoints);
            return currentPoints >= requiredPoints;
        }

        CPH.LogWarn($"{LogTag} Required rank '{SanitizeLogText(trimmedRequired)}' was not found in Multirank system '{SanitizeLogText(rankSystemName)}'. Falling back to exact rank name comparison.");
        return string.Equals(currentRank.Trim(), trimmedRequired, StringComparison.OrdinalIgnoreCase);
    }

    public bool CloseGiveaway()
    {
        bool ownedScope = BeginArgsScope(out Dictionary<string, object> prevArgs);
        try
        {
            string lang = GetLanguage();
            SyncSettingsFromArgs(lang);
            return CloseGiveawayInternal(lang, false);
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in CloseGiveaway: {SanitizeLogText(ex.Message)}");
            return true;
        }
        finally
        {
            if (ownedScope) EndArgsScope(prevArgs);
        }
    }

    private bool CloseGiveawayInternal(string lang, bool triggeredByTimer)
    {
        if (!triggeredByTimer && !HasAdminPermission(out string callerName))
        {
            SafeSendMessage(Msg("langMsgPermissionDenied", lang).Replace("%user%", SanitizeUserName(callerName)));
            return true;
        }

        bool defaultAutoDraw = IsConfigBoolTrue("giveawayAutoDrawOnClose", VarAutoDrawOnClose, true);
        int autoHideSec = GetConfigInt("giveawayOverlayAutoHideSec", VarOverlayAutoHideSec, 30, 0, 3600);
        GiveawayState state;
        bool autoDraw = defaultAutoDraw;
        int totalTickets;
        double totalWeight;
        lock (StateLock)
        {
            state = LoadStateUnsafe();
            if (state.Status != "OPEN")
            {
                if (!triggeredByTimer)
                    SafeSendMessage(Msg("langMsgNotOpen", lang).Replace("%user%", ""));
                return true;
            }

            if (state.AutoDrawOnClose.HasValue)
                autoDraw = state.AutoDrawOnClose.Value;

            state.Status = "CLOSED";
            state.EndUtc = "";
            state.OverlayHideUtc = (!autoDraw && autoHideSec > 0)
                ? GetUtcNow().AddSeconds(autoHideSec).ToString("o", CultureInfo.InvariantCulture)
                : "";
            SaveStateUnsafe(state);
            ComputePoolTotals(state, out totalTickets, out totalWeight);
        }

        SetTickTimerEnabled(!autoDraw && autoHideSec > 0);
        BroadcastStateEvent("GIVEAWAY_STATE", state, lang);

        SafeSendMessage(Msg("langMsgClosed", lang)
            .Replace("%prize%", state.Prize)
            .Replace("%participants%", state.Participants.Count.ToString(CultureInfo.InvariantCulture))
            .Replace("%tickets%", totalTickets.ToString(CultureInfo.InvariantCulture)));

        if (autoDraw)
        {
            return DrawWinnerInternal(lang, false, triggeredByTimer);
        }

        return true;
    }

    public bool DrawWinner()
    {
        bool ownedScope = BeginArgsScope(out Dictionary<string, object> prevArgs);
        try
        {
            string lang = GetLanguage();
            SyncSettingsFromArgs(lang);
            DebugLog($"DrawWinner invoked by '{GetArgString("user")}' (lang='{lang}').");
            return DrawWinnerInternal(lang, false, false);
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in DrawWinner: {SanitizeLogText(ex.Message)}");
            return true;
        }
        finally
        {
            if (ownedScope) EndArgsScope(prevArgs);
        }
    }

    public bool RerollWinner()
    {
        bool ownedScope = BeginArgsScope(out Dictionary<string, object> prevArgs);
        try
        {
            string lang = GetLanguage();
            SyncSettingsFromArgs(lang);
            DebugLog($"RerollWinner invoked by '{GetArgString("user")}' (lang='{lang}').");
            return DrawWinnerInternal(lang, true, false);
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in RerollWinner: {SanitizeLogText(ex.Message)}");
            return true;
        }
        finally
        {
            if (ownedScope) EndArgsScope(prevArgs);
        }
    }

    private bool DrawWinnerInternal(string lang, bool isReroll, bool triggeredByTimer)
    {
        if (!triggeredByTimer && !HasAdminPermission(out string callerName))
        {
            SafeSendMessage(Msg("langMsgPermissionDenied", lang).Replace("%user%", SanitizeUserName(callerName)));
            return true;
        }

        int drawDurationMs = GetConfigInt("giveawayDrawDurationMs", VarDrawDurationMs, 6500, 0, 20000);
        int autoHideSec = GetConfigInt("giveawayOverlayAutoHideSec", VarOverlayAutoHideSec, 30, 0, 3600);
        GiveawayState state;
        GiveawayWinner winner;
        List<object> reelEntries;
        string expectedRoundId;

        lock (StateLock)
        {
            state = LoadStateUnsafe();
            if (state.Status == "IDLE")
            {
                if (!triggeredByTimer)
                    SafeSendMessage(Msg("langMsgNotActive", lang).Replace("%user%", ""));
                return true;
            }

            if (state.Status == "DRAWING")
                return true;

            if (state.Participants.Count == 0)
            {
                state.Status = "CLOSED";
                state.EndUtc = "";
                state.OverlayHideUtc = autoHideSec > 0
                    ? GetUtcNow().AddSeconds(autoHideSec).ToString("o", CultureInfo.InvariantCulture)
                    : "";
                SaveStateUnsafe(state);
                SetTickTimerEnabled(autoHideSec > 0);
                BroadcastStateEvent("GIVEAWAY_STATE", state, lang);
                SafeSendMessage(Msg("langMsgNoParticipants", lang).Replace("%prize%", state.Prize));
                return true;
            }

            // Build eligible pool (excluding previously drawn winners on reroll)
            var drawnLookup = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < state.DrawnUserKeys.Count; i++)
                drawnLookup[state.DrawnUserKeys[i]] = true;

            var eligible = new List<GiveawayParticipant>();
            double eligibleWeight = 0.0;
            for (int i = 0; i < state.Participants.Count; i++)
            {
                GiveawayParticipant p = state.Participants[i];
                if (isReroll && drawnLookup.ContainsKey(p.UserKey))
                    continue;
                if (p.EffectiveWeight <= 0)
                    continue;
                eligible.Add(p);
                eligibleWeight += p.EffectiveWeight;
            }

            if (eligible.Count == 0 || eligibleWeight <= 0)
            {
                state.Status = "CLOSED";
                state.ClaimDeadlineUtc = "";
                state.OverlayHideUtc = autoHideSec > 0
                    ? GetUtcNow().AddSeconds(autoHideSec).ToString("o", CultureInfo.InvariantCulture)
                    : "";
                SaveStateUnsafe(state);
                SetTickTimerEnabled(autoHideSec > 0);
                BroadcastStateEvent("GIVEAWAY_STATE", state, lang);
                SafeSendMessage(Msg(isReroll ? "langMsgNoEligibleReroll" : "langMsgNoParticipants", lang).Replace("%prize%", state.Prize));
                return true;
            }

            GiveawayParticipant picked = SelectWeightedWinner(eligible, eligibleWeight);
            double chancePct = Math.Round((picked.EffectiveWeight / eligibleWeight) * 100.0, 1);

            winner = new GiveawayWinner
            {
                UserKey = picked.UserKey,
                UserId = picked.UserId,
                UserLogin = picked.UserLogin,
                DisplayName = picked.DisplayName,
                Tickets = picked.Tickets,
                Multiplier = picked.Multiplier,
                EffectiveWeight = picked.EffectiveWeight,
                ChancePct = chancePct,
                IsSub = picked.IsSub,
                IsVip = picked.IsVip,
                Claimed = false,
                DrawnUtc = GetUtcNow().ToString("o", CultureInfo.InvariantCulture)
            };

            state.Status = "DRAWING";
            state.EndUtc = "";
            state.ClaimDeadlineUtc = "";
            state.OverlayHideUtc = "";
            state.CurrentWinner = winner;
            if (!drawnLookup.ContainsKey(picked.UserKey))
                state.DrawnUserKeys.Add(picked.UserKey);

            expectedRoundId = state.RoundId;
            reelEntries = BuildOverlayReelEntries(eligible);
            SaveStateUnsafe(state);
        }

        // Pause tick timer while draw animation plays
        SetTickTimerEnabled(false);
        SetOverlayVisibleAndSync(true);

        SafeSendMessage(Msg("langMsgDrawing", lang).Replace("%prize%", state.Prize));

        // Broadcast GIVEAWAY_DRAW to BotW Overlay so animation starts immediately
        BroadcastDrawEvent(state, winner, reelEntries, drawDurationMs, isReroll, lang);

        // Wait outside StateLock so chat announcement aligns with overlay winner reveal
        if (drawDurationMs > 0)
        {
            WaitMs(drawDurationMs);
        }

        GiveawayState finalState = null;
        lock (StateLock)
        {
            GiveawayState live = LoadStateUnsafe();
            if (live.Status != "DRAWING" || live.RoundId != expectedRoundId || live.CurrentWinner == null)
                return true;

            if (live.RequireClaim)
            {
                live.Status = "PENDING_CLAIM";
                live.ClaimDeadlineUtc = GetUtcNow().AddSeconds(live.ClaimTimeoutSec).ToString("o", CultureInfo.InvariantCulture);
                live.OverlayHideUtc = "";
            }
            else
            {
                live.Status = "CLAIMED";
                live.CurrentWinner.Claimed = true;
                live.ClaimDeadlineUtc = "";
                live.OverlayHideUtc = autoHideSec > 0
                    ? GetUtcNow().AddSeconds(autoHideSec).ToString("o", CultureInfo.InvariantCulture)
                    : "";
            }

            SaveStateUnsafe(live);
            finalState = live;
        }

        if (finalState.RequireClaim)
        {
            SetTickTimerEnabled(true);
            BroadcastStateEvent("GIVEAWAY_STATE", finalState, lang);
            SafeSendMessage(Msg("langMsgWinnerClaim", lang)
                .Replace("%user%", winner.DisplayName)
                .Replace("%prize%", finalState.Prize)
                .Replace("%tickets%", winner.Tickets.ToString(CultureInfo.InvariantCulture))
                .Replace("%chance%", winner.ChancePct.ToString("0.0", CultureInfo.InvariantCulture))
                .Replace("%claimCommand%", finalState.ClaimCommand)
                .Replace("%seconds%", finalState.ClaimTimeoutSec.ToString(CultureInfo.InvariantCulture)));
        }
        else
        {
            SetTickTimerEnabled(autoHideSec > 0);
            BroadcastClaimEvent(finalState, winner, lang);
            SafeSendMessage(Msg("langMsgWinnerInstant", lang)
                .Replace("%user%", winner.DisplayName)
                .Replace("%prize%", finalState.Prize)
                .Replace("%tickets%", winner.Tickets.ToString(CultureInfo.InvariantCulture))
                .Replace("%chance%", winner.ChancePct.ToString("0.0", CultureInfo.InvariantCulture)));
            TriggerOptionalWinnerAction(finalState, winner);
        }

        return true;
    }

    public bool ClaimGiveaway()
    {
        bool ownedScope = BeginArgsScope(out Dictionary<string, object> prevArgs);
        try
        {
            string lang = GetStoredLanguageFast();
            if (IsArgTrue("isFromSharedChatGuest")) return true;

            string userId = GetArgString("userId");
            string userLogin = GetArgString("userName");
            string displayName = GetArgString("user");
            if (string.IsNullOrEmpty(displayName)) displayName = !string.IsNullOrEmpty(userLogin) ? userLogin : "Viewer";
            if (string.IsNullOrEmpty(userLogin)) userLogin = displayName.ToLowerInvariant();
            string commandUsed = GetArgString("command");
            string messageText = GetArgString("rawInput");
            int autoHideSec = GetConfigInt("giveawayOverlayAutoHideSec", VarOverlayAutoHideSec, 30, 0, 3600);

            GiveawayState claimedState = null;
            GiveawayWinner claimedWinner = null;

            lock (StateLock)
            {
                GiveawayState state = LoadStateUnsafe();
                if (state.Status != "PENDING_CLAIM" || state.CurrentWinner == null)
                    return true;

                // Validate configured claim command if command arg was provided
                if (!string.IsNullOrEmpty(commandUsed))
                {
                    string expectedCmd = NormalizeCommandToken(state.ClaimCommand, "!claim");
                    if (!string.Equals(commandUsed.Trim(), expectedCmd, StringComparison.OrdinalIgnoreCase))
                        return true;
                }

                // Check claim deadline
                if (TryParseIsoUtc(state.ClaimDeadlineUtc, out DateTime deadlineUtc) && GetUtcNow() > deadlineUtc)
                    return true;

                // Verify sender matches drawn winner
                if (!IsMatchingWinner(state.CurrentWinner, userId, userLogin, displayName))
                    return true;

                state.Status = "CLAIMED";
                state.CurrentWinner.Claimed = true;
                state.ClaimDeadlineUtc = "";
                state.OverlayHideUtc = autoHideSec > 0
                    ? GetUtcNow().AddSeconds(autoHideSec).ToString("o", CultureInfo.InvariantCulture)
                    : "";
                SaveStateUnsafe(state);
                claimedState = state;
                claimedWinner = state.CurrentWinner;
            }

            SetTickTimerEnabled(autoHideSec > 0);
            BroadcastClaimEvent(claimedState, claimedWinner, lang);

            SafeSendMessage(Msg("langMsgClaimed", lang)
                .Replace("%user%", claimedWinner.DisplayName)
                .Replace("%prize%", claimedState.Prize));

            TriggerOptionalWinnerAction(claimedState, claimedWinner);
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in ClaimGiveaway: {SanitizeLogText(ex.Message)}");
        }
        finally
        {
            if (ownedScope) EndArgsScope(prevArgs);
        }
        return true;
    }

    public bool CancelGiveaway()
    {
        bool ownedScope = BeginArgsScope(out Dictionary<string, object> prevArgs);
        try
        {
            string lang = GetLanguage();
            SyncSettingsFromArgs(lang);
            return CancelGiveawayInternal(lang);
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in CancelGiveaway: {SanitizeLogText(ex.Message)}");
            return true;
        }
        finally
        {
            if (ownedScope) EndArgsScope(prevArgs);
        }
    }

    private bool CancelGiveawayInternal(string lang)
    {
        if (!HasAdminPermission(out string callerName))
        {
            SafeSendMessage(Msg("langMsgPermissionDenied", lang).Replace("%user%", SanitizeUserName(callerName)));
            return true;
        }

        bool shouldRefund = IsConfigBoolTrue("giveawayRefundOnCancel", VarRefundOnCancel, true);
        List<GiveawayParticipant> toRefund = null;
        string currencySystem = "none";
        string cancelledPrize = "";

        lock (StateLock)
        {
            GiveawayState state = LoadStateUnsafe();
            if (state.Status == "IDLE")
            {
                SafeSendMessage(Msg("langMsgNotActive", lang).Replace("%user%", SanitizeUserName(callerName)));
                return true;
            }

            cancelledPrize = state.Prize;
            currencySystem = state.CurrencySystem;
            if (shouldRefund && state.Participants.Count > 0 && currencySystem != "none")
                toRefund = new List<GiveawayParticipant>(state.Participants);

            SaveStateUnsafe(new GiveawayState());
        }

        SetTickTimerEnabled(false);
        SetOverlayVisibleAndSync(false);
        BroadcastHideEvent(lang);
        SyncDeckIndicatorButtons(new GiveawayState());

        // Refund strictly outside StateLock (supports StreamElements HTTP refunds)
        int refundedUsers = 0;
        if (toRefund != null)
        {
            for (int i = 0; i < toRefund.Count; i++)
            {
                GiveawayParticipant p = toRefund[i];
                if (p.PaidAmount > 0 && TryRefundCurrency(currencySystem, p.Platform, p.UserLogin, p.DisplayName, p.PaidAmount))
                    refundedUsers++;
            }
        }

        SafeSendMessage(Msg("langMsgCancelled", lang)
            .Replace("%prize%", cancelledPrize)
            .Replace("%refunded%", refundedUsers.ToString(CultureInfo.InvariantCulture)));
        return true;
    }

    public bool ResetGiveaway()
    {
        bool ownedScope = BeginArgsScope(out Dictionary<string, object> prevArgs);
        try
        {
            string lang = GetLanguage();
            SyncSettingsFromArgs(lang);
            return ResetGiveawayInternal(lang);
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in ResetGiveaway: {SanitizeLogText(ex.Message)}");
            return true;
        }
        finally
        {
            if (ownedScope) EndArgsScope(prevArgs);
        }
    }

    private bool ResetGiveawayInternal(string lang)
    {
        if (!HasAdminPermission(out string callerName))
        {
            SafeSendMessage(Msg("langMsgPermissionDenied", lang).Replace("%user%", SanitizeUserName(callerName)));
            return true;
        }

        lock (StateLock)
        {
            SaveStateUnsafe(new GiveawayState());
        }

        SetTickTimerEnabled(false);
        SetOverlayVisibleAndSync(false);
        BroadcastHideEvent(lang);
        SyncDeckIndicatorButtons(new GiveawayState());

        SafeSendMessage(Msg("langMsgReset", lang));
        return true;
    }

    // =========================================================================
    // 03 - 1-SECOND TICK TIMER (COUNTDOWN, REMINDERS, AUTO-CLOSE, CLAIM TIMEOUT)
    //      Fast path: NEVER loads Settings - Language or runs Update Checker!
    // =========================================================================
    public bool TimerTick()
    {
        try
        {
            string lang = GetStoredLanguageFast();
            DateTime nowUtc = GetUtcNow();
            bool shouldAutoClose = false;
            bool shouldClaimTimeout = false;
            bool shouldAutoHide = false;
            int reminderToAnnounce = -1;
            string reminderPrize = "";
            string reminderCmd = "!join";
            GiveawayWinner expiredWinner = null;
            string expiredPrize = "";
            bool? expiredAutoReroll = null;

            lock (StateLock)
            {
                GiveawayState state = LoadStateUnsafe();
                if (state.Status == "OPEN")
                {
                    if (!TryParseIsoUtc(state.EndUtc, out DateTime endUtc))
                    {
                        SetTickTimerEnabled(false);
                        return true;
                    }

                    double remainingSec = (endUtc - nowUtc).TotalSeconds;
                    if (remainingSec <= 0)
                    {
                        shouldAutoClose = true;
                    }
                    else
                    {
                        List<int> reminders = ParseReminderSeconds();
                        int remInt = (int)Math.Ceiling(remainingSec);
                        for (int i = 0; i < reminders.Count; i++)
                        {
                            int mark = reminders[i];
                            if (remInt <= mark && !state.SentReminders.Contains(mark))
                            {
                                state.SentReminders.Add(mark);
                                reminderToAnnounce = mark;
                                reminderPrize = state.Prize;
                                reminderCmd = state.JoinCommand;
                                SaveStateUnsafe(state);
                                break;
                            }
                        }
                    }
                }
                else if (state.Status == "PENDING_CLAIM")
                {
                    if (TryParseIsoUtc(state.ClaimDeadlineUtc, out DateTime deadlineUtc) && nowUtc >= deadlineUtc)
                    {
                        shouldClaimTimeout = true;
                        expiredWinner = state.CurrentWinner;
                        expiredPrize = state.Prize;
                        expiredAutoReroll = state.AutoRerollOnClaimTimeout;
                        state.Status = "CLOSED";
                        state.ClaimDeadlineUtc = "";
                        SaveStateUnsafe(state);
                    }
                }
                else if ((state.Status == "CLOSED" || state.Status == "CLAIMED") &&
                         TryParseIsoUtc(state.OverlayHideUtc, out DateTime hideUtc))
                {
                    if (nowUtc >= hideUtc)
                    {
                        state.OverlayHideUtc = "";
                        SaveStateUnsafe(state);
                        shouldAutoHide = true;
                    }
                }
                else
                {
                    SetTickTimerEnabled(false);
                    return true;
                }
            }

            if (reminderToAnnounce > 0)
            {
                SafeSendMessage(Msg("langMsgReminder", lang)
                    .Replace("%prize%", reminderPrize)
                    .Replace("%time%", FormatDurationShort(reminderToAnnounce))
                    .Replace("%command%", reminderCmd));
            }

            if (shouldAutoClose)
            {
                return CloseGiveawayInternal(lang, true);
            }

            if (shouldAutoHide)
            {
                SetTickTimerEnabled(false);
                SetOverlayVisibleAndSync(false);
                BroadcastHideEvent(lang);
                return true;
            }

            if (shouldClaimTimeout && expiredWinner != null)
            {
                bool autoReroll = expiredAutoReroll.HasValue
                    ? expiredAutoReroll.Value
                    : IsConfigBoolTrue("giveawayAutoRerollOnClaimTimeout", VarAutoRerollOnClaimTimeout, false);
                BroadcastClaimTimeoutEvent(expiredPrize, expiredWinner, autoReroll, lang);

                SafeSendMessage(Msg(autoReroll ? "langMsgClaimTimeoutReroll" : "langMsgClaimTimeout", lang)
                    .Replace("%user%", expiredWinner.DisplayName)
                    .Replace("%prize%", expiredPrize));

                if (autoReroll)
                {
                    SetTickTimerEnabled(false);
                    return DrawWinnerInternal(lang, true, true);
                }

                int autoHideSec = GetConfigInt("giveawayOverlayAutoHideSec", VarOverlayAutoHideSec, 30, 0, 3600);
                if (autoHideSec > 0)
                {
                    lock (StateLock)
                    {
                        GiveawayState s = LoadStateUnsafe();
                        if (s.Status == "CLOSED")
                        {
                            s.OverlayHideUtc = GetUtcNow().AddSeconds(autoHideSec).ToString("o", CultureInfo.InvariantCulture);
                            SaveStateUnsafe(s);
                        }
                    }
                    SetTickTimerEnabled(true);
                }
                else
                {
                    SetTickTimerEnabled(false);
                }
            }
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in TimerTick: {SanitizeLogText(ex.Message)}");
        }
        return true;
    }

    // =========================================================================
    // 04 - STATUS, RUNTIME EXCLUSIONS & OVERLAY VISIBILITY
    // =========================================================================
    private bool ShowGiveawayStatus(string lang)
    {
        GiveawayState state;
        int totalTickets;
        double totalWeight;
        lock (StateLock)
        {
            state = LoadStateUnsafe();
            ComputePoolTotals(state, out totalTickets, out totalWeight);
        }

        if (state.Status == "IDLE")
        {
            SafeSendMessage(Msg("langMsgNotActive", lang).Replace("%user%", ""));
            return true;
        }

        if (state.Status == "OPEN")
        {
            string remaining = "∞";
            if (TryParseIsoUtc(state.EndUtc, out DateTime endUtc))
            {
                int sec = Math.Max(0, (int)Math.Ceiling((endUtc - GetUtcNow()).TotalSeconds));
                remaining = FormatDurationShort(sec);
            }
            SafeSendMessage(Msg("langMsgStatusOpen", lang)
                .Replace("%prize%", state.Prize)
                .Replace("%participants%", state.Participants.Count.ToString(CultureInfo.InvariantCulture))
                .Replace("%tickets%", totalTickets.ToString(CultureInfo.InvariantCulture))
                .Replace("%time%", remaining)
                .Replace("%command%", state.JoinCommand));
            return true;
        }

        if (state.Status == "PENDING_CLAIM" && state.CurrentWinner != null)
        {
            int sec = 0;
            if (TryParseIsoUtc(state.ClaimDeadlineUtc, out DateTime dl))
                sec = Math.Max(0, (int)Math.Ceiling((dl - GetUtcNow()).TotalSeconds));
            SafeSendMessage(Msg("langMsgStatusPendingClaim", lang)
                .Replace("%prize%", state.Prize)
                .Replace("%user%", state.CurrentWinner.DisplayName)
                .Replace("%claimCommand%", state.ClaimCommand)
                .Replace("%seconds%", sec.ToString(CultureInfo.InvariantCulture)));
            return true;
        }

        if (state.Status == "CLAIMED" && state.CurrentWinner != null)
        {
            SafeSendMessage(Msg("langMsgStatusClaimed", lang)
                .Replace("%prize%", state.Prize)
                .Replace("%user%", state.CurrentWinner.DisplayName));
            return true;
        }

        SafeSendMessage(Msg("langMsgStatusClosed", lang)
            .Replace("%prize%", state.Prize)
            .Replace("%participants%", state.Participants.Count.ToString(CultureInfo.InvariantCulture))
            .Replace("%tickets%", totalTickets.ToString(CultureInfo.InvariantCulture)));
        return true;
    }

    private bool ModifyRuntimeExclusion(string lang, string targetRaw, bool add)
    {
        if (!HasAdminPermission(out string callerName))
        {
            SafeSendMessage(Msg("langMsgPermissionDenied", lang).Replace("%user%", SanitizeUserName(callerName)));
            return true;
        }

        string target = NormalizeTargetLogin(targetRaw);
        if (string.IsNullOrEmpty(target)) return true;

        lock (StateLock)
        {
            var dict = ParseCsvSet(GetGlobalStringRaw(VarRuntimeExcludedUsers));
            if (add) dict[target] = true;
            else dict.Remove(target);

            var list = new List<string>(dict.Keys);
            list.Sort(StringComparer.OrdinalIgnoreCase);
            SetVar(VarRuntimeExcludedUsers, string.Join(",", list.ToArray()));
        }

        SafeSendMessage(Msg(add ? "langMsgUserExcludedAdmin" : "langMsgUserUnexcludedAdmin", lang)
            .Replace("%target%", target));
        return true;
    }

    public bool ToggleOverlayVisibility()
    {
        bool ownedScope = BeginArgsScope(out Dictionary<string, object> prevArgs);
        try
        {
            string lang = GetLanguage();
            SyncSettingsFromArgs(lang);
            return ToggleOverlayVisibilityInternal(lang);
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in ToggleOverlayVisibility: {SanitizeLogText(ex.Message)}");
            return true;
        }
        finally
        {
            if (ownedScope) EndArgsScope(prevArgs);
        }
    }

    public bool ShowOverlay()
    {
        bool ownedScope = BeginArgsScope(out Dictionary<string, object> prevArgs);
        try
        {
            string lang = GetLanguage();
            SyncSettingsFromArgs(lang);
            return SetOverlayVisibilityAdmin(lang, true);
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in ShowOverlay: {SanitizeLogText(ex.Message)}");
            return true;
        }
        finally
        {
            if (ownedScope) EndArgsScope(prevArgs);
        }
    }

    public bool HideOverlay()
    {
        bool ownedScope = BeginArgsScope(out Dictionary<string, object> prevArgs);
        try
        {
            string lang = GetLanguage();
            SyncSettingsFromArgs(lang);
            return SetOverlayVisibilityAdmin(lang, false);
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in HideOverlay: {SanitizeLogText(ex.Message)}");
            return true;
        }
        finally
        {
            if (ownedScope) EndArgsScope(prevArgs);
        }
    }

    private bool ToggleOverlayVisibilityInternal(string lang)
    {
        bool currentVisible = CPH.GetGlobalVar<bool>(VarOverlayVisible, true);
        return SetOverlayVisibilityAdmin(lang, !currentVisible);
    }

    private bool SetOverlayVisibilityAdmin(string lang, bool visible)
    {
        if (!HasAdminPermission(out string callerName))
        {
            SafeSendMessage(Msg("langMsgPermissionDenied", lang).Replace("%user%", SanitizeUserName(callerName)));
            return true;
        }

        GiveawayState state;
        lock (StateLock)
        {
            state = LoadStateUnsafe();
            if (!string.IsNullOrEmpty(state.OverlayHideUtc))
            {
                state.OverlayHideUtc = "";
                SaveStateUnsafe(state);
            }
        }

        bool isIdle = state == null || string.IsNullOrEmpty(state.Status) ||
                      string.Equals(state.Status, "IDLE", StringComparison.OrdinalIgnoreCase);

        // IDLE guard: never leave overlay/deck button "On" when no giveaway is active
        if (visible && isIdle)
        {
            SetOverlayVisibleAndSync(false);
            BroadcastHideEvent(lang);
            return true;
        }

        SetOverlayVisibleAndSync(visible);
        if (visible)
        {
            BroadcastStateEvent("GIVEAWAY_STATE", state, lang);
        }
        else
        {
            BroadcastHideEvent(lang);
        }
        return true;
    }

    // =========================================================================
    // 04B - STREAM DECK & ONLINE DECK SYNC (REFLECTION-SAFE CPH INVOCATION)
    // =========================================================================
    private void SyncDecksOnInit()
    {
        try
        {
            GiveawayState state;
            lock (StateLock)
            {
                state = LoadStateUnsafe();
            }
            bool isIdle = state == null || string.IsNullOrEmpty(state.Status) ||
                          string.Equals(state.Status, "IDLE", StringComparison.OrdinalIgnoreCase);
            bool visible = !isIdle && CPH.GetGlobalVar<bool>(VarOverlayVisible, true);
            if (isIdle && CPH.GetGlobalVar<bool>(VarOverlayVisible, true))
            {
                CPH.SetGlobalVar(VarOverlayVisible, false, true);
            }
            SyncDeckOverlayButtons(visible);
            SyncDeckIndicatorButtons(state);
        }
        catch (Exception ex)
        {
            DebugLog($"SyncDecksOnInit skipped: {ex.Message}");
        }
    }

    private void SetOverlayVisibleAndSync(bool visible)
    {
        CPH.SetGlobalVar(VarOverlayVisible, visible, true);
        SyncDeckOverlayButtons(visible);
    }

    private void SyncDeckOverlayButtons(bool visible)
    {
        bool sdEnabled = IsConfigBoolTrue("giveawayStreamDeckEnabled", VarStreamDeckEnabled, false);
        string sdBtnId = GetConfigString("giveawayStreamDeckButtonId", VarStreamDeckButtonId, "").Trim();
        bool sdInvert = IsConfigBoolTrue("giveawayStreamDeckInvertState", VarStreamDeckInvertState, false);

        bool odEnabled = IsConfigBoolTrue("giveawayOnlineDeckEnabled", VarOnlineDeckEnabled, false);
        string odDeckId = GetConfigString("giveawayOnlineDeckId", VarOnlineDeckId, "").Trim();
        string odItemId = GetConfigString("giveawayOnlineDeckItemId", VarOnlineDeckItemId, "").Trim();
        bool odInvert = IsConfigBoolTrue("giveawayOnlineDeckInvertState", VarOnlineDeckInvertState, false);

        SyncDeckOverlayButtonsWithConfig(visible, sdEnabled, sdBtnId, sdInvert, odEnabled, odDeckId, odItemId, odInvert);
    }

    private void SyncDeckOverlayButtonsWithConfig(
        bool visible,
        bool sdEnabled, string sdBtnId, bool sdInvert,
        bool odEnabled, string odDeckId, string odItemId, bool odInvert)
    {
        if (sdEnabled && !string.IsNullOrWhiteSpace(sdBtnId))
        {
            int state = sdInvert ? (visible ? 0 : 1) : (visible ? 1 : 0);
            TryInvokeStreamDeckSetState(sdBtnId.Trim(), state);
        }

        if (odEnabled && !string.IsNullOrWhiteSpace(odDeckId) && !string.IsNullOrWhiteSpace(odItemId))
        {
            int state = odInvert ? (visible ? 0 : 1) : (visible ? 1 : 0);
            TryInvokeOnlineDeckSetState(odDeckId.Trim(), odItemId.Trim(), state);
        }
    }

    private void SyncDeckIndicatorButtons(GiveawayState state)
    {
        bool sdEnabled = IsConfigBoolTrue("giveawayStreamDeckEnabled", VarStreamDeckEnabled, false);
        string sdIndBtnId = GetConfigString("giveawayStreamDeckIndicatorButtonId", VarStreamDeckIndicatorButtonId, "").Trim();
        bool sdInvert = IsConfigBoolTrue("giveawayStreamDeckInvertState", VarStreamDeckInvertState, false);

        bool odEnabled = IsConfigBoolTrue("giveawayOnlineDeckEnabled", VarOnlineDeckEnabled, false);
        string odDeckId = GetConfigString("giveawayOnlineDeckId", VarOnlineDeckId, "").Trim();
        string odIndItemId = GetConfigString("giveawayOnlineDeckIndicatorItemId", VarOnlineDeckIndicatorItemId, "").Trim();
        bool odInvert = IsConfigBoolTrue("giveawayOnlineDeckInvertState", VarOnlineDeckInvertState, false);

        string titleFormat = GetConfigString("giveawayDeckIndicatorTitleFormat", VarDeckIndicatorTitleFormat, "👥 %participants%");
        string idleTitle = GetConfigString("giveawayDeckIndicatorIdleTitle", VarDeckIndicatorIdleTitle, "—");

        SyncDeckIndicatorButtonsWithConfig(
            state,
            sdEnabled, sdIndBtnId, sdInvert,
            odEnabled, odDeckId, odIndItemId, odInvert,
            titleFormat, idleTitle);
    }

    private void SyncDeckIndicatorButtonsWithConfig(
        GiveawayState state,
        bool sdEnabled, string sdIndBtnId, bool sdInvert,
        bool odEnabled, string odDeckId, string odIndItemId, bool odInvert,
        string titleFormat, string idleTitle)
    {
        bool hasSd = sdEnabled && !string.IsNullOrWhiteSpace(sdIndBtnId);
        bool hasOd = odEnabled && !string.IsNullOrWhiteSpace(odDeckId) && !string.IsNullOrWhiteSpace(odIndItemId);
        if (!hasSd && !hasOd) return;

        bool isActive = state != null && !string.IsNullOrEmpty(state.Status) &&
                        !string.Equals(state.Status, "IDLE", StringComparison.OrdinalIgnoreCase);

        string title = FormatDeckIndicatorTitle(state, isActive, titleFormat, idleTitle);

        if (hasSd)
        {
            int targetState = sdInvert ? (isActive ? 0 : 1) : (isActive ? 1 : 0);
            TryInvokeStreamDeckSetState(sdIndBtnId.Trim(), targetState);
            TryInvokeStreamDeckSetTitle(sdIndBtnId.Trim(), title, targetState);
        }

        if (hasOd)
        {
            int participants = (isActive && state != null && state.Participants != null) ? state.Participants.Count : 0;
            // Streamer.bot Online Deck Indicators only have a single visual state (Default).
            // Calling DeckItemSetState(..., 1) causes 'Deck item not found' on Indicator items.
            TryInvokeOnlineDeckSetTitle(odDeckId.Trim(), odIndItemId.Trim(), title, null);
            TryInvokeOnlineDeckSetValue(odDeckId.Trim(), odIndItemId.Trim(), participants);
        }
    }

    private string FormatDeckIndicatorTitle(GiveawayState state, bool isActive, string titleFormat, string idleTitle)
    {
        if (!isActive)
        {
            string fallback = string.IsNullOrEmpty(idleTitle) ? "—" : idleTitle;
            return fallback.Replace("\\n", "\n");
        }

        string fmt = string.IsNullOrEmpty(titleFormat) ? "👥 %participants%" : titleFormat;
        int participants = (state != null && state.Participants != null) ? state.Participants.Count : 0;
        int totalTickets = 0;
        if (state != null && state.Participants != null)
        {
            for (int i = 0; i < state.Participants.Count; i++)
                totalTickets += state.Participants[i].Tickets;
        }
        string status = (state != null && !string.IsNullOrEmpty(state.Status)) ? state.Status : "OPEN";
        string prize = (state != null && !string.IsNullOrEmpty(state.Prize)) ? state.Prize : "";
        string winner = (state != null && state.CurrentWinner != null && !string.IsNullOrEmpty(state.CurrentWinner.DisplayName))
            ? state.CurrentWinner.DisplayName
            : "";

        return fmt
            .Replace("%participants%", participants.ToString(CultureInfo.InvariantCulture))
            .Replace("%tickets%", totalTickets.ToString(CultureInfo.InvariantCulture))
            .Replace("%status%", status)
            .Replace("%prize%", prize)
            .Replace("%winner%", winner)
            .Replace("\\n", "\n");
    }

    private bool TryInvokeStreamDeckSetState(string buttonId, int state)
    {
        return TryInvokeCphDeckMethod("StreamDeckSetState", new Type[] { typeof(string), typeof(int) }, new object[] { buttonId, state });
    }

    private bool TryInvokeStreamDeckSetTitle(string buttonId, string title, int state)
    {
        if (TryInvokeCphDeckMethod("StreamDeckSetTitle", new Type[] { typeof(string), typeof(string), typeof(int) }, new object[] { buttonId, title, state }))
            return true;
        return TryInvokeCphDeckMethod("StreamDeckSetTitle", new Type[] { typeof(string), typeof(string) }, new object[] { buttonId, title });
    }

    private bool TryInvokeOnlineDeckSetState(string deckId, string itemId, int state)
    {
        return TryInvokeCphDeckMethod("DeckItemSetState", new Type[] { typeof(string), typeof(string), typeof(int) }, new object[] { deckId, itemId, state });
    }

    private bool TryInvokeOnlineDeckSetTitle(string deckId, string itemId, string title, int? state)
    {
        if (TryInvokeCphDeckMethod("DeckItemSetTitle", new Type[] { typeof(string), typeof(string), typeof(string), typeof(string), typeof(int?) }, new object[] { deckId, itemId, title, null, state }))
            return true;
        return TryInvokeCphDeckMethod("DeckItemSetTitle", new Type[] { typeof(string), typeof(string), typeof(string) }, new object[] { deckId, itemId, title });
    }

    private bool TryInvokeOnlineDeckSetValue(string deckId, string itemId, int value)
    {
        try
        {
            if (CPH == null) return false;
            MethodInfo[] methods = CPH.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance);
            List<string> foundSigs = new List<string>();
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo m = methods[i];
                if (!string.Equals(m.Name, "DeckItemSetValue", StringComparison.Ordinal)) continue;
                ParameterInfo[] ps = m.GetParameters();
                foundSigs.Add(m.Name + "(" + string.Join(", ", Array.ConvertAll(ps, p => p.ParameterType.Name + " " + p.Name)) + ")");
                if (ps.Length < 3 || ps[0].ParameterType != typeof(string) || ps[1].ParameterType != typeof(string)) continue;

                object convertedVal;
                Type vt = Nullable.GetUnderlyingType(ps[2].ParameterType) ?? ps[2].ParameterType;
                if (vt == typeof(int)) convertedVal = value;
                else if (vt == typeof(double)) convertedVal = (double)value;
                else if (vt == typeof(float)) convertedVal = (float)value;
                else if (vt == typeof(decimal)) convertedVal = (decimal)value;
                else if (vt == typeof(long)) convertedVal = (long)value;
                else if (vt == typeof(string)) convertedVal = value.ToString(CultureInfo.InvariantCulture);
                else if (vt == typeof(object)) convertedVal = value;
                else continue;

                object[] callArgs = new object[ps.Length];
                callArgs[0] = deckId;
                callArgs[1] = itemId;
                callArgs[2] = convertedVal;
                bool canCall = true;
                for (int j = 3; j < ps.Length; j++)
                {
                    if (ps[j].HasDefaultValue) callArgs[j] = ps[j].DefaultValue;
                    else if (!ps[j].ParameterType.IsValueType || Nullable.GetUnderlyingType(ps[j].ParameterType) != null) callArgs[j] = null;
                    else { canCall = false; break; }
                }
                if (!canCall) continue;

                m.Invoke(CPH, callArgs);
                return true;
            }
            if (foundSigs.Count > 0)
                CPH.LogWarn($"{LogTag} DeckItemSetValue overload not matched. Available: {string.Join(" | ", foundSigs)}");
            else
                DebugLog("Deck API method CPH.DeckItemSetValue not available on this Streamer.bot build.");
            return false;
        }
        catch (Exception ex)
        {
            string msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
            CPH.LogWarn($"{LogTag} Deck sync call CPH.DeckItemSetValue failed: {SanitizeLogText(msg)}");
            return false;
        }
    }

    private bool TryInvokeCphDeckMethod(string methodName, Type[] paramTypes, object[] args)
    {
        try
        {
            if (CPH == null) return false;
            MethodInfo mi = CPH.GetType().GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance, null, paramTypes, null);
            if (mi == null)
            {
                DebugLog($"Deck API method CPH.{methodName} not available on this Streamer.bot build.");
                return false;
            }
            mi.Invoke(CPH, args);
            return true;
        }
        catch (Exception ex)
        {
            string msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
            CPH.LogWarn($"{LogTag} Deck sync call CPH.{methodName} failed: {SanitizeLogText(msg)}");
            return false;
        }
    }

    // =========================================================================
    // 05 - CURRENCY ADAPTERS (USER-VARIABLE + STREAMELEMENTS API v2)
    // =========================================================================
    private bool TryDeductCurrency(string currencySystem, string platform, string userLogin, string displayName, int amount, out int currentBalance, out string errorCode)
    {
        currentBalance = 0;
        errorCode = "";
        if (amount <= 0 || currencySystem == "none")
            return true;

        if (currencySystem == "streamelements")
        {
            return TryDeductStreamElements(userLogin, amount, out currentBalance, out errorCode);
        }

        // Default: Streamer.bot User-Variable (Twitch / YouTube)
        string varName = GetConfigString("giveawayCurrencyVarName", VarCurrencyVarName, "points");
        if (!SafeVarNameRegex.IsMatch(varName)) varName = "points";
        string lookupName = !string.IsNullOrEmpty(displayName) ? displayName : userLogin;

        lock (StateLock)
        {
            currentBalance = ReadUserVarInt(platform, lookupName, varName);
            if (currentBalance < amount)
            {
                errorCode = "INSUFFICIENT";
                return false;
            }
            WriteUserVarInt(platform, lookupName, varName, currentBalance - amount);
            return true;
        }
    }

    private bool TryRefundCurrency(string currencySystem, string platform, string userLogin, string displayName, int amount)
    {
        if (amount <= 0 || currencySystem == "none") return true;

        if (currencySystem == "streamelements")
        {
            return TryModifyStreamElementsPoints(userLogin, amount, out _);
        }

        string varName = GetConfigString("giveawayCurrencyVarName", VarCurrencyVarName, "points");
        if (!SafeVarNameRegex.IsMatch(varName)) varName = "points";
        string lookupName = !string.IsNullOrEmpty(displayName) ? displayName : userLogin;

        lock (StateLock)
        {
            int cur = ReadUserVarInt(platform, lookupName, varName);
            WriteUserVarInt(platform, lookupName, varName, cur + amount);
            return true;
        }
    }

    protected virtual int ReadUserVarInt(string platform, string userName, string varName)
    {
        if (platform == "youtube")
            return CPH.GetYouTubeUserVar<int>(userName, varName, true);
        return CPH.GetTwitchUserVar<int>(userName, varName, true);
    }

    protected virtual void WriteUserVarInt(string platform, string userName, string varName, int value)
    {
        if (platform == "youtube")
            CPH.SetYouTubeUserVar(userName, varName, value, true);
        else
            CPH.SetTwitchUserVar(userName, varName, value, true);
    }

    private bool TryDeductStreamElements(string userLogin, int amount, out int currentBalance, out string errorCode)
    {
        currentBalance = 0;
        errorCode = "";

        string channelId = GetConfigString("giveawayStreamElementsChannelId", VarStreamElementsChannelId, "");
        string jwt = GetOptionalStreamElementsJwt();
        if (string.IsNullOrEmpty(channelId) || !SafeChannelIdRegex.IsMatch(channelId) || string.IsNullOrEmpty(jwt))
        {
            string expectedPath = Path.Combine(GetDataDirectory(), StreamElementsJwtFileName);
            CPH.LogWarn($"{LogTag} StreamElements not configured! Set 'giveawayStreamElementsChannelId' in Settings - Config and place your JWT in '{SanitizeLogText(expectedPath)}' (or env var {StreamElementsJwtEnvVar}).");
            errorCode = "CONFIG";
            return false;
        }

        string cleanLogin = NormalizeTargetLogin(userLogin);
        if (string.IsNullOrEmpty(cleanLogin) || !SafeLoginRegex.IsMatch(cleanLogin))
        {
            errorCode = "INVALID_USER";
            return false;
        }

        string getUrl = $"https://{StreamElementsApiHost}/kappa/v2/points/{Uri.EscapeDataString(channelId)}/{Uri.EscapeDataString(cleanLogin)}";
        string getBody = StreamElementsHttpRequest("GET", getUrl, jwt, StreamElementsTimeoutMs, out int getStatus);
        if (getStatus == 404)
        {
            currentBalance = 0;
            errorCode = "INSUFFICIENT";
            return false;
        }
        if (getStatus < 200 || getStatus >= 300 || string.IsNullOrEmpty(getBody))
        {
            errorCode = "API_ERROR";
            return false;
        }

        try
        {
            JObject obj = JObject.Parse(getBody);
            string pointsRaw = obj["points"] != null ? obj["points"].ToString().Trim() : "";
            if (!int.TryParse(pointsRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out currentBalance))
            {
                if (double.TryParse(pointsRaw, NumberStyles.Float, CultureInfo.InvariantCulture, out double dPoints))
                    currentBalance = (int)Math.Floor(dPoints);
                else
                    currentBalance = 0;
            }
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} StreamElements GET parse error: {SanitizeLogText(ex.Message)}");
            errorCode = "API_ERROR";
            return false;
        }

        if (currentBalance < amount)
        {
            errorCode = "INSUFFICIENT";
            return false;
        }

        if (!TryModifyStreamElementsPoints(cleanLogin, -amount, out int _))
        {
            errorCode = "API_ERROR";
            return false;
        }

        return true;
    }

    private bool TryModifyStreamElementsPoints(string userLogin, int delta, out int newAmount)
    {
        newAmount = 0;
        string channelId = GetConfigString("giveawayStreamElementsChannelId", VarStreamElementsChannelId, "");
        string jwt = GetOptionalStreamElementsJwt();
        string cleanLogin = NormalizeTargetLogin(userLogin);
        if (string.IsNullOrEmpty(channelId) || !SafeChannelIdRegex.IsMatch(channelId) ||
            string.IsNullOrEmpty(jwt) || string.IsNullOrEmpty(cleanLogin) || !SafeLoginRegex.IsMatch(cleanLogin))
        {
            return false;
        }

        string putUrl = $"https://{StreamElementsApiHost}/kappa/v2/points/{Uri.EscapeDataString(channelId)}/{Uri.EscapeDataString(cleanLogin)}/{delta.ToString(CultureInfo.InvariantCulture)}";
        string putBody = StreamElementsHttpRequest("PUT", putUrl, jwt, StreamElementsTimeoutMs, out int putStatus);
        if (putStatus < 200 || putStatus >= 300)
            return false;

        if (!string.IsNullOrEmpty(putBody))
        {
            try
            {
                JObject obj = JObject.Parse(putBody);
                string newAmtRaw = obj["newAmount"] != null ? obj["newAmount"].ToString().Trim() : "";
                if (!int.TryParse(newAmtRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out newAmount) &&
                    double.TryParse(newAmtRaw, NumberStyles.Float, CultureInfo.InvariantCulture, out double dNewAmt))
                {
                    newAmount = (int)Math.Floor(dNewAmt);
                }
            }
            catch { }
        }
        return true;
    }

    protected virtual string StreamElementsHttpRequest(string method, string url, string jwt, int timeoutMs, out int statusCode)
    {
        statusCode = 0;
        try
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri parsedUri) ||
                !string.Equals(parsedUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(parsedUri.Host, StreamElementsApiHost, StringComparison.OrdinalIgnoreCase))
            {
                CPH.LogError($"{LogTag} Blocked unexpected StreamElements URL.");
                return null;
            }

            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }

            var request = (HttpWebRequest)WebRequest.Create(parsedUri);
            request.Method = method;
            request.Accept = "application/json";
            request.UserAgent = "Streamer.bot-" + GitHubRepoName + "/" + ScriptVersion;
            request.Timeout = timeoutMs;
            request.ReadWriteTimeout = timeoutMs;
            request.Headers["Authorization"] = "Bearer " + jwt;
            if (method == "PUT")
                request.ContentLength = 0;

            using (var response = (HttpWebResponse)request.GetResponse())
            {
                Uri finalUri = response.ResponseUri;
                if (finalUri == null ||
                    !string.Equals(finalUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(finalUri.Host, StreamElementsApiHost, StringComparison.OrdinalIgnoreCase))
                {
                    CPH.LogError($"{LogTag} Blocked unexpected StreamElements redirect target.");
                    return null;
                }

                statusCode = (int)response.StatusCode;
                using (var stream = response.GetResponseStream())
                {
                    return stream == null ? "" : ReadStreamBoundedUtf8(stream, MaxStreamElementsJsonBytes);
                }
            }
        }
        catch (WebException wex)
        {
            if (wex.Response is HttpWebResponse errResp)
            {
                statusCode = (int)errResp.StatusCode;
                if (statusCode == 401 || statusCode == 403)
                {
                    CPH.LogWarn($"{LogTag} StreamElements API returned HTTP {statusCode}. Check your JWT in '{SanitizeLogText(Path.Combine(GetDataDirectory(), StreamElementsJwtFileName))}' or env var {StreamElementsJwtEnvVar}.");
                }
                else if (statusCode != 404)
                {
                    CPH.LogWarn($"{LogTag} StreamElements HTTP {statusCode}: {SanitizeLogText(wex.Message)}");
                }
            }
            else
            {
                CPH.LogWarn($"{LogTag} StreamElements request failed: {SanitizeLogText(wex.Message)}");
            }
            return null;
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} StreamElements request error: {SanitizeLogText(ex.Message)}");
            return null;
        }
    }

    protected virtual string GetOptionalStreamElementsJwt()
    {
        string fileJwt = ReadSecretFile(StreamElementsJwtFileName);
        if (!string.IsNullOrEmpty(fileJwt))
            return fileJwt;

        try
        {
            string envJwt = Environment.GetEnvironmentVariable(StreamElementsJwtEnvVar);
            string cleaned = StripControlChars(envJwt).Trim();
            if (!string.IsNullOrEmpty(cleaned)) return cleaned;
        }
        catch { }

        return "";
    }

    // =========================================================================
    // 06 - ELIGIBILITY, EXCLUSIONS & WEIGHTED SELECTION HELPERS
    // =========================================================================
    private bool IsUserExcluded(string userId, string userLogin, string displayName, string platform)
    {
        // 1. Optional broadcaster exclusion
        if (IsConfigBoolTrue("giveawayExcludeBroadcaster", VarExcludeBroadcaster, true) && IsCurrentUserBroadcaster())
            return true;

        // 2. Explicit configured + runtime excluded usernames / userIds
        var excludedUsers = ParseCsvSet(GetConfigString("giveawayExcludedUsers", VarExcludedUsers, ""));
        var runtimeExcluded = ParseCsvSet(GetGlobalStringRaw(VarRuntimeExcludedUsers));
        foreach (string k in runtimeExcluded.Keys) excludedUsers[k] = true;

        if (!string.IsNullOrEmpty(userId) && excludedUsers.ContainsKey(userId.Trim().ToLowerInvariant()))
            return true;
        if (!string.IsNullOrEmpty(userLogin) && excludedUsers.ContainsKey(userLogin.Trim().ToLowerInvariant()))
            return true;
        if (!string.IsNullOrEmpty(displayName) && excludedUsers.ContainsKey(displayName.Trim().ToLowerInvariant()))
            return true;

        // 3. Streamer.bot User Groups (e.g. "Bots", "Blacklist")
        string rawGroups = GetConfigString("giveawayExcludedGroups", VarExcludedGroups, "Bots");
        if (!string.IsNullOrWhiteSpace(rawGroups))
        {
            string[] groups = rawGroups.Split(new char[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < groups.Length; i++)
            {
                string groupName = groups[i].Trim();
                if (string.IsNullOrEmpty(groupName)) continue;
                if (CheckUserInStreamerBotGroup(userId, userLogin, platform, groupName))
                    return true;
            }
        }

        return false;
    }

    protected virtual bool CheckUserInStreamerBotGroup(string userId, string userLogin, string platformStr, string groupName)
    {
        try
        {
            Platform platform = ParseStreamerBotPlatform(platformStr);
            if (!string.IsNullOrEmpty(userId) && CPH.UserIdInGroup(userId, platform, groupName))
                return true;
            if (!string.IsNullOrEmpty(userLogin) && CPH.UserInGroup(userLogin, platform, groupName))
                return true;
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} UserInGroup('{SanitizeLogText(groupName)}') check failed: {SanitizeLogText(ex.Message)}");
        }
        return false;
    }

    private Platform ParseStreamerBotPlatform(string platformStr)
    {
        if (string.Equals(platformStr, "youtube", StringComparison.OrdinalIgnoreCase))
            return Platform.YouTube;
        if (string.Equals(platformStr, "kick", StringComparison.OrdinalIgnoreCase))
            return Platform.Kick;
        return Platform.Twitch;
    }

    protected virtual bool ResolveUserIsSubscriber(string userId, string userLogin, string platform)
    {
        if (IsArgTrue("isSubscribed") || IsArgTrue("isSubscriber"))
            return true;

        if (platform != "twitch")
            return false;

        try
        {
            if (!string.IsNullOrEmpty(userId))
            {
                if (CPH.TwitchIsUserSubscribed(userId, out string _))
                    return true;
                var info = CPH.TwitchGetUserInfoById(userId);
                if (info != null && info.IsSubscribed)
                    return true;
            }
            else if (!string.IsNullOrEmpty(userLogin))
            {
                var info = CPH.TwitchGetUserInfoByLogin(userLogin);
                if (info != null && info.IsSubscribed)
                    return true;
            }
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} Subscriber lookup failed: {SanitizeLogText(ex.Message)}");
        }
        return false;
    }

    protected virtual bool ResolveUserIsVip(string userId, string userLogin, string platform)
    {
        if (IsArgTrue("isVip"))
            return true;

        string role = GetArgString("role");
        if (role == "2" || string.Equals(role, "vip", StringComparison.OrdinalIgnoreCase))
            return true;

        if (platform != "twitch")
            return false;

        try
        {
            if (!string.IsNullOrEmpty(userId))
            {
                var info = CPH.TwitchGetUserInfoById(userId);
                if (info != null && info.IsVip)
                    return true;
            }
            else if (!string.IsNullOrEmpty(userLogin))
            {
                var info = CPH.TwitchGetUserInfoByLogin(userLogin);
                if (info != null && info.IsVip)
                    return true;
            }
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} VIP lookup failed: {SanitizeLogText(ex.Message)}");
        }
        return false;
    }

    private bool TryResolveFollowInfo(out bool isFollowing, out int totalFollowMinutes)
    {
        isFollowing = false;
        totalFollowMinutes = 0;

        if (!TryGetArgBool("isFollowing", out isFollowing))
            return false;

        if (!isFollowing)
            return true;

        // 1. Prefer %followAgeMinutes% (total minutes, strip locale thousands separators)
        string rawMinutes = GetArgString("followAgeMinutes");
        if (TryParseFormattedLong(rawMinutes, out long mins) && mins >= 0)
        {
            totalFollowMinutes = mins > int.MaxValue ? int.MaxValue : (int)mins;
            return true;
        }

        // 2. Fallback: %followAgeSeconds%
        string rawSeconds = GetArgString("followAgeSeconds");
        if (TryParseFormattedLong(rawSeconds, out long secs) && secs >= 0)
        {
            long calcMins = secs / 60;
            totalFollowMinutes = calcMins > int.MaxValue ? int.MaxValue : (int)calcMins;
            return true;
        }

        // 3. Fallback: %followAgeDays%
        string rawDays = GetArgString("followAgeDays");
        if (TryParseFormattedLong(rawDays, out long days) && days >= 0)
        {
            long calcMins = days * 1440;
            totalFollowMinutes = calcMins > int.MaxValue ? int.MaxValue : (int)calcMins;
            return true;
        }

        // 4. Fallback: component variables followAge.years/months/days/hours/minutes
        int y = GetArgIntOrZero("followAge.years");
        int mo = GetArgIntOrZero("followAge.months");
        int d = GetArgIntOrZero("followAge.days");
        int h = GetArgIntOrZero("followAge.hours");
        int m = GetArgIntOrZero("followAge.minutes");
        long approx = ((long)y * 365L * 1440L) + ((long)mo * 30L * 1440L) + ((long)d * 1440L) + ((long)h * 60L) + m;
        totalFollowMinutes = approx > int.MaxValue ? int.MaxValue : (int)Math.Max(0, approx);
        return true;
    }

    private bool TryParseFormattedLong(string raw, out long value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(raw)) return false;
        var digits = new StringBuilder(raw.Length);
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (c >= '0' && c <= '9')
                digits.Append(c);
        }
        return digits.Length > 0 && long.TryParse(digits.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    private double ComputeRoleMultiplier(GiveawayState state, bool isSub, bool isVip, bool isFollower)
    {
        double subM = isSub ? Math.Max(1.0, state.SubMultiplier) : 1.0;
        double vipM = isVip ? Math.Max(1.0, state.VipMultiplier) : 1.0;
        double folM = isFollower ? Math.Max(1.0, state.FollowerMultiplier) : 1.0;

        if (state.MultiplierMode == "stack")
        {
            return Math.Round(subM * vipM * folM, 4);
        }

        double best = 1.0;
        if (subM > best) best = subM;
        if (vipM > best) best = vipM;
        if (folM > best) best = folM;
        return Math.Round(best, 4);
    }

    private GiveawayParticipant SelectWeightedWinner(List<GiveawayParticipant> eligible, double totalWeight)
    {
        double roll = NextRandomUnit() * totalWeight;
        double cumulative = 0.0;
        for (int i = 0; i < eligible.Count; i++)
        {
            cumulative += eligible[i].EffectiveWeight;
            if (roll < cumulative)
                return eligible[i];
        }
        return eligible[eligible.Count - 1];
    }

    protected virtual double NextRandomUnit()
    {
        byte[] bytes = new byte[8];
        using (var rng = new RNGCryptoServiceProvider())
        {
            rng.GetBytes(bytes);
        }
        ulong ul = BitConverter.ToUInt64(bytes, 0) >> 11; // 53-bit precision
        return ul / (double)(1UL << 53);
    }

    protected virtual void WaitMs(int ms)
    {
        if (ms > 0) CPH.Wait(ms);
    }

    protected virtual void SetTickTimerEnabled(bool enabled)
    {
        try
        {
            string timerId = GetConfigString("giveawayTickTimerId", VarTickTimerId, DefaultTickTimerId);
            if (!string.IsNullOrEmpty(timerId))
            {
                if (enabled) CPH.EnableTimerById(timerId);
                else CPH.DisableTimerById(timerId);
                return;
            }
            if (enabled) CPH.EnableTimer(DefaultTickTimerName);
            else CPH.DisableTimer(DefaultTickTimerName);
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} Timer toggle ({enabled}) failed: {SanitizeLogText(ex.Message)}");
        }
    }

    private void TriggerOptionalWinnerAction(GiveawayState state, GiveawayWinner winner)
    {
        string actionName = state.WinnerActionName != null
            ? state.WinnerActionName
            : GetConfigString("giveawayWinnerActionName", VarWinnerActionName, "");
        if (string.IsNullOrWhiteSpace(actionName)) return;

        try
        {
            CPH.SetArgument("giveawayWinner", winner.DisplayName);
            CPH.SetArgument("giveawayWinnerLogin", winner.UserLogin);
            CPH.SetArgument("giveawayWinnerId", winner.UserId ?? "");
            CPH.SetArgument("giveawayPrize", state.Prize);
            CPH.SetArgument("giveawayTemplate", state.TemplateKey ?? "");
            CPH.SetArgument("giveawayTickets", winner.Tickets);
            CPH.SetArgument("giveawayChance", winner.ChancePct);
            CPH.RunAction(actionName, true);
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} Winner hook action '{SanitizeLogText(actionName)}' failed: {SanitizeLogText(ex.Message)}");
        }
    }

    // =========================================================================
    // 07 - OVERLAY WEBSOCKET BROADCASTS (COMPATIBLE WITH sbot_overlay_zelda)
    // =========================================================================
    private object BuildStateSnapshotObject(GiveawayState state, string lang)
    {
        ComputePoolTotals(state, out int totalTickets, out double totalWeight);
        return new
        {
            status = state.Status,
            roundId = state.RoundId ?? "",
            templateKey = state.TemplateKey ?? "",
            prize = state.Prize ?? "",
            joinCommand = state.JoinCommand ?? "!join",
            claimCommand = state.ClaimCommand ?? "!claim",
            requireClaim = state.RequireClaim,
            claimTimeoutSec = state.ClaimTimeoutSec,
            currencySystem = state.CurrencySystem ?? "none",
            currencyLabel = state.CurrencyLabel ?? "Points",
            ticketCost = state.TicketCost,
            minTickets = state.MinTickets,
            maxTickets = state.MaxTickets,
            subMultiplier = state.SubMultiplier,
            vipMultiplier = state.VipMultiplier,
            followerMultiplier = state.FollowerMultiplier,
            multiplierMode = state.MultiplierMode ?? "highest",
            requireFollower = state.RequireFollower,
            minFollowMinutes = state.MinFollowMinutes,
            requireSubscriber = state.RequireSubscriber,
            requireVip = state.RequireVip,
            rankSystemName = state.RankSystemName ?? "",
            requiredRank = state.RequiredRank ?? "",
            startedUtc = state.StartedUtc ?? "",
            endUtc = state.EndUtc ?? "",
            claimDeadlineUtc = state.ClaimDeadlineUtc ?? "",
            totalParticipants = state.Participants.Count,
            totalTickets = totalTickets,
            totalWeight = Math.Round(totalWeight, 2),
            winner = state.CurrentWinner != null ? new
            {
                displayName = state.CurrentWinner.DisplayName,
                userLogin = state.CurrentWinner.UserLogin,
                tickets = state.CurrentWinner.Tickets,
                multiplier = state.CurrentWinner.Multiplier,
                chancePct = state.CurrentWinner.ChancePct,
                isSub = state.CurrentWinner.IsSub,
                isVip = state.CurrentWinner.IsVip,
                claimed = state.CurrentWinner.Claimed
            } : null,
            lang = lang,
            serverUtc = GetUtcNow().ToString("o", CultureInfo.InvariantCulture)
        };
    }

    private List<object> BuildOverlayReelEntries(List<GiveawayParticipant> eligible)
    {
        var list = new List<object>();
        int count = Math.Min(eligible.Count, MaxReelParticipants);
        for (int i = 0; i < count; i++)
        {
            GiveawayParticipant p = eligible[i];
            list.Add(new
            {
                displayName = p.DisplayName,
                tickets = p.Tickets,
                multiplier = p.Multiplier,
                weight = Math.Round(p.EffectiveWeight, 2),
                isSub = p.IsSub,
                isVip = p.IsVip
            });
        }
        return list;
    }

    private void BroadcastStateEvent(string eventName, GiveawayState state, string lang)
    {
        try
        {
            var payload = new
            {
                eventName = eventName,
                state = BuildStateSnapshotObject(state, lang)
            };
            CPH.WebsocketBroadcastJson(JsonConvert.SerializeObject(payload));
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} WebSocket broadcast ({eventName}) failed: {SanitizeLogText(ex.Message)}");
        }
        SyncDeckIndicatorButtons(state);
    }

    private void BroadcastEntryEvent(GiveawayState state, GiveawayParticipant entry, int addedTickets, double chancePct, int totalTickets, double totalWeight, string lang)
    {
        try
        {
            var payload = new
            {
                eventName = "GIVEAWAY_ENTRY",
                entry = new
                {
                    displayName = entry.DisplayName,
                    ticketsAdded = addedTickets,
                    totalUserTickets = entry.Tickets,
                    multiplier = entry.Multiplier,
                    chancePct = chancePct,
                    isSub = entry.IsSub,
                    isVip = entry.IsVip
                },
                totalParticipants = state.Participants.Count,
                totalTickets = totalTickets,
                totalWeight = Math.Round(totalWeight, 2),
                state = BuildStateSnapshotObject(state, lang)
            };
            CPH.WebsocketBroadcastJson(JsonConvert.SerializeObject(payload));
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} WebSocket broadcast (GIVEAWAY_ENTRY) failed: {SanitizeLogText(ex.Message)}");
        }
        SyncDeckIndicatorButtons(state);
    }

    private void BroadcastDrawEvent(GiveawayState state, GiveawayWinner winner, List<object> reelEntries, int drawDurationMs, bool isReroll, string lang)
    {
        try
        {
            var payload = new
            {
                eventName = "GIVEAWAY_DRAW",
                prize = state.Prize,
                drawDurationMs = drawDurationMs,
                isReroll = isReroll,
                requireClaim = state.RequireClaim,
                claimCommand = state.ClaimCommand,
                claimTimeoutSec = state.ClaimTimeoutSec,
                winner = new
                {
                    displayName = winner.DisplayName,
                    userLogin = winner.UserLogin,
                    tickets = winner.Tickets,
                    multiplier = winner.Multiplier,
                    chancePct = winner.ChancePct,
                    isSub = winner.IsSub,
                    isVip = winner.IsVip
                },
                reelEntries = reelEntries,
                totalParticipants = state.Participants.Count,
                lang = lang
            };
            CPH.WebsocketBroadcastJson(JsonConvert.SerializeObject(payload));
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} WebSocket broadcast (GIVEAWAY_DRAW) failed: {SanitizeLogText(ex.Message)}");
        }
        SyncDeckIndicatorButtons(state);
    }

    private void BroadcastClaimEvent(GiveawayState state, GiveawayWinner winner, string lang)
    {
        try
        {
            var payload = new
            {
                eventName = "GIVEAWAY_CLAIM",
                prize = state.Prize,
                winner = new
                {
                    displayName = winner.DisplayName,
                    tickets = winner.Tickets,
                    chancePct = winner.ChancePct,
                    claimed = true
                },
                lang = lang
            };
            CPH.WebsocketBroadcastJson(JsonConvert.SerializeObject(payload));
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} WebSocket broadcast (GIVEAWAY_CLAIM) failed: {SanitizeLogText(ex.Message)}");
        }
        SyncDeckIndicatorButtons(state);
    }

    private void BroadcastClaimTimeoutEvent(string prize, GiveawayWinner winner, bool willAutoReroll, string lang)
    {
        try
        {
            var payload = new
            {
                eventName = "GIVEAWAY_CLAIM_TIMEOUT",
                prize = prize,
                winner = new { displayName = winner.DisplayName },
                willAutoReroll = willAutoReroll,
                lang = lang
            };
            CPH.WebsocketBroadcastJson(JsonConvert.SerializeObject(payload));
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} WebSocket broadcast (GIVEAWAY_CLAIM_TIMEOUT) failed: {SanitizeLogText(ex.Message)}");
        }
    }

    private void BroadcastHideEvent(string lang)
    {
        try
        {
            var payload = new { eventName = "GIVEAWAY_HIDE", lang = lang };
            CPH.WebsocketBroadcastJson(JsonConvert.SerializeObject(payload));
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} WebSocket broadcast (GIVEAWAY_HIDE) failed: {SanitizeLogText(ex.Message)}");
        }
    }

    // =========================================================================
    // 08 - STATE STORAGE HELPERS
    // =========================================================================
    private GiveawayState LoadStateUnsafe()
    {
        string raw = CPH.GetGlobalVar<string>(VarStateJson, true);
        if (string.IsNullOrWhiteSpace(raw))
            return new GiveawayState();

        try
        {
            GiveawayState parsed = JsonConvert.DeserializeObject<GiveawayState>(raw);
            if (parsed == null) return new GiveawayState();
            if (parsed.Participants == null) parsed.Participants = new List<GiveawayParticipant>();
            if (parsed.DrawnUserKeys == null) parsed.DrawnUserKeys = new List<string>();
            if (parsed.SentReminders == null) parsed.SentReminders = new List<int>();
            if (string.IsNullOrEmpty(parsed.Status)) parsed.Status = "IDLE";
            return parsed;
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} Corrupted state JSON reset: {SanitizeLogText(ex.Message)}");
            return new GiveawayState();
        }
    }

    private void SaveStateUnsafe(GiveawayState state)
    {
        string json = JsonConvert.SerializeObject(state, Formatting.None);
        CPH.SetGlobalVar(VarStateJson, json, true);
    }

    private GiveawayParticipant FindParticipant(GiveawayState state, string userKey)
    {
        for (int i = 0; i < state.Participants.Count; i++)
        {
            if (string.Equals(state.Participants[i].UserKey, userKey, StringComparison.OrdinalIgnoreCase))
                return state.Participants[i];
        }
        return null;
    }

    private void ComputePoolTotals(GiveawayState state, out int totalTickets, out double totalWeight)
    {
        totalTickets = 0;
        totalWeight = 0.0;
        for (int i = 0; i < state.Participants.Count; i++)
        {
            totalTickets += state.Participants[i].Tickets;
            totalWeight += state.Participants[i].EffectiveWeight;
        }
    }

    private bool IsMatchingWinner(GiveawayWinner winner, string userId, string userLogin, string displayName)
    {
        if (!string.IsNullOrEmpty(winner.UserId) && !string.IsNullOrEmpty(userId))
            return string.Equals(winner.UserId, userId, StringComparison.OrdinalIgnoreCase);
        if (!string.IsNullOrEmpty(winner.UserLogin) && !string.IsNullOrEmpty(userLogin))
            return string.Equals(winner.UserLogin, userLogin, StringComparison.OrdinalIgnoreCase);
        return !string.IsNullOrEmpty(winner.DisplayName) && !string.IsNullOrEmpty(displayName) &&
               string.Equals(winner.DisplayName, displayName, StringComparison.OrdinalIgnoreCase);
    }

    // =========================================================================
    // 09 - GITHUB RELEASES & DEV-BRANCH DUAL-CHANNEL UPDATER (BROADCASTER-ONLY)
    // =========================================================================
    public bool CheckForUpdate()
    {
        bool ownedScope = BeginArgsScope(out Dictionary<string, object> prevArgs);
        try
        {
            EnsurePluginDirectoryAndReadmeLink();
            string lang = GetLanguage();
            SyncSettingsFromArgs(lang);
            if (!IsConfigBoolTrue("giveawayCheckForUpdates", VarCheckForUpdates, true))
                return true;

            RunUpdateCheck(lang, isManualCommand: false, channelOverride: null);
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in CheckForUpdate: {SanitizeLogText(ex.Message)}");
        }
        finally
        {
            if (ownedScope) EndArgsScope(prevArgs);
        }
        return true;
    }

    public bool CheckUpdateManual()
    {
        bool ownedScope = BeginArgsScope(out Dictionary<string, object> prevArgs);
        try
        {
            string lang = GetLanguage();
            SyncSettingsFromArgs(lang);

            string rawInput = ResolveCommandInput();
            string lowerInput = rawInput.ToLowerInvariant();
            string[] tokens = lowerInput.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length > 0 && (tokens[0] == "get" || tokens[0] == "getupdate" || tokens[0] == "download"))
            {
                ParseUpdateDownloadFlags(rawInput, out bool forceDownload, out bool fullImport, out string dlChannel);
                bool allowDowngrade = string.Equals(dlChannel, "stable", StringComparison.OrdinalIgnoreCase);
                HandleGetUpdateCommand(lang, forceDownload, fullImport, dlChannel, allowDowngrade);
                return true;
            }

            if (!HasBroadcasterPermission(out string userName))
            {
                SafeSendMessage(Msg("langMsgUpdateDenied", lang).Replace("%user%", SanitizeUserName(userName)));
                return true;
            }

            if (IsManualUpdateRateLimited())
            {
                CPH.LogInfo($"{LogTag} Manual update check throttled (cooldown active).");
                return true;
            }

            ParseUpdateDownloadFlags(rawInput, out bool _, out bool _, out string channelOverride);
            SetVar(VarLastManualUpdateIso, GetUtcNow().ToString("o", CultureInfo.InvariantCulture));
            RunUpdateCheck(lang, isManualCommand: true, channelOverride: channelOverride);
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in CheckUpdateManual: {SanitizeLogText(ex.Message)}");
        }
        finally
        {
            if (ownedScope) EndArgsScope(prevArgs);
        }
        return true;
    }

    public bool DownloadUpdate()
    {
        bool ownedScope = BeginArgsScope(out Dictionary<string, object> prevArgs);
        try
        {
            string lang = GetLanguage();
            SyncSettingsFromArgs(lang);
            ParseUpdateDownloadFlags(ResolveCommandInput(), out bool forceDownload, out bool fullImport, out string channelOverride);
            bool allowDowngrade = string.Equals(channelOverride, "stable", StringComparison.OrdinalIgnoreCase);
            HandleGetUpdateCommand(lang, forceDownload, fullImport, channelOverride, allowDowngrade);
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error in DownloadUpdate: {SanitizeLogText(ex.Message)}");
        }
        finally
        {
            if (ownedScope) EndArgsScope(prevArgs);
        }
        return true;
    }

    private string NormalizeUpdateChannel(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return DefaultUpdateChannel;
        string s = raw.Trim().ToLowerInvariant();
        if (s == "stable" || s == "release" || s == "main") return "stable";
        if (s == "dev" || s == "beta") return "dev";
        return DefaultUpdateChannel;
    }

    private string GetEffectiveUpdateChannel(string channelOverride = null)
    {
        if (!string.IsNullOrWhiteSpace(channelOverride))
            return NormalizeUpdateChannel(channelOverride);

        string argChan = GetArgString("giveawayUpdateChannel");
        if (!string.IsNullOrWhiteSpace(argChan))
            return NormalizeUpdateChannel(argChan);

        if (HasSettingsFile())
            return NormalizeUpdateChannel(LoadSettings().UpdateChannel);

        string globalChan = GetGlobalStringRaw(VarUpdateChannel);
        if (!string.IsNullOrWhiteSpace(globalChan))
            return NormalizeUpdateChannel(globalChan);

        return DefaultUpdateChannel;
    }

    private void ParseUpdateDownloadFlags(string rawInput, out bool forceDownload, out bool fullImport, out string channelOverride)
    {
        forceDownload = false;
        fullImport = false;
        channelOverride = null;
        string cleaned = StripInvisibleChatChars(rawInput, true);
        if (string.IsNullOrWhiteSpace(cleaned)) return;
        string[] parts = cleaned.ToLowerInvariant().Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            string p = parts[i];
            if (p == "force") forceDownload = true;
            else if (p == "full" || p == "all" || p == "init" || p == "initial") fullImport = true;
            else if (p == "stable" || p == "dev") channelOverride = p;
        }
    }

    private class UpdateCheckResult
    {
        public bool Success;
        public string Channel = DefaultUpdateChannel;
        public bool UpdateAvailable;
        public string LatestVersion = "";
        public string DisplayVersion = "";
        public string RefForRaw = "";
        public string FolderName = "";
        public string ReleaseUrl = "";
        public string ShortSha = "";
        public string ErrorMessage = "";
    }

    private UpdateCheckResult QueryUpdateInfo(string channelOverride = null)
    {
        string channel = GetEffectiveUpdateChannel(channelOverride);
        var res = new UpdateCheckResult { Channel = channel };

        try
        {
            if (channel == "dev")
            {
                string json = FetchLatestReleaseJson(GitHubDevCommitUrl, UpdateCheckTimeoutMs);
                if (string.IsNullOrEmpty(json))
                {
                    res.ErrorMessage = "Keine Antwort von GitHub (dev-Branch).";
                    return res;
                }

                JObject obj = JObject.Parse(json);
                string fullSha = obj["sha"] != null ? obj["sha"].ToString().Trim() : "";
                if (!IsSafeCommitSha(fullSha))
                {
                    res.ErrorMessage = "Ungültige Commit-SHA vom dev-Branch erhalten: '" + SanitizeLogText(fullSha) + "'.";
                    return res;
                }

                string shortSha = fullSha.Substring(0, 7).ToLowerInvariant();
                string htmlUrl = ValidateReleaseUrl(obj["html_url"] != null ? obj["html_url"].ToString().Trim() : "");
                if (htmlUrl == GitHubReleasesFallbackUrl)
                    htmlUrl = GitHubDevBranchUrl;

                string installedSha = GetGlobalStringRaw(VarInstalledDevSha).Trim().ToLowerInvariant(); installedSha = ResolveInstalledDevShaWithFolderFallback(installedSha);
                bool updateAvailable = string.IsNullOrEmpty(installedSha) ||
                                       !string.Equals(installedSha, shortSha, StringComparison.OrdinalIgnoreCase);

                res.Success = true;
                res.UpdateAvailable = updateAvailable;
                res.LatestVersion = "dev-" + shortSha;
                res.DisplayVersion = ScriptVersion + " (" + shortSha + ")";
                res.RefForRaw = "dev";
                res.FolderName = "dev-" + shortSha;
                res.ShortSha = shortSha;
                res.ReleaseUrl = htmlUrl;

                SetVar(VarScriptVersion, ScriptVersion);
                SetVar(VarLatestDevSha, shortSha);
                SetVar(VarLatestVersion, "dev-" + shortSha);
                SetVar(VarUpdateAvailable, updateAvailable ? "true" : "false");
                SetVar(VarLastUpdateCheckIso, GetUtcNow().ToString("o", CultureInfo.InvariantCulture));
                return res;
            }
            else
            {
                string json = FetchLatestReleaseJson(GitHubLatestReleaseUrl, UpdateCheckTimeoutMs);
                if (string.IsNullOrEmpty(json))
                {
                    res.ErrorMessage = "Keine Antwort von GitHub Releases.";
                    return res;
                }

                JObject obj = JObject.Parse(json);
                string tagName = obj["tag_name"] != null ? obj["tag_name"].ToString().Trim() : "";
                string releaseUrl = ValidateReleaseUrl(obj["html_url"] != null ? obj["html_url"].ToString().Trim() : "");
                string cleanLatest = NormalizeVersionString(tagName);

                if (!IsSafeTagName(tagName) || !IsSafeCleanVersion(cleanLatest))
                {
                    res.ErrorMessage = "Ungültiges tag_name '" + SanitizeLogText(tagName) + "'.";
                    return res;
                }

                bool updateAvailable = IsNewerVersion(ScriptVersion, tagName);

                res.Success = true;
                res.UpdateAvailable = updateAvailable;
                res.LatestVersion = cleanLatest;
                res.DisplayVersion = cleanLatest;
                res.RefForRaw = tagName;
                res.FolderName = cleanLatest;
                res.ReleaseUrl = releaseUrl;

                SetVar(VarScriptVersion, ScriptVersion);
                SetVar(VarLatestVersion, cleanLatest);
                SetVar(VarUpdateAvailable, updateAvailable ? "true" : "false");
                SetVar(VarLastUpdateCheckIso, GetUtcNow().ToString("o", CultureInfo.InvariantCulture));
                return res;
            }
        }
        catch (Exception ex)
        {
            res.ErrorMessage = SanitizeLogText(ex.Message);
            return res;
        }
    }

    private class UpdateDownloadResult
    {
        public bool Success;
        public bool UpToDate;
        public bool CopiedToClipboard;
        public string Channel = DefaultUpdateChannel;
        public string FilePath = "";
        public string DisplayVersion = "";
        public string ReleaseUrl = "";
        public string ErrorMessage = "";
    }

    private UpdateDownloadResult ExecuteUpdateDownload(bool forceDownload, bool fullImport, string channelOverride, bool allowDowngrade)
    {
        var dl = new UpdateDownloadResult();
        UpdateCheckResult info = QueryUpdateInfo(channelOverride);
        dl.Channel = info.Channel;
        if (!info.Success)
        {
            dl.ErrorMessage = info.ErrorMessage;
            return dl;
        }

        dl.DisplayVersion = info.DisplayVersion;
        dl.ReleaseUrl = info.ReleaseUrl;

        if (!info.UpdateAvailable && !forceDownload && !allowDowngrade)
        {
            dl.UpToDate = true;
            return dl;
        }

        if (!StrictUpdateFolderNameRegex.IsMatch(info.FolderName))
        {
            dl.ErrorMessage = "Unsicherer Update-Ordnername.";
            return dl;
        }

        string targetFileKind = fullImport ? "import" : "update";
        string rawUrl = string.Format(CultureInfo.InvariantCulture, GitHubRawFileUrlTemplate, Uri.EscapeDataString(info.RefForRaw), targetFileKind + ".sb");
        string importContent = DownloadImportString(rawUrl, UpdateDownloadTimeoutMs);

        if (string.IsNullOrEmpty(importContent) && !fullImport)
        {
            CPH.LogInfo($"{LogTag} No update.sb found for {SanitizeLogText(info.RefForRaw)}, falling back to full import.sb.");
            targetFileKind = "import";
            rawUrl = string.Format(CultureInfo.InvariantCulture, GitHubRawFileUrlTemplate, Uri.EscapeDataString(info.RefForRaw), "import.sb");
            importContent = DownloadImportString(rawUrl, UpdateDownloadTimeoutMs);
        }

        if (string.IsNullOrEmpty(importContent))
        {
            dl.ErrorMessage = "Download von " + targetFileKind + ".sb fehlgeschlagen.";
            return dl;
        }

        importContent = importContent.Trim();
        if (!ValidateStreamerBotImportPayload(importContent, out string validationError))
        {
            dl.ErrorMessage = "Integritätsprüfung fehlgeschlagen: " + validationError;
            return dl;
        }

        if (RequireSha256Verification)
        {
            string shaFileName = targetFileKind == "update" ? "update.sb" : "import.sb";
            string sumsUrl = string.Format(CultureInfo.InvariantCulture, GitHubRawFileUrlTemplate, Uri.EscapeDataString(info.RefForRaw), Sha256SumsFileName);
            string sumsContent = DownloadImportString(sumsUrl, UpdateCheckTimeoutMs);
            if (!VerifyPayloadSha256(importContent, shaFileName, sumsContent, out string shaError))
            {
                dl.ErrorMessage = "SHA-256-Prüfung fehlgeschlagen: " + shaError;
                return dl;
            }
        }

        EnsurePluginDirectoryAndReadmeLink();

        string updatesBaseDir = Path.GetFullPath(GetUpdateOutputDirectory());
        string versionDir = Path.GetFullPath(GetUpdateVersionDirectory(info.FolderName));
        string updatesBasePrefix = updatesBaseDir.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
            ? updatesBaseDir
            : updatesBaseDir + Path.DirectorySeparatorChar;
        if (!versionDir.StartsWith(updatesBasePrefix, StringComparison.OrdinalIgnoreCase))
        {
            dl.ErrorMessage = "Zielordner außerhalb des Update-Verzeichnisses.";
            return dl;
        }

        Directory.CreateDirectory(versionDir);
        string fileName = targetFileKind == "update" ? "update.sb" : "import.sb";
        string filePath = Path.GetFullPath(Path.Combine(versionDir, fileName));

        string expectedPrefix = versionDir.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
            ? versionDir
            : versionDir + Path.DirectorySeparatorChar;
        if (!filePath.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase))
        {
            dl.ErrorMessage = "Zieldateipfad außerhalb des Versions-Verzeichnisses.";
            return dl;
        }

        File.WriteAllText(filePath, importContent, Encoding.ASCII);

        if (info.Channel == "dev" && info.FolderName.StartsWith("dev-", StringComparison.OrdinalIgnoreCase))
        {
            SetVar(VarInstalledDevSha, info.FolderName.Substring(4));
        }

        dl.CopiedToClipboard = TryCopyToClipboard(importContent);
        dl.FilePath = filePath;
        dl.Success = true;
        CPH.LogInfo($"{LogTag} Downloaded v{info.DisplayVersion} {targetFileKind}.sb to '{SanitizeLogText(filePath)}' (clipboard: {dl.CopiedToClipboard}).");
        return dl;
    }

    private void HandleGetUpdateCommand(string lang, bool forceDownload, bool fullImport = false, string channelOverride = null, bool allowDowngrade = false)
    {
        if (!HasBroadcasterPermission(out string userName))
        {
            SafeSendMessage(Msg("langMsgUpdateDownloadDenied", lang).Replace("%user%", SanitizeUserName(userName)));
            return;
        }

        string displayLatest = ScriptVersion;
        try
        {
            UpdateDownloadResult dl = ExecuteUpdateDownload(forceDownload, fullImport, channelOverride, allowDowngrade);
            if (!string.IsNullOrEmpty(dl.DisplayVersion))
                displayLatest = dl.DisplayVersion;

            if (dl.UpToDate)
            {
                SafeSendMessage(Msg("langMsgUpdateUpToDate", lang)
                    .Replace("%currentVersion%", ScriptVersion)
                    .Replace("%latestVersion%", displayLatest)
                    .Replace("%url%", dl.ReleaseUrl));
                return;
            }

            if (!dl.Success)
            {
                CPH.LogError($"{LogTag} Update download failed: {SanitizeLogText(dl.ErrorMessage)}");
                SafeSendMessage(Msg("langMsgUpdateDownloadFailed", lang)
                    .Replace("%latestVersion%", displayLatest)
                    .Replace("%currentVersion%", ScriptVersion));
                return;
            }

            string templateKey = dl.CopiedToClipboard ? "langMsgUpdateDownloadSuccess" : "langMsgUpdateDownloadFileOnly";
            string safePath = FormatChatSafePath(dl.FilePath, false);
            string downloadMsg = Msg(templateKey, lang)
                .Replace("%latestVersion%", displayLatest)
                .Replace("%currentVersion%", ScriptVersion)
                .Replace("%url%", dl.ReleaseUrl);
            downloadMsg = FormatTemplateWithFallback(downloadMsg, "%filePath%", safePath, " (" + safePath + ")");
            SafeSendMessage(downloadMsg);
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Update download error: {SanitizeLogText(ex.Message)}");
            SafeSendMessage(Msg("langMsgUpdateDownloadFailed", lang)
                .Replace("%latestVersion%", displayLatest)
                .Replace("%currentVersion%", ScriptVersion));
        }
    }

    private void TryRunScheduledUpdateCheck(string lang)
    {
        try
        {
            if (!IsConfigBoolTrue("giveawayCheckForUpdates", VarCheckForUpdates, true))
                return;

            string rawLastCheck = GetGlobalStringRaw(VarLastUpdateCheckIso);
            if (TryParseIsoUtc(rawLastCheck, out DateTime lastCheckUtc))
            {
                if ((GetUtcNow() - lastCheckUtc).TotalHours < UpdateCheckIntervalHours)
                    return;
            }

            RunUpdateCheck(lang, isManualCommand: false, channelOverride: null);
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} Scheduled update check skipped: {SanitizeLogText(ex.Message)}");
        }
    }

    private void RunUpdateCheck(string lang, bool isManualCommand, string channelOverride = null)
    {
        SetVar(VarScriptVersion, ScriptVersion);
        SetVar(VarLastUpdateCheckIso, GetUtcNow().ToString("o", CultureInfo.InvariantCulture));

        try
        {
            UpdateCheckResult info = QueryUpdateInfo(channelOverride);
            if (!info.Success)
            {
                CPH.LogWarn($"{LogTag} Update check failed ({SanitizeLogText(info.ErrorMessage)}). Current: v{ScriptVersion}");
                if (isManualCommand)
                    SafeSendMessage(Msg("langMsgUpdateCheckFailed", lang).Replace("%currentVersion%", ScriptVersion));
                return;
            }

            if (info.UpdateAvailable)
            {
                CPH.LogWarn($"{LogTag} Update available ({info.Channel})! Current: v{ScriptVersion} -> Latest: v{info.DisplayVersion} | {info.ReleaseUrl}");
                if (isManualCommand || IsConfigBoolTrue("giveawayUpdateNotifyChat", VarUpdateNotifyChat, true))
                {
                    string updateMsg = Msg("langMsgUpdateAvailable", lang)
                        .Replace("%currentVersion%", ScriptVersion)
                        .Replace("%latestVersion%", info.DisplayVersion);
                    updateMsg = FormatTemplateWithFallback(updateMsg, "%url%", info.ReleaseUrl, " | " + info.ReleaseUrl);
                    SafeSendMessage(updateMsg);
                }
            }
            else
            {
                CPH.LogInfo($"{LogTag} Up to date ({info.Channel}, v{ScriptVersion}, latest: v{info.DisplayVersion}).");
                if (isManualCommand)
                {
                    SafeSendMessage(Msg("langMsgUpdateUpToDate", lang)
                        .Replace("%currentVersion%", ScriptVersion)
                        .Replace("%latestVersion%", info.DisplayVersion)
                        .Replace("%url%", info.ReleaseUrl));
                }
            }
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} Update check failed: {SanitizeLogText(ex.Message)}");
            if (isManualCommand)
                SafeSendMessage(Msg("langMsgUpdateCheckFailed", lang).Replace("%currentVersion%", ScriptVersion));
        }
    }

    // =========================================================================
    // 10 - PERMISSIONS (STREAMER.BOT TWITCH BROADCASTER-SAFE) & SECURITY HELPERS
    // =========================================================================
    private bool IsCurrentUserBroadcaster()
    {
        if (IsArgTrue("isFromSharedChatGuest"))
            return false;

        if (IsArgTrue("isBroadcaster") || IsArgTrue("isOwner") || IsArgTrue("isChannelOwner"))
            return true;

        string role = GetArgString("role");
        if (role == "4" || string.Equals(role, "broadcaster", StringComparison.OrdinalIgnoreCase))
            return true;

        string userId = GetArgString("userId");
        string userLogin = GetArgString("userName");
        string userDisplay = GetArgString("user");
        string effectiveLogin = !string.IsNullOrEmpty(userLogin) ? userLogin : userDisplay;

        string bcId = GetArgString("broadcastUserId");
        string bcLogin = GetArgString("broadcastUserName");
        string bcDisplay = GetArgString("broadcastUser");

        if (!string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(bcId))
            return string.Equals(userId, bcId, StringComparison.OrdinalIgnoreCase);

        if (!string.IsNullOrEmpty(effectiveLogin) && !string.IsNullOrEmpty(bcLogin))
            return string.Equals(effectiveLogin, bcLogin, StringComparison.OrdinalIgnoreCase);

        if (!string.IsNullOrEmpty(userDisplay) && !string.IsNullOrEmpty(bcDisplay))
            return string.Equals(userDisplay, bcDisplay, StringComparison.OrdinalIgnoreCase);

        return IsConnectedTwitchBroadcaster(userId, effectiveLogin, userDisplay);
    }

    private bool IsTwitchOrWhisperSource()
    {
        string source = GetArgString("commandSource").ToLowerInvariant();
        return string.IsNullOrEmpty(source) ||
               source == "twitch" ||
               source == "twitchwhisper" ||
               source == "whisper" ||
               source.Contains("twitch");
    }

    protected virtual bool IsConnectedTwitchBroadcaster(string userId, string userLogin, string userDisplay)
    {
        try
        {
            if (!IsTwitchOrWhisperSource())
                return false;

            var bc = CPH.TwitchGetBroadcaster();
            if (bc == null)
                return false;

            if (!string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(bc.UserId))
                return string.Equals(userId, bc.UserId, StringComparison.OrdinalIgnoreCase);

            if (!string.IsNullOrEmpty(userLogin) && !string.IsNullOrEmpty(bc.UserLogin))
                return string.Equals(userLogin, bc.UserLogin, StringComparison.OrdinalIgnoreCase);

            if (!string.IsNullOrEmpty(userDisplay) && !string.IsNullOrEmpty(bc.UserName))
                return string.Equals(userDisplay, bc.UserName, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} TwitchGetBroadcaster fallback failed: {SanitizeLogText(ex.Message)}");
        }
        return false;
    }

    private bool IsCurrentUserMod()
    {
        if (IsArgTrue("isFromSharedChatGuest"))
            return false;

        if (IsArgTrue("isMod") || IsArgTrue("isModerator"))
            return true;

        string role = GetArgString("role");
        if (role == "3" ||
            string.Equals(role, "moderator", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(role, "mod", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // Twitch Whisper fallback: Whisper events do NOT carry chat badges (%isModerator% / %role% are absent).
        // Verify channel moderator status directly against Streamer.bot's Twitch user cache/API.
        string userId = GetArgString("userId");
        string userLogin = GetArgString("userName");
        if (string.IsNullOrEmpty(userLogin)) userLogin = GetArgString("user");
        return IsConnectedTwitchModerator(userId, userLogin);
    }

    protected virtual bool IsConnectedTwitchModerator(string userId, string userLogin)
    {
        try
        {
            if (!IsTwitchOrWhisperSource())
                return false;

            if (!string.IsNullOrEmpty(userId))
            {
                var info = CPH.TwitchGetUserInfoById(userId);
                if (info != null)
                    return info.IsModerator;
            }

            if (!string.IsNullOrEmpty(userLogin))
            {
                var info = CPH.TwitchGetUserInfoByLogin(userLogin);
                if (info != null)
                    return info.IsModerator;
            }
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} Twitch moderator lookup fallback failed: {SanitizeLogText(ex.Message)}");
        }
        return false;
    }

    private string StripSurroundingQuotes(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        string s = raw.Trim();
        if (s.Length >= 2)
        {
            char first = s[0];
            char last = s[s.Length - 1];
            if ((first == '"' && last == '"') ||
                (first == '\'' && last == '\'') ||
                (first == '\u201E' && last == '\u201C') ||
                (first == '\u201C' && last == '\u201D'))
            {
                return s.Substring(1, s.Length - 2).Trim();
            }
        }
        return s;
    }

    private bool HasBroadcasterPermission(out string userName)
    {
        string userId = GetArgString("userId");
        userName = GetArgString("user");
        if (string.IsNullOrEmpty(userName)) userName = GetArgString("userName");
        bool isDirectEditorTest = string.IsNullOrEmpty(userId) && string.IsNullOrEmpty(userName);
        if (string.IsNullOrEmpty(userName)) userName = "User";
        return IsCurrentUserBroadcaster() || isDirectEditorTest;
    }

    private bool HasAdminPermission(out string userName)
    {
        string userId = GetArgString("userId");
        userName = GetArgString("user");
        if (string.IsNullOrEmpty(userName)) userName = GetArgString("userName");
        bool isDirectEditorTest = string.IsNullOrEmpty(userId) && string.IsNullOrEmpty(userName);
        if (string.IsNullOrEmpty(userName)) userName = "User";
        return IsCurrentUserBroadcaster() || IsCurrentUserMod() || isDirectEditorTest;
    }

    protected virtual DateTime GetUtcNow() { return DateTime.UtcNow; }

    protected virtual string FetchLatestReleaseJson(string apiUrl, int timeoutMs)
    {
        return HttpGetBounded(apiUrl, "api.github.com", "application/vnd.github+json", timeoutMs, MaxReleaseJsonBytes);
    }

    protected virtual string FetchChangelogJson(string apiUrl, int timeoutMs)
    {
        return HttpGetBounded(apiUrl, "api.github.com", "application/vnd.github+json", timeoutMs, MaxChangelogJsonBytes);
    }

    protected virtual string DownloadImportString(string rawUrl, int timeoutMs)
    {
        return HttpGetBounded(rawUrl, "raw.githubusercontent.com", "text/plain", timeoutMs, MaxImportDownloadBytes);
    }

    protected virtual string GetBaseDirectory()
    {
        return AppDomain.CurrentDomain.BaseDirectory;
    }

    protected virtual string GetPluginRootDirectory()
    {
        return Path.Combine(Path.Combine(GetBaseDirectory(), PluginsRootFolderName), GitHubRepoName);
    }

    protected virtual string GetUpdateOutputDirectory()
    {
        return Path.Combine(GetPluginRootDirectory(), PluginUpdatesFolderName);
    }

    protected virtual string GetUpdateVersionDirectory(string folderName)
    {
        return Path.Combine(GetUpdateOutputDirectory(), folderName);
    }

    protected virtual string GetDataDirectory()
    {
        return Path.Combine(GetPluginRootDirectory(), PluginDataFolderName);
    }

    protected virtual string GetSettingsBackupsDirectory()
    {
        return Path.Combine(GetDataDirectory(), PluginBackupsFolderName);
    }

    protected virtual string GetSettingsFilePath()
    {
        return Path.Combine(GetDataDirectory(), PluginSettingsFileName);
    }

    protected virtual bool HasSettingsFile()
    {
        try { return File.Exists(GetSettingsFilePath()); }
        catch { return false; }
    }

    // Windows DPAPI (ProtectedData, CurrentUser scope) via Reflection so no extra .sb DLL reference is required.
    // Remains backwards-compatible with manually created plaintext secret files.
    private const string DpapiSecretPrefix = "dpapi:";

    private static bool ResolveProtectedDataTypes(out Type pdType, out Type scopeType)
    {
        pdType = Type.GetType("System.Security.Cryptography.ProtectedData, System.Security, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", false)
            ?? Type.GetType("System.Security.Cryptography.ProtectedData, System.Security.Cryptography.ProtectedData", false)
            ?? Type.GetType("System.Security.Cryptography.ProtectedData, System.Security", false);
        scopeType = Type.GetType("System.Security.Cryptography.DataProtectionScope, System.Security, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", false)
            ?? Type.GetType("System.Security.Cryptography.DataProtectionScope, System.Security.Cryptography.ProtectedData", false)
            ?? Type.GetType("System.Security.Cryptography.DataProtectionScope, System.Security", false);
        if (pdType == null || scopeType == null)
        {
            try
            {
                System.Reflection.Assembly asm = System.Reflection.Assembly.Load("System.Security, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a");
                if (asm != null)
                {
                    pdType = asm.GetType("System.Security.Cryptography.ProtectedData", false);
                    scopeType = asm.GetType("System.Security.Cryptography.DataProtectionScope", false);
                }
            }
            catch { }
        }
        return pdType != null && scopeType != null;
    }

    private static bool TryProtectSecretDpapi(string plainText, out string protectedText)
    {
        protectedText = null;
        try
        {
            if (!ResolveProtectedDataTypes(out Type pdType, out Type scopeType))
                return false;

            object currentUserScope = Enum.Parse(scopeType, "CurrentUser");
            var method = pdType.GetMethod("Protect", new Type[] { typeof(byte[]), typeof(byte[]), scopeType });
            if (method == null)
                return false;

            byte[] plainBytes = new UTF8Encoding(false).GetBytes(plainText);
            byte[] cipherBytes = (byte[])method.Invoke(null, new object[] { plainBytes, null, currentUserScope });
            if (cipherBytes == null || cipherBytes.Length == 0)
                return false;

            protectedText = DpapiSecretPrefix + Convert.ToBase64String(cipherBytes);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool TryUnprotectSecretDpapi(string storedText, out string plainText)
    {
        plainText = null;
        try
        {
            if (string.IsNullOrEmpty(storedText) || !storedText.StartsWith(DpapiSecretPrefix, StringComparison.Ordinal))
                return false;

            if (!ResolveProtectedDataTypes(out Type pdType, out Type scopeType))
                return false;

            object currentUserScope = Enum.Parse(scopeType, "CurrentUser");
            var method = pdType.GetMethod("Unprotect", new Type[] { typeof(byte[]), typeof(byte[]), scopeType });
            if (method == null)
                return false;

            byte[] cipherBytes = Convert.FromBase64String(storedText.Substring(DpapiSecretPrefix.Length).Trim());
            byte[] plainBytes = (byte[])method.Invoke(null, new object[] { cipherBytes, null, currentUserScope });
            if (plainBytes == null)
                return false;

            plainText = new UTF8Encoding(false).GetString(plainBytes);
            return true;
        }
        catch
        {
            return false;
        }
    }

    protected string ReadSecretFile(string fileName)
    {
        try
        {
            string safeName = Path.GetFileName(fileName ?? "");
            if (string.IsNullOrEmpty(safeName)) return "";
            string path = Path.Combine(GetDataDirectory(), safeName);
            if (!File.Exists(path)) return "";
            string raw = StripControlChars(File.ReadAllText(path, Encoding.UTF8)).Trim();
            if (raw.StartsWith(DpapiSecretPrefix, StringComparison.Ordinal))
            {
                return TryUnprotectSecretDpapi(raw, out string decrypted)
                    ? StripControlChars(decrypted).Trim()
                    : "";
            }
            if (!string.IsNullOrEmpty(raw))
            {
                // Auto-migrate legacy plaintext secret file to Windows DPAPI (best-effort)
                try { SaveSecretFile(safeName, raw); } catch { }
            }
            return raw;
        }
        catch
        {
            return "";
        }
    }

    protected bool SaveSecretFile(string fileName, string secretValue)
    {
        try
        {
            string safeName = Path.GetFileName(fileName ?? "");
            if (string.IsNullOrEmpty(safeName)) return false;
            string dataDir = GetDataDirectory();
            Directory.CreateDirectory(dataDir);
            string path = Path.Combine(dataDir, safeName);
            string cleaned = StripControlChars(secretValue ?? "").Trim();
            if (string.IsNullOrEmpty(cleaned))
            {
                if (File.Exists(path)) File.Delete(path);
                return true;
            }
            if (!TryProtectSecretDpapi(cleaned, out string toWrite) || string.IsNullOrEmpty(toWrite) || !toWrite.StartsWith(DpapiSecretPrefix, StringComparison.Ordinal))
            {
                CPH.LogWarn($"{LogTag} DPAPI nicht verfügbar - Secret wurde NICHT gespeichert (kein Klartext-Fallback).");
                return false;
            }
            string tmpPath = path + ".tmp";
            File.WriteAllText(tmpPath, toWrite, new UTF8Encoding(false));
            if (File.Exists(path))
                File.Replace(tmpPath, path, null);
            else
                File.Move(tmpPath, path);
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} Failed to save secret file: {SanitizeLogText(ex.Message)}");
            return false;
        }
    }

    private void EnsurePluginDirectoryAndReadmeLink()
    {
        try
        {
            string pluginRoot = Path.GetFullPath(GetPluginRootDirectory());
            Directory.CreateDirectory(pluginRoot);

            string lnkPath = Path.Combine(pluginRoot, PluginReadmeLinkFileName);
            if (File.Exists(lnkPath))
                return;

            if (TryCreatePluginReadmeShortcut(pluginRoot, GitHubRepoUrl))
                return;

            string urlFallbackPath = Path.Combine(pluginRoot, PluginReadmeUrlFallbackFileName);
            if (!File.Exists(urlFallbackPath))
            {
                string content = "[InternetShortcut]\r\nURL=" + GitHubRepoUrl + "\r\n";
                File.WriteAllText(urlFallbackPath, content, new UTF8Encoding(false));
            }
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} Could not create plugin readme link: {SanitizeLogText(ex.Message)}");
        }
    }

    protected virtual bool TryCreatePluginReadmeShortcut(string pluginRoot, string repoUrl)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(pluginRoot) || string.IsNullOrWhiteSpace(repoUrl))
                return false;
            if (!repoUrl.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase))
                return false;

            string lnkPath = Path.Combine(pluginRoot, PluginReadmeLinkFileName);
            string systemDir = Environment.GetFolderPath(Environment.SpecialFolder.System);
            if (string.IsNullOrEmpty(systemDir))
                return false;

            string psPath = Path.Combine(Path.Combine(Path.Combine(systemDir, "WindowsPowerShell"), "v1.0"), "powershell.exe");
            if (!File.Exists(psPath))
                return false;

            var startInfo = new ProcessStartInfo
            {
                FileName = psPath,
                Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"$w = New-Object -ComObject WScript.Shell; $s = $w.CreateShortcut($env:SBOT_LNK_PATH); $s.TargetPath = Join-Path $env:SystemRoot 'explorer.exe'; $s.Arguments = $env:SBOT_LNK_URL; $s.Description = $env:SBOT_LNK_URL; $s.Save()\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            startInfo.EnvironmentVariables["SBOT_LNK_PATH"] = lnkPath;
            startInfo.EnvironmentVariables["SBOT_LNK_URL"] = repoUrl;

            using (var process = Process.Start(startInfo))
            {
                if (process == null)
                    return false;
                if (!process.WaitForExit(3000))
                {
                    try { process.Kill(); } catch { }
                    return false;
                }
                return process.ExitCode == 0 && File.Exists(lnkPath);
            }
        }
        catch
        {
            return false;
        }
    }

    protected virtual string GetOptionalGitHubToken()
    {
        string fileToken = ReadSecretFile(GitHubTokenFileName);
        if (!string.IsNullOrEmpty(fileToken))
            return fileToken;

        try
        {
            string envToken = Environment.GetEnvironmentVariable(GitHubTokenEnvVar);
            string cleaned = StripControlChars(envToken).Trim();
            if (!string.IsNullOrEmpty(cleaned)) return cleaned;
        }
        catch { }

        return "";
    }

    protected virtual bool TryCopyToClipboard(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;
        try
        {
            string systemDir = Environment.GetFolderPath(Environment.SpecialFolder.System);
            string clipPath = !string.IsNullOrEmpty(systemDir) ? Path.Combine(systemDir, "clip.exe") : "clip.exe";
            if (!File.Exists(clipPath)) return false;

            var startInfo = new ProcessStartInfo
            {
                FileName = clipPath,
                UseShellExecute = false,
                RedirectStandardInput = true,
                CreateNoWindow = true
            };
            using (var process = Process.Start(startInfo))
            {
                if (process == null) return false;
                using (StreamWriter writer = process.StandardInput) { writer.Write(text); }
                if (!process.WaitForExit(3000))
                {
                    try { process.Kill(); } catch { }
                    return false;
                }
                return process.ExitCode == 0;
            }
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} Clipboard copy failed: {SanitizeLogText(ex.Message)}");
            return false;
        }
    }

    private string HttpGetBounded(string url, string expectedHost, string acceptHeader, int timeoutMs, int maxBytes)
    {
        string token = "";
        try
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri parsedUri) ||
                !string.Equals(parsedUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(parsedUri.Host, expectedHost, StringComparison.OrdinalIgnoreCase))
            {
                CPH.LogError($"{LogTag} Blocked unexpected URL/host: '{SanitizeLogText(url)}'");
                return null;
            }

            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }

            var request = (HttpWebRequest)WebRequest.Create(parsedUri);
            request.Method = "GET";
            if (!string.IsNullOrEmpty(acceptHeader)) request.Accept = acceptHeader;
            request.UserAgent = "Streamer.bot-" + GitHubRepoName + "/" + ScriptVersion;
            request.Timeout = timeoutMs;
            request.ReadWriteTimeout = timeoutMs;

            if (string.Equals(parsedUri.Host, "api.github.com", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(parsedUri.Host, "raw.githubusercontent.com", StringComparison.OrdinalIgnoreCase))
            {
                token = GetOptionalGitHubToken();
                if (!string.IsNullOrEmpty(token))
                    request.Headers["Authorization"] = "Bearer " + token;
            }

            using (var response = (HttpWebResponse)request.GetResponse())
            {
                Uri finalUri = response.ResponseUri;
                if (finalUri == null ||
                    !string.Equals(finalUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
                    (!string.Equals(finalUri.Host, expectedHost, StringComparison.OrdinalIgnoreCase) &&
                     !finalUri.Host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase)))
                {
                    CPH.LogError($"{LogTag} Blocked unexpected HTTP redirect target.");
                    return null;
                }

                using (var responseStream = response.GetResponseStream())
                {
                    return responseStream == null ? "" : ReadStreamBoundedUtf8(responseStream, maxBytes);
                }
            }
        }
        catch (WebException wex)
        {
            LogGitHubTokenHint(wex, !string.IsNullOrEmpty(token));
            CPH.LogWarn($"{LogTag} HTTP GET failed for '{expectedHost}': {SanitizeLogText(wex.Message)}");
            return null;
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} HTTP GET failed for '{expectedHost}': {SanitizeLogText(ex.Message)}");
            return null;
        }
    }

    private void LogGitHubTokenHint(WebException wex, bool hasToken)
    {
        var resp = wex.Response as HttpWebResponse;
        if (resp == null) return;
        HttpStatusCode code = resp.StatusCode;
        if (code != HttpStatusCode.NotFound && code != HttpStatusCode.Unauthorized && code != HttpStatusCode.Forbidden)
            return;

        string expectedPath = Path.Combine(GetDataDirectory(), GitHubTokenFileName);
        if (!hasToken)
        {
            CPH.LogWarn($"{LogTag} GitHub returned HTTP {(int)code}. If '{GitHubRepoOwner}/{GitHubRepoName}' is a private repository, place a Fine-Grained PAT (Contents: Read-only) in '{SanitizeLogText(expectedPath)}' or set env var '{GitHubTokenEnvVar}'.");
        }
        else
        {
            CPH.LogWarn($"{LogTag} GitHub returned HTTP {(int)code} with a token present. Verify the Fine-Grained PAT in '{SanitizeLogText(expectedPath)}' (or '{GitHubTokenEnvVar}') is not expired and has Contents: Read-only access to '{GitHubRepoOwner}/{GitHubRepoName}'.");
        }
    }

    private string ReadStreamBoundedUtf8(Stream stream, int maxBytes)
    {
        using (var ms = new MemoryStream())
        {
            byte[] buffer = new byte[8192];
            int totalRead = 0;
            int read;
            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
            {
                totalRead += read;
                if (totalRead > maxBytes)
                    throw new InvalidOperationException("HTTP response exceeded maximum allowed size.");
                ms.Write(buffer, 0, read);
            }
            return Encoding.UTF8.GetString(ms.ToArray());
        }
    }

    private bool VerifyPayloadSha256(string payloadText, string expectedFileName, string sha256SumsContent, out string error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(sha256SumsContent))
        {
            error = "SHA256SUMS fehlt oder konnte nicht geladen werden.";
            return false;
        }

        string expectedHash = null;
        string[] lines = sha256SumsContent.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                continue;

            int sep = line.IndexOfAny(new char[] { ' ', '\t' });
            if (sep <= 0)
                continue;

            string hashPart = line.Substring(0, sep).Trim().ToLowerInvariant();
            string namePart = line.Substring(sep).Trim().TrimStart('*');
            if (string.Equals(Path.GetFileName(namePart), expectedFileName, StringComparison.OrdinalIgnoreCase) &&
                hashPart.Length == 64)
            {
                expectedHash = hashPart;
                break;
            }
        }

        if (string.IsNullOrEmpty(expectedHash))
        {
            error = "Kein SHA-256-Eintrag für '" + expectedFileName + "' in SHA256SUMS gefunden.";
            return false;
        }

        using (var sha = SHA256.Create())
        {
            Func<string, string> computeHex = delegate (string txt)
            {
                byte[] h = sha.ComputeHash(new UTF8Encoding(false).GetBytes(txt ?? ""));
                var hex = new StringBuilder(64);
                for (int i = 0; i < h.Length; i++)
                    hex.Append(h[i].ToString("x2", CultureInfo.InvariantCulture));
                return hex.ToString();
            };
            string rawPayload = payloadText ?? "";
            string actualHash = computeHex(rawPayload);
            bool matched = string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase);
            if (!matched && !rawPayload.EndsWith("\n", StringComparison.Ordinal))
                matched = string.Equals(computeHex(rawPayload + "\n"), expectedHash, StringComparison.OrdinalIgnoreCase);
            if (!matched)
            {
                string trimmedPayload = rawPayload.Trim();
                if (trimmedPayload.Length != rawPayload.Length)
                    matched = string.Equals(computeHex(trimmedPayload), expectedHash, StringComparison.OrdinalIgnoreCase);
            }

            if (!matched)
            {
                error = "Hash-Abweichung für '" + expectedFileName + "' (erwartet: " + expectedHash.Substring(0, 12) + "..., erhalten: " + actualHash.Substring(0, 12) + "...).";
                return false;
            }
        }
        return true;
    }

    private bool ValidateStreamerBotImportPayload(string importContent, out string error)
    {
        error = null;
        if (string.IsNullOrEmpty(importContent) || !importContent.StartsWith("U0JBRR", StringComparison.Ordinal))
        {
            error = "Missing Streamer.bot SBAE header.";
            return false;
        }
        if (importContent.Length > MaxImportDownloadBytes)
        {
            error = "Import string exceeds maximum allowed length.";
            return false;
        }
        try
        {
            byte[] rawBytes = Convert.FromBase64String(importContent);
            if (rawBytes.Length < 14 ||
                rawBytes[0] != (byte)'S' || rawBytes[1] != (byte)'B' ||
                rawBytes[2] != (byte)'A' || rawBytes[3] != (byte)'E' ||
                rawBytes[4] != 0x1F || rawBytes[5] != 0x8B)
            {
                error = "Invalid SBAE/GZip binary header.";
                return false;
            }
            string jsonText;
            using (var inputMs = new MemoryStream(rawBytes, 4, rawBytes.Length - 4))
            using (var gzip = new GZipStream(inputMs, CompressionMode.Decompress))
            {
                jsonText = ReadStreamBoundedUtf8(gzip, MaxImportDecompressedBytes);
            }
            JObject parsed = JObject.Parse(jsonText);
            if (parsed["version"] == null || parsed["meta"] == null || parsed["data"] == null)
            {
                error = "Decompressed JSON missing required 'version', 'meta', or 'data' fields.";
                return false;
            }
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private string ValidateReleaseUrl(string rawUrl)
    {
        if (!string.IsNullOrEmpty(rawUrl) &&
            rawUrl.StartsWith(GitHubReleaseUrlPrefix, StringComparison.OrdinalIgnoreCase) &&
            Uri.TryCreate(rawUrl, UriKind.Absolute, out Uri uri) &&
            string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return rawUrl;
        }
        return GitHubReleasesFallbackUrl;
    }

    private bool IsSafeTagName(string tagName)
    {
        return !string.IsNullOrEmpty(tagName) && tagName.Length <= 32 && StrictTagNameRegex.IsMatch(tagName);
    }

    private bool IsSafeCleanVersion(string cleanVersion)
    {
        return !string.IsNullOrEmpty(cleanVersion) && cleanVersion.Length <= 24 && StrictCleanVersionRegex.IsMatch(cleanVersion);
    }

    private bool IsSafeCommitSha(string sha)
    {
        return !string.IsNullOrEmpty(sha) && sha.Length <= 64 && StrictCommitShaRegex.IsMatch(sha);
    }

    private bool IsManualUpdateRateLimited()
    {
        string raw = GetGlobalStringRaw(VarLastManualUpdateIso);
        if (TryParseIsoUtc(raw, out DateTime lastUtc))
        {
            double delta = (GetUtcNow() - lastUtc).TotalSeconds;
            return delta >= 0 && delta < ManualUpdateCooldownSeconds;
        }
        return false;
    }

    private string NormalizeVersionString(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        string s = raw.Trim();
        if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(1);
        int idx = s.IndexOfAny(new char[] { '-', '+' });
        if (idx >= 0) s = s.Substring(0, idx);
        return s.Trim();
    }

    private bool IsNewerVersion(string currentRaw, string latestRaw)
    {
        if (!Version.TryParse(NormalizeVersionString(currentRaw), out Version cur) ||
            !Version.TryParse(NormalizeVersionString(latestRaw), out Version lat))
        {
            return false;
        }
        if (lat > cur) return true;
        if (lat == cur)
        {
            bool currentIsPre = !string.IsNullOrEmpty(currentRaw) && currentRaw.IndexOf("-", StringComparison.Ordinal) >= 0;
            bool latestIsPre = !string.IsNullOrEmpty(latestRaw) && latestRaw.IndexOf("-", StringComparison.Ordinal) >= 0;
            if (currentIsPre && !latestIsPre) return true;
        }
        return false;
    }

    private string FormatTemplateWithFallback(string template, string placeholder, string value, string fallbackSuffix)
    {
        if (string.IsNullOrEmpty(template)) return value ?? "";
        if (!string.IsNullOrEmpty(placeholder) && template.IndexOf(placeholder, StringComparison.Ordinal) >= 0)
            return template.Replace(placeholder, value ?? "");
        if (!string.IsNullOrEmpty(value))
            return template + (fallbackSuffix ?? "");
        return template;
    }

    private static bool ParseBoolLoose(string raw, bool defaultValue)
    {
        if (string.IsNullOrWhiteSpace(raw)) return defaultValue;
        string s = raw.Trim().ToLowerInvariant();
        if (s == "true" || s == "1" || s == "yes" || s == "ja" || s == "on") return true;
        if (s == "false" || s == "0" || s == "no" || s == "nein" || s == "off") return false;
        return defaultValue;
    }

    private string FormatChatSafePath(string fullPath, bool isDirectory)
    {
        if (string.IsNullOrWhiteSpace(fullPath)) return isDirectory ? ".\\" : "";
        try
        {
            string normalizedTarget = Path.GetFullPath(fullPath).TrimEnd('\\', '/');
            string baseDirRaw = GetBaseDirectory();
            if (!string.IsNullOrWhiteSpace(baseDirRaw))
            {
                string baseDir = Path.GetFullPath(baseDirRaw).TrimEnd('\\', '/');
                string basePrefix = baseDir + Path.DirectorySeparatorChar;
                if (normalizedTarget.StartsWith(basePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    string rel = normalizedTarget.Substring(basePrefix.Length).Replace('/', '\\').Trim('\\');
                    string baseFolderName = Path.GetFileName(baseDir);
                    string combined = !string.IsNullOrEmpty(baseFolderName) ? ".\\" + baseFolderName + "\\" + rel : ".\\" + rel;
                    return isDirectory ? combined + "\\" : combined;
                }
            }
            if (isDirectory)
            {
                string leaf = Path.GetFileName(normalizedTarget);
                return !string.IsNullOrEmpty(leaf) ? ".\\" + leaf + "\\" : ".\\";
            }
            string fileName = Path.GetFileName(normalizedTarget);
            string parentDir = Path.GetDirectoryName(normalizedTarget);
            string parentName = !string.IsNullOrEmpty(parentDir) ? Path.GetFileName(parentDir.TrimEnd('\\', '/')) : "";
            return !string.IsNullOrEmpty(parentName) && !string.IsNullOrEmpty(fileName)
                ? ".\\" + parentName + "\\" + fileName
                : (!string.IsNullOrEmpty(fileName) ? ".\\" + fileName : ".\\");
        }
        catch
        {
            return isDirectory ? ".\\" + PluginsRootFolderName + "\\" + GitHubRepoName + "\\" : "update.sb";
        }
    }

    private void SafeSendMessage(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        string sanitized = StripControlChars(message).Trim();
        if (string.IsNullOrEmpty(sanitized)) return;
        if (sanitized.StartsWith("/", StringComparison.Ordinal) || sanitized.StartsWith(".", StringComparison.Ordinal))
            sanitized = LogTag + " " + sanitized;
        if (sanitized.Length > MaxChatMessageLength)
            sanitized = sanitized.Substring(0, MaxChatMessageLength);
        try { CPH.SendMessage(sanitized, true); }
        catch (Exception ex) { CPH.LogWarn($"{LogTag} SendMessage failed: {SanitizeLogText(ex.Message)}"); }
    }

    private string StripControlChars(string input)
    {
        if (string.IsNullOrEmpty(input)) return "";
        var sb = new StringBuilder(input.Length);
        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];
            if (c == '\r' || c == '\n' || c == '\t') sb.Append(' ');
            else if (!char.IsControl(c)) sb.Append(c);
        }
        return sb.ToString();
    }

    private static string StripInvisibleChatChars(string input, bool stripZwj)
    {
        if (string.IsNullOrEmpty(input)) return "";
        var sb = new StringBuilder(input.Length);
        for (int i = 0; i < input.Length; i++)
        {
            if (char.IsSurrogatePair(input, i))
            {
                int cp = char.ConvertToUtf32(input, i);
                // Strip 7TV / Chatterino Unicode Tag chars (U+E0000..U+E007F),
                // Variation Selectors Supplement (U+E0100..U+E01EF), and Format/Control codepoints.
                UnicodeCategory cat = CharUnicodeInfo.GetUnicodeCategory(input, i);
                if ((cp >= 0xE0000 && cp <= 0xE007F) ||
                    (cp >= 0xE0100 && cp <= 0xE01EF) ||
                    cat == UnicodeCategory.Format ||
                    cat == UnicodeCategory.Control)
                {
                    i++;
                    continue;
                }
                sb.Append(input[i]);
                sb.Append(input[i + 1]);
                i++;
                continue;
            }

            char c = input[i];
            if (c == '\r' || c == '\n' || c == '\t' ||
                c == '\u00A0' || c == '\u202F' || c == '\u3000' ||
                (c >= '\u2000' && c <= '\u200A'))
            {
                sb.Append(' ');
                continue;
            }

            // Strip invisible format/padding chars injected by 7TV, Chatterino, BTTV, or copy-paste
            if (c == '\u034F' || c == '\u061C' || c == '\u180E' ||
                c == '\u200B' || c == '\u200C' || c == '\u200E' || c == '\u200F' ||
                c == '\uFEFF' || (c >= '\u2060' && c <= '\u206F') ||
                (stripZwj && c == '\u200D') ||
                char.IsControl(c))
            {
                continue;
            }

            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.Format && (stripZwj || c != '\u200D'))
                continue;

            sb.Append(c);
        }
        return sb.ToString();
    }

    private string StripLeadingCommandPrefix(string text, string commandTrigger, bool stripAnyLeadingBangToken)
    {
        if (string.IsNullOrEmpty(text)) return "";
        string trimmed = text.Trim();
        if (string.IsNullOrEmpty(trimmed)) return "";

        if (!string.IsNullOrEmpty(commandTrigger))
        {
            string cleanCmd = StripInvisibleChatChars(commandTrigger, true).Trim();
            if (!string.IsNullOrEmpty(cleanCmd) &&
                trimmed.StartsWith(cleanCmd, StringComparison.OrdinalIgnoreCase) &&
                (trimmed.Length == cleanCmd.Length || trimmed[cleanCmd.Length] == ' ' || trimmed[cleanCmd.Length] == '\t'))
            {
                return trimmed.Substring(cleanCmd.Length).Trim();
            }
        }

        if (stripAnyLeadingBangToken && (trimmed[0] == '!' || trimmed[0] == '/'))
        {
            int spaceIdx = trimmed.IndexOfAny(new char[] { ' ', '\t' });
            return spaceIdx < 0 ? "" : trimmed.Substring(spaceIdx + 1).Trim();
        }

        return trimmed;
    }

    private string ResolveCommandInput()
    {
        string commandTrigger = GetArgString("command");

        string rawInput = StripInvisibleChatChars(GetArgString("rawInput"), false).Trim();
        if (!string.IsNullOrEmpty(rawInput))
            return StripLeadingCommandPrefix(rawInput, commandTrigger, false);

        string message = StripInvisibleChatChars(GetArgString("message"), false).Trim();
        if (!string.IsNullOrEmpty(message))
            return StripLeadingCommandPrefix(message, commandTrigger, true);

        var parts = new List<string>();
        for (int i = 0; i < 10; i++)
        {
            string token = StripInvisibleChatChars(GetArgString("input" + i.ToString(CultureInfo.InvariantCulture)), false).Trim();
            if (string.IsNullOrEmpty(token)) break;
            parts.Add(token);
        }

        if (parts.Count > 0)
            return StripLeadingCommandPrefix(string.Join(" ", parts.ToArray()), commandTrigger, false);

        return "";
    }

    private string SanitizeLogText(string input)
    {
        if (string.IsNullOrEmpty(input)) return "";
        string cleaned = StripControlChars(input);
        return cleaned.Length > 300 ? cleaned.Substring(0, 300) + "..." : cleaned;
    }

    private string SanitizeUserName(string userName)
    {
        string cleaned = StripControlChars(userName).Trim();
        if (string.IsNullOrEmpty(cleaned)) return "User";
        return cleaned.Length > 64 ? cleaned.Substring(0, 64) : cleaned;
    }

    private string SanitizePrize(string raw)
    {
        string cleaned = StripInvisibleChatChars(raw, false).Trim();
        if (string.IsNullOrEmpty(cleaned)) return "Mystery Prize";
        return cleaned.Length > MaxPrizeLength ? cleaned.Substring(0, MaxPrizeLength) : cleaned;
    }

    private string SanitizeLabel(string raw, string fallback)
    {
        string cleaned = StripControlChars(raw).Trim();
        if (string.IsNullOrEmpty(cleaned)) return fallback;
        return cleaned.Length > 32 ? cleaned.Substring(0, 32) : cleaned;
    }

    // =========================================================================
    // 11 - ARGUMENT, CONFIG & FORMATTING HELPERS
    // =========================================================================
    private bool BeginArgsScope(out Dictionary<string, object> previous)
    {
        previous = _threadArgs;
        if (_threadArgs != null)
            return false;

        var snap = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        for (int attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                IDictionary<string, object> src = args;
                if (src != null)
                {
                    snap.Clear();
                    foreach (KeyValuePair<string, object> kvp in src)
                    {
                        if (!string.IsNullOrEmpty(kvp.Key))
                            snap[kvp.Key] = kvp.Value;
                    }
                }
                break;
            }
            catch
            {
                // Retry once if Streamer.bot concurrently mutated the shared args dictionary
            }
        }

        _threadArgs = snap;
        return true;
    }

    private void EndArgsScope(Dictionary<string, object> previous)
    {
        _threadArgs = previous;
    }

    private bool TryGetScopedArg(string key, out object value)
    {
        value = null;
        if (string.IsNullOrEmpty(key))
            return false;

        Dictionary<string, object> scoped = _threadArgs;
        if (scoped != null)
            return scoped.TryGetValue(key, out value) && value != null;

        try
        {
            IDictionary<string, object> src = args;
            if (src != null)
            {
                if (src.TryGetValue(key, out object directObj) && directObj != null)
                {
                    value = directObj;
                    return true;
                }
                foreach (KeyValuePair<string, object> kvp in src)
                {
                    if (string.Equals(kvp.Key, key, StringComparison.OrdinalIgnoreCase) && kvp.Value != null)
                    {
                        value = kvp.Value;
                        return true;
                    }
                }
            }
        }
        catch { }

        if (CPH.TryGetArg(key, out object cphObj) && cphObj != null)
        {
            value = cphObj;
            return true;
        }
        return false;
    }

    private void SetVar(string key, string value)
    {
        string normalized = value ?? "";
        string existing = CPH.GetGlobalVar<string>(key, true);
        if (existing != null && string.Equals(existing, normalized, StringComparison.Ordinal))
            return;
        CPH.SetGlobalVar(key, normalized, true);
    }

    private string GetArgString(string key)
    {
        return GetArgStringRaw(key).Trim();
    }

    private string GetArgStringRaw(string key)
    {
        if (TryGetScopedArg(key, out object val) && val != null)
            return val.ToString();
        return "";
    }

    private int GetArgIntOrZero(string key)
    {
        if (TryGetScopedArg(key, out object val) && val != null)
        {
            if (val is int iv) return iv;
            if (val is long lv && lv >= int.MinValue && lv <= int.MaxValue) return (int)lv;
            string s = val.ToString().Trim();
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                return parsed;
        }
        return 0;
    }

    private bool IsArgTrue(string key)
    {
        return TryGetArgBool(key, out bool b) && b;
    }

    private bool TryGetArgBool(string key, out bool result)
    {
        if (TryGetScopedArg(key, out object val) && val != null)
        {
            if (val is bool boolVal)
            {
                result = boolVal;
                return true;
            }
            string s = val.ToString().Trim().ToLowerInvariant();
            if (s == "true" || s == "1" || s == "yes" || s == "ja" || s == "on") { result = true; return true; }
            if (s == "false" || s == "0" || s == "no" || s == "nein" || s == "off") { result = false; return true; }
        }
        result = false;
        return false;
    }

    private string GetGlobalStringRaw(string key)
    {
        string val = CPH.GetGlobalVar<string>(key, true);
        return string.IsNullOrEmpty(val) ? "" : val.Trim();
    }

    private string GetGlobalStringPreserveSpaces(string key)
    {
        string val = CPH.GetGlobalVar<string>(key, true);
        return string.IsNullOrEmpty(val) ? "" : val;
    }

    private bool IsConfigBoolTrue(string argName, string globalVarName, bool defaultValue)
    {
        if (TryGetArgBool(argName, out bool argBool))
        {
            SetVar(globalVarName, argBool ? "true" : "false");
            return argBool;
        }
        if (HasSettingsFile() && TryGetSettingValueByGlobalVar(LoadSettings(), globalVarName, out string jsonRaw))
        {
            return ParseBoolLoose(jsonRaw, defaultValue);
        }
        string globalRaw = GetGlobalStringRaw(globalVarName);
        if (!string.IsNullOrEmpty(globalRaw))
        {
            string s = globalRaw.ToLowerInvariant();
            if (s == "true" || s == "1" || s == "yes" || s == "ja" || s == "on") return true;
            if (s == "false" || s == "0" || s == "no" || s == "nein" || s == "off") return false;
        }
        return defaultValue;
    }

    private string GetConfigString(string argName, string globalVarName, string defaultValue)
    {
        string argVal = GetArgString(argName);
        if (!string.IsNullOrEmpty(argVal))
        {
            SetVar(globalVarName, argVal);
            return argVal;
        }
        if (HasSettingsFile() && TryGetSettingValueByGlobalVar(LoadSettings(), globalVarName, out string jsonVal))
        {
            return jsonVal ?? "";
        }
        string globalVal = GetGlobalStringRaw(globalVarName);
        return !string.IsNullOrEmpty(globalVal) ? globalVal : defaultValue;
    }

    private int GetConfigInt(string argName, string globalVarName, int defaultValue, int minVal, int maxVal)
    {
        string argRaw = GetArgString(argName);
        if (!string.IsNullOrEmpty(argRaw) && int.TryParse(argRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int argParsed))
        {
            int clamped = ClampInt(argParsed, minVal, maxVal);
            SetVar(globalVarName, clamped.ToString(CultureInfo.InvariantCulture));
            return clamped;
        }
        if (HasSettingsFile() && TryGetSettingValueByGlobalVar(LoadSettings(), globalVarName, out string jsonRaw))
        {
            if (!string.IsNullOrEmpty(jsonRaw) && int.TryParse(jsonRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int jParsed))
                return ClampInt(jParsed, minVal, maxVal);
        }
        string globalRaw = GetGlobalStringRaw(globalVarName);
        if (!string.IsNullOrEmpty(globalRaw) && int.TryParse(globalRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int gParsed))
        {
            return ClampInt(gParsed, minVal, maxVal);
        }
        return ClampInt(defaultValue, minVal, maxVal);
    }

    private double GetConfigDouble(string argName, string globalVarName, double defaultValue, double minVal, double maxVal)
    {
        string argRaw = GetArgString(argName);
        if (!string.IsNullOrEmpty(argRaw) && TryParseInvariantDouble(argRaw, out double argParsed))
        {
            double clamped = ClampDouble(argParsed, minVal, maxVal);
            SetVar(globalVarName, clamped.ToString(CultureInfo.InvariantCulture));
            return clamped;
        }
        if (HasSettingsFile() && TryGetSettingValueByGlobalVar(LoadSettings(), globalVarName, out string jsonRaw))
        {
            if (!string.IsNullOrEmpty(jsonRaw) && TryParseInvariantDouble(jsonRaw, out double jParsed))
                return ClampDouble(jParsed, minVal, maxVal);
        }
        string globalRaw = GetGlobalStringRaw(globalVarName);
        if (!string.IsNullOrEmpty(globalRaw) && TryParseInvariantDouble(globalRaw, out double gParsed))
        {
            return ClampDouble(gParsed, minVal, maxVal);
        }
        return ClampDouble(defaultValue, minVal, maxVal);
    }

    private bool TryParseInvariantDouble(string raw, out double val)
    {
        val = 0;
        if (string.IsNullOrWhiteSpace(raw)) return false;
        string normalized = raw.Trim().Replace(',', '.');
        return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out val) && !double.IsNaN(val) && !double.IsInfinity(val);
    }

    private int ClampInt(int v, int minVal, int maxVal)
    {
        if (v < minVal) return minVal;
        if (v > maxVal) return maxVal;
        return v;
    }

    private double ClampDouble(double v, double minVal, double maxVal)
    {
        if (v < minVal) return minVal;
        if (v > maxVal) return maxVal;
        return v;
    }

    private bool TryParseIsoUtc(string raw, out DateTime utcTime)
    {
        if (!string.IsNullOrWhiteSpace(raw) &&
            DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out utcTime))
        {
            return true;
        }
        utcTime = DateTime.MinValue;
        return false;
    }

    private string DetectPlatform()
    {
        string src = GetArgString("commandSource").ToLowerInvariant();
        if (string.IsNullOrEmpty(src)) src = GetArgString("userType").ToLowerInvariant();
        if (string.IsNullOrEmpty(src)) src = GetArgString("broadcastUserType").ToLowerInvariant();
        if (src.Contains("youtube")) return "youtube";
        if (src.Contains("kick")) return "kick";
        return "twitch";
    }

    private string BuildUserKey(string platform, string userId, string userLogin)
    {
        string idPart = !string.IsNullOrEmpty(userId) ? userId.Trim().ToLowerInvariant() : userLogin.Trim().ToLowerInvariant();
        return platform + ":" + idPart;
    }

    private string NormalizeCurrencySystem(string raw)
    {
        string s = (raw ?? "").Trim().ToLowerInvariant();
        if (s == "none" || s == "free" || s == "off") return "none";
        if (s == "streamelements" || s == "se") return "streamelements";
        return "uservar";
    }

    private string NormalizeMultiplierMode(string raw)
    {
        string s = (raw ?? "").Trim().ToLowerInvariant();
        return s == "stack" || s == "multiply" ? "stack" : "highest";
    }

    private string NormalizeCommandToken(string raw, string fallback)
    {
        string s = StripControlChars(raw).Trim();
        if (string.IsNullOrEmpty(s)) return fallback;
        int sp = s.IndexOf(' ');
        if (sp > 0) s = s.Substring(0, sp);
        return s;
    }

    private string NormalizeTargetLogin(string raw)
    {
        string s = StripControlChars(raw).Trim().TrimStart('@').ToLowerInvariant();
        int sp = s.IndexOf(' ');
        if (sp > 0) s = s.Substring(0, sp);
        return s;
    }

    private Dictionary<string, bool> ParseCsvSet(string raw)
    {
        var dict = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(raw)) return dict;
        string[] parts = raw.Split(new char[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            string item = parts[i].Trim().TrimStart('@').ToLowerInvariant();
            if (!string.IsNullOrEmpty(item)) dict[item] = true;
        }
        return dict;
    }

    private List<int> ParseReminderSeconds()
    {
        var result = new List<int>();
        string raw = GetConfigString("giveawayReminderSeconds", VarReminderSeconds, "60,10");
        if (string.IsNullOrWhiteSpace(raw)) return result;
        string[] parts = raw.Split(new char[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            if (int.TryParse(parts[i].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int s) && s > 0 && s <= 3600)
                result.Add(s);
        }
        result.Sort((a, b) => b.CompareTo(a)); // descending (e.g. 60, 10)
        return result;
    }

    private string FormatDurationShort(int totalSeconds)
    {
        if (totalSeconds < 0) totalSeconds = 0;
        int mins = totalSeconds / 60;
        int secs = totalSeconds % 60;
        if (mins > 0 && secs > 0) return mins.ToString(CultureInfo.InvariantCulture) + "m " + secs.ToString(CultureInfo.InvariantCulture) + "s";
        if (mins > 0) return mins.ToString(CultureInfo.InvariantCulture) + "m";
        return secs.ToString(CultureInfo.InvariantCulture) + "s";
    }

    private string FormatFollowRequirement(int totalMinutes)
    {
        if (totalMinutes >= 1440 && totalMinutes % 1440 == 0)
            return (totalMinutes / 1440).ToString(CultureInfo.InvariantCulture) + "d";
        if (totalMinutes >= 60 && totalMinutes % 60 == 0)
            return (totalMinutes / 60).ToString(CultureInfo.InvariantCulture) + "h";
        return totalMinutes.ToString(CultureInfo.InvariantCulture) + "m";
    }

    private string FormatMultiplier(double mult)
    {
        return mult.ToString("0.##", CultureInfo.InvariantCulture) + "x";
    }

    // =========================================================================
    // 12 - MULTILINGUAL SYSTEM (8 LANGUAGES + CUSTOM)
    // =========================================================================
    protected virtual string GetOsCultureName()
    {
        try
        {
            var ui = CultureInfo.CurrentUICulture;
            if (ui != null && !string.IsNullOrEmpty(ui.Name)) return ui.Name;
            var inst = CultureInfo.InstalledUICulture;
            if (inst != null && !string.IsNullOrEmpty(inst.Name)) return inst.Name;
        }
        catch { }
        return "en";
    }

    protected string DetectSystemLanguage()
    {
        string raw = (GetOsCultureName() ?? "").Trim().ToLowerInvariant().Replace("_", "-");
        if (string.IsNullOrEmpty(raw)) return "en";
        if (raw == "de" || raw.StartsWith("de-")) return "de";
        if (raw == "en" || raw.StartsWith("en-")) return "en";
        if (raw == "es" || raw.StartsWith("es-")) return "es";
        if (raw == "fr" || raw.StartsWith("fr-")) return "fr";
        if (raw == "pt" || raw.StartsWith("pt-")) return "pt-br";
        if (raw == "tr" || raw.StartsWith("tr-")) return "tr";
        if (raw == "nl" || raw.StartsWith("nl-")) return "nl";
        if (raw == "pl" || raw.StartsWith("pl-")) return "pl";
        return "en";
    }

    protected string ResolveGuiLanguage(string lang)
    {
        string normalized = NormalizeLanguage(lang);
        return normalized == "custom" ? "en" : normalized;
    }

    private static int GetGuiLangIndex(string lang)
    {
        if (string.IsNullOrEmpty(lang)) return 1;
        switch (lang.Trim().ToLowerInvariant())
        {
            case "de": return 0;
            case "en": return 1;
            case "es": return 2;
            case "fr": return 3;
            case "pt-br": return 4;
            case "tr": return 5;
            case "nl": return 6;
            case "pl": return 7;
            default: return 1;
        }
    }

    // [0]=de, [1]=en, [2]=es, [3]=fr, [4]=pt-br, [5]=tr, [6]=nl, [7]=pl
    private static readonly Dictionary<string, string[]> GuiTexts = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["hdr_title"] = new[] { "🎁 Giveaway System Settings", "🎁 Giveaway System Settings", "🎁 Ajustes de Giveaway", "🎁 Paramètres Giveaway", "🎁 Configurações Giveaway", "🎁 Çekiliş Ayarları", "🎁 Giveaway Instellingen", "🎁 Ustawienia Giveaway" },
        ["hdr_chan_dev"] = new[] { "CHANNEL: DEV", "CHANNEL: DEV", "CANAL: DEV", "CANAL : DEV", "CANAL: DEV", "KANAL: DEV", "KANAAL: DEV", "KANAŁ: DEV" },
        ["hdr_chan_stable"] = new[] { "CHANNEL: STABLE", "CHANNEL: STABLE", "CANAL: STABLE", "CANAL : STABLE", "CANAL: STABLE", "KANAL: STABLE", "KANAAL: STABLE", "KANAŁ: STABLE" },
        ["nav_0"] = new[] { "1. Giveaway & Tickets", "1. Giveaway & Tickets", "1. Sorteo y Boletos", "1. Giveaway & Tickets", "1. Sorteio e Tickets", "1. Çekiliş ve Biletler", "1. Giveaway & Tickets", "1. Giveaway i Losy" },
        ["nav_1"] = new[] { "2. Währung & Kriterien", "2. Currency & Eligibility", "2. Moneda y Criterios", "2. Monnaie & Critères", "2. Moeda e Critérios", "2. Para Birimi ve Kriterler", "2. Valuta & Criteria", "2. Waluta i Kryteria" },
        ["nav_2"] = new[] { "3. Sprache & Texte", "3. Language & Texts", "3. Idioma y Textos", "3. Langue & Textes", "3. Idioma e Textos", "3. Dil ve Metinler", "3. Taal & Teksten", "3. Język i Teksty" },
        ["nav_3"] = new[] { "4. Update & Kanal", "4. Update & Channel", "4. Actualización y Canal", "4. Mise à jour & Canal", "4. Atualização e Canal", "4. Güncelleme ve Kanal", "4. Update & Kanaal", "4. Aktualizacja i Kanał" },
        ["nav_4"] = new[] { "5. System & Status", "5. System & Status", "5. Sistema y Estado", "5. Système & Statut", "5. Sistema e Status", "5. Sistem ve Durum", "5. Systeem & Status", "5. System i Status" },
        ["nav_5"] = new[] { "6. Changelog", "6. Changelog", "6. Historial", "6. Changelog", "6. Changelog", "6. Değişiklikler", "6. Changelog", "6. Zmiany" },
        ["btn_defaults"] = new[] { "↺ Standardwerte", "↺ Defaults", "↺ Predeterminados", "↺ Par défaut", "↺ Padrões", "↺ Varsayılanlar", "↺ Standaard", "↺ Domyślne" },
        ["btn_close"] = new[] { "Schließen", "Close", "Cerrar", "Fermer", "Fechar", "Kapat", "Sluiten", "Zamknij" },
        ["btn_save"] = new[] { "💾 Speichern", "💾 Save", "💾 Guardar", "💾 Enregistrer", "💾 Salvar", "💾 Kaydet", "💾 Opslaan", "💾 Zapisz" },
        ["status_ready"] = new[] { "Bereit  •  {0}", "Ready  •  {0}", "Listo  •  {0}", "Prêt  •  {0}", "Pronto  •  {0}", "Hazır  •  {0}", "Gereed  •  {0}", "Gotowe  •  {0}" },
        ["status_saved"] = new[] { "Gespeichert (+ Backup erstellt)  •  {0}", "Saved (+ backup created)  •  {0}", "Guardado (+ copia creada)  •  {0}", "Enregistré (+ sauvegarde créée)  •  {0}", "Salvo (+ backup criado)  •  {0}", "Kaydedildi (+ yedek oluşturuldu)  •  {0}", "Opgeslagen (+ back-up gemaakt)  •  {0}", "Zapisano (+ utworzono kopię)  •  {0}" },
        ["status_defaults_loaded"] = new[] { "Standardwerte geladen — zum Übernehmen auf 'Speichern' klicken.", "Defaults loaded — click 'Save' to apply.", "Valores predeterminados cargados — haz clic en 'Guardar'.", "Valeurs par défaut chargées — cliquez sur 'Enregistrer'.", "Padrões carregados — clique em 'Salvar' para aplicar.", "Varsayılanlar yüklendi — uygulamak için 'Kaydet'e tıklayın.", "Standaardwaarden geladen — klik op 'Opslaan' om toe te passen.", "Załadowano domyślne — kliknij 'Zapisz', aby zastosować." },
        ["msg_defaults_title"] = new[] { "Standardwerte", "Defaults", "Valores predeterminados", "Valeurs par défaut", "Padrões", "Varsayılanlar", "Standaardwaarden", "Wartości domyślne" },
        ["msg_defaults_confirm"] = new[] { "Alle Einstellungen auf Standardwerte zurücksetzen? (Wird erst mit 'Speichern' übernommen)", "Reset all settings to default values? (Applied when you click 'Save')", "¿Restablecer todos los ajustes a los valores predeterminados? (Se aplica al guardar)", "Réinitialiser tous les paramètres aux valeurs par défaut ? (Appliqué à l'enregistrement)", "Redefinir todas as configurações para os padrões? (Aplicado ao salvar)", "Tüm ayarlar varsayılanlara sıfırlansın mı? ('Kaydet' ile uygulanır)", "Alle instellingen terugzetten naar standaardwaarden? (Actief na opslaan)", "Zresetować wszystkie ustawienia do domyślnych? (Zostaną zapisane po kliknięciu Zapisz)" },
        ["subtab_general"] = new[] { "⚙️ Allgemein", "⚙️ General", "⚙️ General", "⚙️ Général", "⚙️ Geral", "⚙️ Genel", "⚙️ Algemeen", "⚙️ Ogólne" },
        ["subtab_templates"] = new[] { "📋 Vorlagen", "📋 Templates", "📋 Plantillas", "📋 Modèles", "📋 Modelos", "📋 Şablonlar", "📋 Sjablonen", "📋 Szablony" },
        ["subtab_vars"] = new[] { "🔧 Erweitert (Variablen)", "🔧 Advanced (Variables)", "🔧 Avanzado (Variables)", "🔧 Avancé (Variables)", "🔧 Avançado (Variáveis)", "🔧 Gelişmiş (Değişkenler)", "🔧 Geavanceerd (Variabelen)", "🔧 Zaawansowane (Zmienne)" },
        ["subtab_deck"] = new[] { "🎛️ Deck Sync", "🎛️ Deck Sync", "🎛️ Deck Sync", "🎛️ Deck Sync", "🎛️ Deck Sync", "🎛️ Deck Sync", "🎛️ Deck Sync", "🎛️ Deck Sync" },
        ["t1_gen_title"] = new[] { "🎁 ALLGEMEIN, TIMING & OVERLAY", "🎁 GENERAL, TIMING & OVERLAY", "🎁 GENERAL, TIEMPO Y OVERLAY", "🎁 GÉNÉRAL, MINUTERIE & OVERLAY", "🎁 GERAL, TEMPO E OVERLAY", "🎁 GENEL, ZAMANLAMA VE OVERLAY", "🎁 ALGEMEEN, TIMING & OVERLAY", "🎁 OGÓLNE, CZAS I OVERLAY" },
        ["t1_def_tpl"] = new[] { "Default-Giveaway (für !giveaway start ohne Parameter)", "Default giveaway (for !giveaway start without arguments)", "Sorteo predeterminado (para !giveaway start sin parámetros)", "Giveaway par défaut (pour !giveaway start sans paramètre)", "Sorteio padrão (para !giveaway start sem parâmetros)", "Varsayılan çekiliş (parametresiz !giveaway start için)", "Standaard giveaway (voor !giveaway start zonder parameters)", "Domyślny giveaway (dla !giveaway start bez parametrów)" },
        ["t1_def_prize"] = new[] { "Standard-Gewinnpreis", "Default prize", "Premio predeterminado", "Prix par défaut", "Prêmio padrão", "Varsayılan ödül", "Standaard prijs", "Domyślna nagroda" },
        ["t1_def_dur"] = new[] { "Standard-Dauer (Min)", "Default duration (min)", "Duración predeterminada (min)", "Durée par défaut (min)", "Duração padrão (min)", "Varsayılan süre (dk)", "Standaard duur (min)", "Domyślny czas (min)" },
        ["t1_draw_ms"] = new[] { "Ziehungsdauer (ms)", "Draw duration (ms)", "Duración del sorteo (ms)", "Durée du tirage (ms)", "Duração do sorteio (ms)", "Çekiliş süresi (ms)", "Trekkingsduur (ms)", "Czas losowania (ms)" },
        ["t1_join_cmd"] = new[] { "Teilnahme-Befehl", "Join command", "Comando de participación", "Commande de participation", "Comando de participação", "Katılım komutu", "Deelnamecommando", "Komenda dołączenia" },
        ["t1_autohide"] = new[] { "Overlay Auto-Hide (Sek.)", "Overlay auto-hide (sec)", "Ocultar overlay (seg.)", "Masquage auto overlay (s)", "Ocultar overlay (seg.)", "Overlay otomatik gizle (sn)", "Overlay auto-verbergen (sec)", "Auto-ukrywanie overlay (s)" },
        ["t1_reminders"] = new[] { "Erinnerungen (Rest-Sek., Komma-getrennt)", "Reminders (remaining sec, comma-separated)", "Recordatorios (seg. restantes, separados por coma)", "Rappels (sec. restantes, séparés par virgule)", "Lembretes (seg. restantes, separados por vírgula)", "Hatırlatıcılar (kalan sn, virgülle ayrılmış)", "Herinneringen (resterende sec, kommagescheiden)", "Przypomnienia (pozostałe sek., po przecinku)" },
        ["t1_winner_act"] = new[] { "Optionale Gewinner-Action (leer = aus)", "Optional winner action (empty = off)", "Acción opcional de ganador (vacío = desactivado)", "Action gagnant optionnelle (vide = désactivé)", "Ação opcional de vencedor (vazio = desativado)", "İsteğe bağlı kazanan eylemi (boş = kapalı)", "Optionele winnaaractie (leeg = uit)", "Opcjonalna akcja zwycięzcy (puste = wył.)" },
        ["t1_tick_id"] = new[] { "Tick-Timer GUID (Standard: Giveaway Tick Timer)", "Tick timer GUID (default: Giveaway Tick Timer)", "GUID del temporizador Tick", "GUID du timer Tick", "GUID do timer Tick", "Tick zamanlayıcı GUID", "Tick-timer GUID", "GUID timera Tick" },
        ["t1_chk_autodraw"] = new[] { "Nach Timer-Ablauf automatisch schließen & ziehen", "Automatically close & draw when timer expires", "Cerrar y sortear automáticamente al terminar el tiempo", "Fermer et tirer automatiquement à la fin du timer", "Fechar e sortear automaticamente ao fim do tempo", "Süre dolunca otomatik kapat ve çekiliş yap", "Automatisch sluiten & trekken na timer", "Automatycznie zamknij i wylosuj po czasie" },
        ["t1_chk_autoshow"] = new[] { "Overlay bei Start automatisch anzeigen", "Automatically show overlay on start", "Mostrar overlay automáticamente al iniciar", "Afficher l'overlay automatiquement au démarrage", "Mostrar overlay automaticamente ao iniciar", "Başlangıçta overlay'i otomatik göster", "Overlay automatisch tonen bij start", "Automatycznie pokaż overlay przy starcie" },
        ["t1_chk_announce"] = new[] { "Ticket-Käufe im Chat ankündigen", "Announce ticket entries in chat", "Anunciar compras de boletos en el chat", "Annoncer les participations dans le chat", "Anunciar entradas de tickets no chat", "Bilet katılımlarını sohbette duyur", "Ticket-deelnames in chat aankondigen", "Ogłaszaj zakupy losów na czacie" },
        ["t1_tickets_title"] = new[] { "🎟️ TICKETS & ROLLEN-MULTIPLIKATOREN", "🎟️ TICKETS & ROLE MULTIPLIERS", "🎟️ BOLETOS Y MULTIPLICADORES", "🎟️ TICKETS & MULTIPLICATEURS", "🎟️ TICKETS E MULTIPLICADORES", "🎟️ BİLETLER VE ROL ÇARPANLARI", "🎟️ TICKETS & ROL-MULTIPLIERS", "🎟️ LOSY I MNOŻNIKI RÓL" },
        ["t1_ticket_cost"] = new[] { "Ticket-Preis", "Ticket cost", "Costo del boleto", "Coût du ticket", "Custo do ticket", "Bilet fiyatı", "Ticketprijs", "Cena losu" },
        ["t1_min_tickets"] = new[] { "Min. Tickets", "Min. tickets", "Boletos mín.", "Tickets min.", "Tickets mín.", "Min. bilet", "Min. tickets", "Min. losów" },
        ["t1_max_tickets"] = new[] { "Max. Tickets", "Max. tickets", "Boletos máx.", "Tickets max.", "Tickets máx.", "Maks. bilet", "Max. tickets", "Maks. losów" },
        ["t1_chk_topup"] = new[] { "Nachkauf weiterer Tickets bis zum Maximum erlauben", "Allow buying additional tickets up to maximum", "Permitir comprar boletos adicionales hasta el máximo", "Autoriser l'achat de tickets supplémentaires jusqu'au max", "Permitir compra adicional de tickets até o máximo", "Maksimuma kadar ek bilet alımına izin ver", "Bijkopen van extra tickets tot maximum toestaan", "Zezwalaj na dokupowanie losów do maksimum" },
        ["t1_sub_mult"] = new[] { "Sub-Faktor", "Sub multiplier", "Factor Sub", "Facteur Sub", "Fator Sub", "Abone çarpanı", "Sub-factor", "Mnożnik Sub" },
        ["t1_vip_mult"] = new[] { "VIP-Faktor", "VIP multiplier", "Factor VIP", "Facteur VIP", "Fator VIP", "VIP çarpanı", "VIP-factor", "Mnożnik VIP" },
        ["t1_fol_mult"] = new[] { "Follower-Faktor", "Follower multiplier", "Factor Follower", "Facteur Follower", "Fator Follower", "Takipçi çarpanı", "Follower-factor", "Mnożnik Follower" },
        ["t1_mult_mode"] = new[] { "Multiplikator-Modus", "Multiplier mode", "Modo de multiplicador", "Mode multiplicateur", "Modo multiplicador", "Çarpan modu", "Multiplier-modus", "Tryb mnożnika" },
        ["t1_claim_title"] = new[] { "⏱️ GEWINNER-CLAIM & REROLL", "⏱️ WINNER CLAIM & REROLL", "⏱️ RECLAMO DE GANADOR Y REROLL", "⏱️ RÉCLAMATION & REROLL", "⏱️ RESGATE DO VENCEDOR E REROLL", "⏱️ KAZANAN ONAYI VE YENİDEN ÇEKİLİŞ", "⏱️ WINNAAR-CLAIM & REROLL", "⏱️ ODBIÓR NAGRODY I REROLL" },
        ["t1_chk_claim"] = new[] { "Gewinner muss Preis per Befehl bestätigen", "Winner must confirm prize via command", "El ganador debe confirmar el premio por comando", "Le gagnant doit confirmer son lot par commande", "Vencedor deve confirmar o prêmio por comando", "Kazanan ödülü komutla onaylamalı", "Winnaar moet prijs bevestigen via commando", "Zwycięzca musi potwierdzić nagrodę komendą" },
        ["t1_claim_cmd"] = new[] { "Claim-Befehl", "Claim command", "Comando Claim", "Commande Claim", "Comando Claim", "Onay komutu", "Claim-commando", "Komenda Claim" },
        ["t1_claim_to"] = new[] { "Claim-Timeout (Sek.)", "Claim timeout (sec)", "Tiempo límite Claim (seg.)", "Délai Claim (sec.)", "Tempo limite Claim (seg.)", "Onay süresi (sn)", "Claim-timeout (sec)", "Limit czasu Claim (s)" },
        ["t1_chk_reroll"] = new[] { "Bei Claim-Timeout automatisch neu auslosen (Reroll)", "Automatically reroll on claim timeout", "Resortear automáticamente al vencer el tiempo de reclamo", "Relancer automatiquement si le délai expire", "Resortear automaticamente se o tempo de resgate expirar", "Onay süresi dolunca otomatik yeniden çek", "Automatisch opnieuw trekken bij claim-timeout", "Automatycznie wylosuj ponownie po czasie" },
        ["t1_tpl_title"] = new[] { "📋 GIVEAWAY-VORLAGEN", "📋 GIVEAWAY TEMPLATES", "📋 PLANTILLAS DE SORTEO", "📋 MODÈLES DE GIVEAWAY", "📋 MODELOS DE SORTEIO", "📋 ÇEKİLİŞ ŞABLONLARI", "📋 GIVEAWAY-SJABLONEN", "📋 SZABLONY GIVEAWAY" },
        ["t1_tpl_btn_add"] = new[] { "➕ Neu", "➕ New", "➕ Nuevo", "➕ Nouveau", "➕ Novo", "➕ Yeni", "➕ Nieuw", "➕ Nowy" },
        ["t1_tpl_btn_dup"] = new[] { "📋 Kopie", "📋 Copy", "📋 Copiar", "📋 Copier", "📋 Copiar", "📋 Kopyala", "📋 Kopie", "📋 Kopia" },
        ["t1_tpl_btn_def"] = new[] { "⭐ Als Default", "⭐ Set Default", "⭐ Predeterminado", "⭐ Par défaut", "⭐ Padrão", "⭐ Varsayılan", "⭐ Standaard", "⭐ Domyślny" },
        ["t1_tpl_btn_start"] = new[] { "▶ Starten", "▶ Start", "▶ Iniciar", "▶ Démarrer", "▶ Iniciar", "▶ Başlat", "▶ Starten", "▶ Start" },
        ["t1_tpl_edit_title"] = new[] { "✏️ VORLAGE BEARBEITEN", "✏️ EDIT TEMPLATE", "✏️ EDITAR PLANTILLA", "✏️ MODIFIER MODÈLE", "✏️ EDITAR MODELO", "✏️ ŞABLONU DÜZENLE", "✏️ SJABLOON BEWERKEN", "✏️ EDYTUJ SZABLON" },
        ["t1_tpl_btn_apply"] = new[] { "✅ Vorlage übernehmen", "✅ Apply Template", "✅ Aplicar plantilla", "✅ Appliquer modèle", "✅ Aplicar modelo", "✅ Şablonu Uygula", "✅ Sjabloon toepassen", "✅ Zastosuj szablon" },
        ["t2_curr_title"] = new[] { "💰 WÄHRUNGSSYSTEM & STREAMELEMENTS", "💰 CURRENCY SYSTEM & STREAMELEMENTS", "💰 SISTEMA DE MONEDA Y STREAMELEMENTS", "💰 SYSTÈME DE MONNAIE & STREAMELEMENTS", "💰 SISTEMA DE MOEDA E STREAMELEMENTS", "💰 PARA BİRİMİ VE STREAMELEMENTS", "💰 VALUTASYSTEEM & STREAMELEMENTS", "💰 SYSTEM WALUTY I STREAMELEMENTS" },
        ["t2_curr_uservar"] = new[] { "📦 Streamer.bot User-Variable (uservar)", "📦 Streamer.bot User Variable (uservar)", "📦 Variable de usuario Streamer.bot (uservar)", "📦 Variable utilisateur Streamer.bot (uservar)", "📦 Variável de usuário Streamer.bot (uservar)", "📦 Streamer.bot Kullanıcı Değişkeni (uservar)", "📦 Streamer.bot-gebruikersvariabele (uservar)", "📦 Zmienna użytkownika Streamer.bot (uservar)" },
        ["t2_curr_se"] = new[] { "☁️ StreamElements API v2 (streamelements)", "☁️ StreamElements API v2 (streamelements)", "☁️ StreamElements API v2 (streamelements)", "☁️ StreamElements API v2 (streamelements)", "☁️ StreamElements API v2 (streamelements)", "☁️ StreamElements API v2 (streamelements)", "☁️ StreamElements API v2 (streamelements)", "☁️ StreamElements API v2 (streamelements)" },
        ["t2_curr_none"] = new[] { "🎁 Kostenlos / Ohne Währung (none)", "🎁 Free / No Currency (none)", "🎁 Gratis / Sin moneda (none)", "🎁 Gratuit / Sans monnaie (none)", "🎁 Grátis / Sem moeda (none)", "🎁 Ücretsiz / Para Birimsiz (none)", "🎁 Gratis / Geen valuta (none)", "🎁 Darmowy / Bez waluty (none)" },
        ["t2_chk_refund"] = new[] { "Einsätze bei !giveaway cancel automatisch erstatten", "Automatically refund entries on !giveaway cancel", "Reembolsar automáticamente al usar !giveaway cancel", "Rembourser automatiquement lors de !giveaway cancel", "Reembolsar entradas automaticamente em !giveaway cancel", "!giveaway cancel durumunda biletleri otomatik iade et", "Inzetten automatisch terugbetalen bij !giveaway cancel", "Automatycznie zwracaj punkty przy !giveaway cancel" },
        ["t2_elig_title"] = new[] { "🛡️ TEILNAHMEKRITERIEN & AUSSCHLÜSSE", "🛡️ ELIGIBILITY & EXCLUSIONS", "🛡️ CRITERIOS Y EXCLUSIONES", "🛡️ CRITÈRES & EXCLUSIONS", "🛡️ CRITÉRIOS E EXCLUSÕES", "🛡️ KATILIM KRİTERLERİ VE HARİÇ TUTMALAR", "🛡️ DEELNAMECRITERIA & UITSLUITINGEN", "🛡️ KRYTERIA I WYKLUCZENIA" },
        ["t2_excl_groups"] = new[] { "Ausgeschlossene Gruppen (Komma-getrennt)", "Excluded groups (comma-separated)", "Grupos excluidos (separados por coma)", "Groupes exclus (séparés par virgule)", "Grupos excluídos (separados por vírgula)", "Hariç tutulan gruplar (virgülle ayrılmış)", "Uitgesloten groepen (kommagescheiden)", "Wykluczone grupy (po przecinku)" },
        ["t2_excl_users"] = new[] { "Ausgeschlossene Accounts (Komma-getrennt)", "Excluded accounts (comma-separated)", "Cuentas excluidas (separadas por coma)", "Comptes exclus (séparés par virgule)", "Contas excluídas (separadas por vírgula)", "Hariç tutulan hesaplar (virgülle ayrılmış)", "Uitgesloten accounts (kommagescheiden)", "Wykluczone konta (po przecinku)" },
        ["t2_chk_excl_bc"] = new[] { "Broadcaster von der Teilnahme ausschließen", "Exclude broadcaster from entering", "Excluir al broadcaster de participar", "Exclure le broadcaster de la participation", "Excluir o broadcaster da participação", "Yayıncıyı katılımdan hariç tut", "Broadcaster uitsluiten van deelname", "Wyklucz streamera z udziału" },
        ["t2_chk_req_fol"] = new[] { "Nur für Kanal-Follower erlauben", "Require channel follower", "Solo para seguidores del canal", "Réservé aux followers de la chaîne", "Permitir apenas seguidores do canal", "Sadece kanal takipçilerine izin ver", "Alleen voor kanaalvolgers toestaan", "Tylko dla obserwujących kanał" },
        ["t2_min_fol_days"] = new[] { "Min. Follow-Tage", "Min. follow days", "Días mín. de follow", "Jours min. de follow", "Dias mín. de follow", "Min. takip günü", "Min. volgdagen", "Min. dni obserwacji" },
        ["t2_min_fol_min"] = new[] { "Zusätzl. Follow-Minuten", "Additional follow minutes", "Minutos adicionales de follow", "Minutes de follow suppl.", "Minutos adicionais de follow", "Ek takip dakikası", "Extra volgminuten", "Dodatkowe minuty obserwacji" },
        ["t2_rank_sys"] = new[] { "MultiRank Standard-System (für !giveawayrank)", "MultiRank default system (for !giveawayrank)", "Sistema MultiRank predeterminado (!giveawayrank)", "Système MultiRank par défaut (!giveawayrank)", "Sistema MultiRank padrão (!giveawayrank)", "MultiRank varsayılan sistemi (!giveawayrank)", "MultiRank standaardsysteem (!giveawayrank)", "Domyślny system MultiRank (!giveawayrank)" },
        ["t2_rank_min"] = new[] { "MultiRank Standard-Mindestrang", "MultiRank default minimum rank", "Rango mínimo MultiRank predeterminado", "Rang minimum MultiRank par défaut", "Rank mínimo MultiRank padrão", "MultiRank varsayılan minimum rütbe", "MultiRank standaard minimumrang", "Domyślna minimalna ranga MultiRank" },
        ["var_all_cats"] = new[] { "Alle Kategorien", "All Categories", "Todas las categorías", "Toutes les catégories", "Todas as categorias", "Tüm Kategoriler", "Alle categorieën", "Wszystkie kategorie" },
        ["var_search_tip"] = new[] { "Nach Variablenname oder Beschreibung filtern", "Filter by variable name or description", "Filtrar por nombre de variable o descripción", "Filtrer par nom de variable ou description", "Filtrar por nome da variável ou descrição", "Değişken adına veya açıklamasına göre filtrele", "Filteren op variabelenaam of beschrijving", "Filtruj według nazwy zmiennej lub opisu" },
        ["var_btn_reload"] = new[] { "🔄 Live laden", "🔄 Reload Live", "🔄 Recargar", "🔄 Recharger", "🔄 Recarregar", "🔄 Yenile", "🔄 Herladen", "🔄 Odśwież" },
        ["var_list_title"] = new[] { "📋 STREAMER.BOT GLOBAL VARIABLES (LIVE)", "📋 STREAMER.BOT GLOBAL VARIABLES (LIVE)", "📋 VARIABLES GLOBALES DE STREAMER.BOT (LIVE)", "📋 VARIABLES GLOBALES STREAMER.BOT (LIVE)", "📋 VARIÁVEIS GLOBAIS DO STREAMER.BOT (LIVE)", "📋 STREAMER.BOT GENEL DEĞİŞKENLERİ (CANLI)", "📋 STREAMER.BOT GLOBALE VARIABELEN (LIVE)", "📋 ZMIENNE GLOBALNE STREAMER.BOT (LIVE)" },
        ["var_edit_title"] = new[] { "✏️ WERT KORRIGIEREN / LIVE SETZEN", "✏️ EDIT / SET LIVE VALUE", "✏️ EDITAR / ESTABLECER VALOR EN VIVO", "✏️ MODIFIER / DÉFINIR EN DIRECT", "✏️ EDITAR / DEFINIR VALOR AO VIVO", "✏️ DEĞERİ DÜZENLE / CANLI AYARLA", "✏️ WAARDE BEWERKEN / LIVE INSTELLEN", "✏️ EDYTUJ / USTAW NA ŻYWO" },
        ["var_select_hint"] = new[] { "Wähle links eine Variable aus.", "Select a variable on the left.", "Selecciona una variable a la izquierda.", "Sélectionnez une variable à gauche.", "Selecione uma variável à esquerda.", "Soldan bir değişken seçin.", "Selecteer links een variabele.", "Wybierz zmienną po lewej." },
        ["var_int_lbl"] = new[] { "Ganzzahl-Wert:", "Integer Value:", "Valor entero:", "Valeur entière :", "Valor inteiro:", "Tam Sayı Değeri:", "Geheel getal:", "Wartość całkowita:" },
        ["var_bool_lbl"] = new[] { "Status (Boolean):", "Status (Boolean):", "Estado (Booleano):", "Statut (Booléen) :", "Status (Booleano):", "Durum (Boolean):", "Status (Boolean):", "Status (Boolean):" },
        ["var_str_lbl"] = new[] { "Text-Wert:", "Text Value:", "Valor de texto:", "Valeur texte :", "Valor de texto:", "Metin Değeri:", "Tekstwaarde:", "Wartość tekstowa:" },
        ["var_btn_apply"] = new[] { "✅ Live setzen", "✅ Set Live", "✅ Aplicar", "✅ Appliquer", "✅ Aplicar", "✅ Uygula", "✅ Toepassen", "✅ Zastosuj" },
        ["var_btn_reset"] = new[] { "↺ Standard", "↺ Default", "↺ Predet.", "↺ Défaut", "↺ Padrão", "↺ Varsayılan", "↺ Standaard", "↺ Domyślna" },
        ["var_unset_tip"] = new[] { "Variable in Streamer.bot löschen (Unset)", "Delete variable in Streamer.bot (Unset)", "Eliminar variable en Streamer.bot (Unset)", "Supprimer la variable dans Streamer.bot (Unset)", "Excluir variável no Streamer.bot (Unset)", "Streamer.bot'ta değişkeni sil (Unset)", "Variabele verwijderen in Streamer.bot (Unset)", "Usuń zmienną w Streamer.bot (Unset)" },
        ["var_custom_title"] = new[] { "➕ Freie Global-Variable setzen", "➕ Set Custom Global Variable", "➕ Establecer variable global libre", "➕ Définir une variable globale libre", "➕ Definir variável global livre", "➕ Özel Genel Değişken Ayarla", "➕ Vrije globale variabele instellen", "➕ Ustaw dowolną zmienną globalną" },
        ["var_custom_apply"] = new[] { "Setzen", "Set", "Fijar", "Définir", "Definir", "Ayarla", "Instellen", "Ustaw" },
        ["lang_lbl"] = new[] { "Sprache (giveawayLanguage):", "Language (giveawayLanguage):", "Idioma (giveawayLanguage):", "Langue (giveawayLanguage) :", "Idioma (giveawayLanguage):", "Dil (giveawayLanguage):", "Taal (giveawayLanguage):", "Język (giveawayLanguage):" },
        ["lang_btn_tpl"] = new[] { "📋 Vorlage übernehmen", "📋 Copy Template", "📋 Copiar plantilla", "📋 Copier le modèle", "📋 Copiar modelo", "📋 Şablonu Kopyala", "📋 Sjabloon kopiëren", "📋 Kopiuj szablon" },
        ["lang_btn_reset"] = new[] { "↺ Custom-Texte leeren", "↺ Clear Custom Texts", "↺ Limpiar textos custom", "↺ Effacer textes custom", "↺ Limpar textos custom", "↺ Özel Metinleri Temizle", "↺ Eigen teksten wissen", "↺ Wyczyść własne teksty" },
        ["lang_keys_title"] = new[] { "📂 NACHRICHTEN-KEYS", "📂 MESSAGE KEYS", "📂 CLAVES DE MENSAJE", "📂 CLÉS DE MESSAGE", "📂 CHAVES DE MENSAGEM", "📂 MESAJ ANAHTARLARI", "📂 BERICHTSLEUTELS", "📂 KLUCZE WIADOMOŚCI" },
        ["lang_editor_title"] = new[] { "✏️ EDITOR", "✏️ EDITOR", "✏️ EDITOR", "✏️ ÉDITEUR", "✏️ EDITOR", "✏️ DÜZENLEYİCİ", "✏️ EDITOR", "✏️ EDYTOR" },
        ["lang_placeholders_hint"] = new[] { "Klickbare Platzhalter (fügt an Cursor-Position ein):", "Clickable placeholders (inserts at cursor position):", "Marcadores clicables (inserta en el cursor):", "Variables cliquables (insère au curseur) :", "Marcadores clicáveis (insere no cursor):", "Tıklanabilir yer tutucular (imleç konumuna ekler):", "Klikbare tijdelijke aanduidingen (voegt in bij cursor):", "Klikalne znaczniki (wstawia w pozycji kursora):" },
        ["lang_preview_hdr"] = new[] { "💬 Live-Chat-Vorschau:\nBot: ", "💬 Live Chat Preview:\nBot: ", "💬 Vista previa del chat:\nBot: ", "💬 Aperçu du chat en direct :\nBot : ", "💬 Prévia do chat ao vivo:\nBot: ", "💬 Canlı Sohbet Önizlemesi:\nBot: ", "💬 Live chatvoorbeeld:\nBot: ", "💬 Podgląd czatu na żywo:\nBot: " },
        ["lang_tpl_loaded"] = new[] { "Vorlage aus '{0}' in Custom-Texte übernommen.", "Template from '{0}' copied to custom texts.", "Plantilla de '{0}' copiada a textos personalizados.", "Modèle de '{0}' copié dans les textes personnalisés.", "Modelo de '{0}' copiado para textos personalizados.", "'{0}' şablonu özel metinlere kopyalandı.", "Sjabloon van '{0}' gekopieerd naar eigen teksten.", "Szablon z '{0}' skopiowany do własnych tekstów." },
        ["lang_custom_cleared"] = new[] { "Custom-Texte geleert (Standard-Sprachtexte aktiv).", "Custom texts cleared (built-in texts active).", "Textos personalizados borrados (textos integrados activos).", "Textes personnalisés effacés (textes intégrés actifs).", "Textos personalizados limpos (textos padrão ativos).", "Özel metinler temizlendi (yerleşik metinler aktif).", "Eigen teksten gewist (standaardteksten actief).", "Wyczyszczono własne teksty (aktywne wbudowane)." },
        ["upd_chan_title"] = new[] { "📡 UPDATE-KANAL & AUTOMATIK", "📡 UPDATE CHANNEL & AUTOMATION", "📡 CANAL DE ACTUALIZACIÓN Y AUTOMATIZACIÓN", "📡 CANAL DE MISE À JOUR & AUTOMATISATION", "📡 CANAL DE ATUALIZAÇÃO E AUTOMAÇÃO", "📡 GÜNCELLEME KANALI VE OTOMASYON", "📡 UPDATEKANAAL & AUTOMATISERING", "📡 KANAŁ AKTUALIZACJI I AUTOMATYZACJA" },
        ["upd_stable_radio"] = new[] { "📦 Stable (GitHub-Releases)", "📦 Stable (GitHub Releases)", "📦 Stable (Lanzamientos de GitHub)", "📦 Stable (Releases GitHub)", "📦 Stable (Releases do GitHub)", "📦 Stable (GitHub Sürümleri)", "📦 Stable (GitHub Releases)", "📦 Stable (Wydania GitHub)" },
        ["upd_stable_hint"] = new[] { "Stabile Releases von main.", "Stable releases from main.", "Versiones estables desde main.", "Versions stables depuis main.", "Versões estáveis do branch main.", "main dalından kararlı sürümler.", "Stabiele releases van main.", "Stabilne wydania z gałęzi main." },
        ["upd_dev_radio"] = new[] { "🧪 Dev / Beta (dev-Branch)", "🧪 Dev / Beta (dev branch)", "🧪 Dev / Beta (rama dev)", "🧪 Dev / Bêta (branche dev)", "🧪 Dev / Beta (branch dev)", "🧪 Dev / Beta (dev dalı)", "🧪 Dev / Beta (dev-branch)", "🧪 Dev / Beta (gałąź dev)" },
        ["upd_dev_hint"] = new[] { "Neueste Builds direkt vom dev-Branch.", "Latest builds directly from the dev branch.", "Últimas compilaciones directamente de la rama dev.", "Dernières versions directement depuis la branche dev.", "Compilações mais recentes diretamente do branch dev.", "Doğrudan dev dalından en yeni derlemeler.", "Nieuwste builds direct van de dev-branch.", "Najnowsze kompilacje bezpośrednio z gałęzi dev." },
        ["upd_auto_chk"] = new[] { "Automatisch auf Updates prüfen (alle 24h)", "Automatically check for updates (every 24h)", "Comprobar actualizaciones automáticamente (cada 24h)", "Vérifier automatiquement les mises à jour (toutes les 24h)", "Verificar atualizações automaticamente (a cada 24h)", "Güncellemeleri otomatik kontrol et (her 24 saatte)", "Automatisch controleren op updates (elke 24u)", "Automatycznie sprawdzaj aktualizacje (co 24h)" },
        ["upd_notify_chk"] = new[] { "Bei neuem Update im Twitch-Chat benachrichtigen", "Notify in Twitch chat when an update is available", "Notificar en el chat de Twitch si hay actualización", "Notifier dans le chat Twitch en cas de mise à jour", "Notificar no chat da Twitch quando houver atualização", "Yeni güncellemede Twitch sohbetinde bildir", "Melden in Twitch-chat bij een nieuwe update", "Powiadamiaj na czacie Twitch o nowej aktualizacji" },
        ["upd_tok_title"] = new[] { "🔑 GITHUB-TOKEN (OPTIONAL, DPAPI-VERSCHLÜSSELT)", "🔑 GITHUB TOKEN (OPTIONAL, DPAPI-ENCRYPTED)", "🔑 TOKEN DE GITHUB (OPCIONAL, CIFRADO DPAPI)", "🔑 JETON GITHUB (OPTIONNEL, CHIFFRÉ DPAPI)", "🔑 TOKEN GITHUB (OPCIONAL, CRIPTOGRAFADO DPAPI)", "🔑 GITHUB TOKENİ (İSTEĞE BAĞLI, DPAPI ŞİFRELİ)", "🔑 GITHUB-TOKEN (OPTIONEEL, DPAPI-VERSLEUTELD)", "🔑 TOKEN GITHUB (OPCJONALNY, SZYFROWANY DPAPI)" },
        ["upd_tok_save"] = new[] { "🔒 Token verschlüsselt speichern", "🔒 Save Encrypted Token", "🔒 Guardar token cifrado", "🔒 Enregistrer le jeton chiffré", "🔒 Salvar token criptografado", "🔒 Şifreli Tokeni Kaydet", "🔒 Token versleuteld opslaan", "🔒 Zapisz zaszyfrowany token" },
        ["upd_tok_clear"] = new[] { "🗑️ Entfernen", "🗑️ Remove", "🗑️ Eliminar", "🗑️ Supprimer", "🗑️ Remover", "🗑️ Kaldır", "🗑️ Verwijderen", "🗑️ Usuń" },
        ["upd_ctrl_title"] = new[] { "🚀 UPDATE-STEUERUNG", "🚀 UPDATE CONTROLS", "🚀 CONTROL DE ACTUALIZACIONES", "🚀 CONTRÔLE DES MISES À JOUR", "🚀 CONTROLE DE ATUALIZAÇÕES", "🚀 GÜNCELLEME KONTROLÜ", "🚀 UPDATEBEHEER", "🚀 STEROWANIE AKTUALIZACJĄ" },
        ["upd_installed_lbl"] = new[] { "Installierte Version:", "Installed Version:", "Versión instalada:", "Version installée :", "Versão instalada:", "Yüklü Sürüm:", "Geïnstalleerde versie:", "Zainstalowana wersja:" },
        ["upd_btn_check"] = new[] { "🔍 Jetzt auf Updates prüfen", "🔍 Check for Updates Now", "🔍 Comprobar actualizaciones ahora", "🔍 Vérifier les mises à jour", "🔍 Verificar atualizações agora", "🔍 Şimdi Güncellemeleri Kontrol Et", "🔍 Nu op updates controleren", "🔍 Sprawdź aktualizacje teraz" },
        ["upd_btn_dl"] = new[] { "⬇️ Update herunterladen (update.sb)", "⬇️ Download Update (update.sb)", "⬇️ Descargar actualización (update.sb)", "⬇️ Télécharger la mise à jour (update.sb)", "⬇️ Baixar atualização (update.sb)", "⬇️ Güncellemeyi İndir (update.sb)", "⬇️ Update downloaden (update.sb)", "⬇️ Pobierz aktualizację (update.sb)" },
        ["upd_btn_rb"] = new[] { "⏪ Rollback auf letztes Stable-Release", "⏪ Rollback to Latest Stable Release", "⏪ Volver a la última versión Stable", "⏪ Revenir à la dernière version Stable", "⏪ Reverter para a última Stable", "⏪ Son Kararlı Sürüme Geri Dön", "⏪ Terugzetten naar laatste Stable", "⏪ Przywróć ostatnią wersję Stable" },
        ["upd_btn_open"] = new[] { "📂 Update-Ordner öffnen", "📂 Open Updates Folder", "📂 Abrir carpeta de actualizaciones", "📂 Ouvrir le dossier des mises à jour", "📂 Abrir pasta de atualizações", "📂 Güncelleme Klasörünü Aç", "📂 Updatemap openen", "📂 Otwórz folder aktualizacji" },
        ["sys_live_title"] = new[] { "📡 LIVE-STATUS & WARTUNG (1s AUTO-REFRESH)", "📡 LIVE STATUS & MAINTENANCE (1s AUTO-REFRESH)", "📡 ESTADO EN VIVO Y MANTENIMIENTO (1s AUTO)", "📡 STATUT EN DIRECT & MAINTENANCE (1s AUTO)", "📡 STATUS AO VIVO E MANUTENÇÃO (1s AUTO)", "📡 CANLI DURUM VE BAKIM (1sn OTOMATİK)", "📡 LIVE STATUS & ONDERHOUD (1s AUTO)", "📡 STATUS NA ŻYWO I KONSERWACJA (1s AUTO)" },
        ["sys_badge_ready"] = new[] { "BEREIT", "READY", "LISTO", "PRÊT", "PRONTO", "HAZIR", "GEREED", "GOTOWE" },
        ["sys_badge_debug"] = new[] { "DEBUG AKTIV", "DEBUG ACTIVE", "DEBUG ACTIVO", "DEBUG ACTIF", "DEBUG ATIVO", "DEBUG AKTİF", "DEBUG ACTIEF", "DEBUG AKTYWNY" },
        ["sys_badge_running"] = new[] { "GIVEAWAY LÄUFT", "GIVEAWAY RUNNING", "SORTEO ACTIVO", "GIVEAWAY EN COURS", "SORTEIO ATIVO", "ÇEKİLİŞ AKTİF", "GIVEAWAY ACTIEF", "GIVEAWAY TRWA" },
        ["sys_btn_reload"] = new[] { "🔄 settings.json von Disk neu laden", "🔄 Reload settings.json from Disk", "🔄 Recargar settings.json del disco", "🔄 Recharger settings.json du disque", "🔄 Recarregar settings.json do disco", "🔄 settings.json Dosyasını Yeniden Yükle", "🔄 settings.json opnieuw laden van schijf", "🔄 Przeładuj settings.json z dysku" },
        ["sys_btn_github"] = new[] { "🌐 GitHub-Repository öffnen", "🌐 Open GitHub Repository", "🌐 Abrir repositorio en GitHub", "🌐 Ouvrir le dépôt GitHub", "🌐 Abrir repositório no GitHub", "🌐 GitHub Deposunu Aç", "🌐 GitHub-repository openen", "🌐 Otwórz repozytorium GitHub" },
        ["sys_save_hint"] = new[] { "Hinweis: Änderungen werden nach Klick auf „Speichern“ sofort von allen laufenden Actions übernommen.", "Note: Changes take effect immediately for all running actions after clicking 'Save'.", "Nota: Los cambios se aplican inmediatamente tras hacer clic en 'Guardar'.", "Note : Les modifications s'appliquent immédiatement après avoir cliqué sur 'Enregistrer'.", "Nota: As alterações entram em vigor imediatamente após clicar em 'Salvar'.", "Not: Değişiklikler 'Kaydet'e tıkladıktan sonra tüm eylemlerde hemen geçerli olur.", "Let op: Wijzigingen worden direct actief na klikken op 'Opslaan'.", "Uwaga: Zmiany działają natychmiast po kliknięciu 'Zapisz'." },
        ["sys_diag_title"] = new[] { "🛠️ DIAGNOSE, DEBUG & ABLAGE", "🛠️ DIAGNOSTICS, DEBUG & STORAGE", "🛠️ DIAGNÓSTICO, DEBUG Y ALMACENAMIENTO", "🛠️ DIAGNOSTIC, DEBUG & STOCKAGE", "🛠️ DIAGNÓSTICO, DEBUG E ARMAZENAMENTO", "🛠️ TANILAMA, HATA AYIKLAMA VE DEPOLAMA", "🛠️ DIAGNOSE, DEBUG & OPSLAG", "🛠️ DIAGNOSTYKA, DEBUG I PLIKI" },
        ["sys_debug_chk"] = new[] { "Erweitertes Debug-Logging im Streamer.bot-Log aktivieren", "Enable verbose debug logging in Streamer.bot log", "Activar registro de depuración detallado en Streamer.bot", "Activer les logs de débogage détaillés dans Streamer.bot", "Ativar log de depuração detalhado no Streamer.bot", "Streamer.bot günlüğünde ayrıntılı hata ayıklamayı etkinleştir", "Uitgebreide debug-logging in Streamer.bot-log inschakelen", "Włącz szczegółowe logowanie debugowania w Streamer.bot" },
        ["sys_btn_plugin_dir"] = new[] { "📂 Plugin-Ordner", "📂 Plugin Folder", "📂 Carpeta Plugin", "📂 Dossier Plugin", "📂 Pasta do Plugin", "📂 Eklenti Klasörü", "📂 Pluginmap", "📂 Folder wtyczki" },
        ["sys_btn_data_dir"] = new[] { "📁 Data-Ordner", "📁 Data Folder", "📁 Carpeta Data", "📁 Dossier Data", "📁 Pasta Data", "📁 Veri Klasörü", "📁 Datamap", "📁 Folder Data" },
        ["sys_btn_backups_dir"] = new[] { "🗂️ Backups-Ordner", "🗂️ Backups Folder", "🗂️ Carpeta Backups", "🗂️ Dossier Backups", "🗂️ Pasta Backups", "🗂️ Yedekler Klasörü", "🗂️ Back-upmap", "🗂️ Folder kopii" },
        ["sys_btn_migrate"] = new[] { "📋 Legacy-Migration", "📋 Legacy Migration", "📋 Migración Legacy", "📋 Migration Legacy", "📋 Migração Legacy", "📋 Eski Veri Aktarımı", "📋 Legacy-migratie", "📋 Migracja Legacy" },
        ["chg_title"] = new[] { "📜 LETZTE FIXES & ÄNDERUNGEN (GITHUB)", "📜 LATEST FIXES & CHANGES (GITHUB)", "📜 ÚLTIMOS CAMBIOS Y CORRECCIONES (GITHUB)", "📜 DERNIERS CORRECTIFS & CHANGEMENTS (GITHUB)", "📜 ÚLTIMAS CORREÇÕES E ALTERAÇÕES (GITHUB)", "📜 SON DÜZELTMELER VE DEĞİŞİKLİKLER (GITHUB)", "📜 LAATSTE FIXES & WIJZIGINGEN (GITHUB)", "📜 OSTATNIE POPRAWKI I ZMIANY (GITHUB)" },
        ["chg_btn_dev"] = new[] { "🧪 Dev-Commits", "🧪 Dev Commits", "🧪 Commits Dev", "🧪 Commits Dev", "🧪 Commits Dev", "🧪 Dev Commitleri", "🧪 Dev-commits", "🧪 Commity Dev" },
        ["chg_btn_stable"] = new[] { "📦 Releases", "📦 Releases", "📦 Releases", "📦 Releases", "📦 Releases", "📦 Sürümler", "📦 Releases", "📦 Wydania" },
        ["chg_btn_refresh"] = new[] { "🔄 Aktualisieren", "🔄 Refresh", "🔄 Actualizar", "🔄 Actualiser", "🔄 Atualizar", "🔄 Yenile", "🔄 Vernieuwen", "🔄 Odśwież" },
        ["chg_btn_github"] = new[] { "🌐 Auf GitHub öffnen", "🌐 Open on GitHub", "🌐 Abrir en GitHub", "🌐 Ouvrir sur GitHub", "🌐 Abrir no GitHub", "🌐 GitHub'da Aç", "🌐 Openen op GitHub", "🌐 Otwórz na GitHub" },
        ["chg_meta_init"] = new[] { "Klicke auf „Aktualisieren“ oder wechsle die Ansicht, um die letzten Fixes aus GitHub zu laden.", "Click 'Refresh' or switch view to load the latest changes from GitHub.", "Haz clic en 'Actualizar' o cambia la vista para cargar cambios de GitHub.", "Cliquez sur 'Actualiser' ou changez de vue pour charger les changements GitHub.", "Clique em 'Atualizar' ou mude a visualização para carregar do GitHub.", "GitHub'dan son değişiklikleri yüklemek için 'Yenile'ye tıklayın.", "Klik op 'Vernieuwen' of wissel van weergave om GitHub-wijzigingen te laden.", "Kliknij 'Odśwież' lub zmień widok, aby załadować zmiany z GitHub." }
    };

    protected string UiText(string key, string lang)
    {
        if (string.IsNullOrEmpty(key)) return "";
        int idx = GetGuiLangIndex(ResolveGuiLanguage(lang));
        string[] row;
        if (GuiTexts.TryGetValue(key, out row) && row != null)
        {
            if (idx >= 0 && idx < row.Length && !string.IsNullOrEmpty(row[idx])) return row[idx];
            if (row.Length > 1 && !string.IsNullOrEmpty(row[1])) return row[1];
            if (row.Length > 0 && !string.IsNullOrEmpty(row[0])) return row[0];
        }
        return key;
    }

    protected string UiTextFmt(string key, string lang, params object[] args)
    {
        string tpl = UiText(key, lang);
        if (args == null || args.Length == 0) return tpl;
        try { return string.Format(CultureInfo.InvariantCulture, tpl, args); }
        catch { return tpl; }
    }

    private void ApplyGuiLanguageToTree(DependencyObject root, string uiLang)
    {
        if (root == null) return;
        FrameworkElement fe = root as FrameworkElement;
        if (fe != null && fe.Tag is string tagStr && tagStr.StartsWith("i18n:", StringComparison.Ordinal))
        {
            string spec = tagStr.Substring(5);
            string textKey = spec;
            string tipKey = null;
            int sep = spec.IndexOf("|tip:", StringComparison.Ordinal);
            if (sep >= 0)
            {
                textKey = spec.Substring(0, sep);
                tipKey = spec.Substring(sep + 5);
            }
            if (!string.IsNullOrEmpty(textKey))
            {
                string localized = UiText(textKey, uiLang);
                TextBlock tb = fe as TextBlock;
                if (tb != null) tb.Text = localized;
                else
                {
                    ContentControl cc = fe as ContentControl;
                    if (cc != null) cc.Content = localized;
                }
            }
            if (!string.IsNullOrEmpty(tipKey))
                fe.ToolTip = UiText(tipKey, uiLang);
        }

        foreach (object child in LogicalTreeHelper.GetChildren(root))
        {
            DependencyObject dep = child as DependencyObject;
            if (dep != null)
                ApplyGuiLanguageToTree(dep, uiLang);
        }
    }

    private string GetLanguage()
    {
        string argLang = GetArgString("giveawayLanguage");
        if (!string.IsNullOrEmpty(argLang))
        {
            string normalizedArg = NormalizeLanguage(argLang);
            SetVar(VarLanguage, normalizedArg);
            return normalizedArg;
        }
        return GetStoredLanguageFast();
    }

    private string GetStoredLanguageFast()
    {
        if (HasSettingsFile())
            return NormalizeLanguage(LoadSettings().Language);

        string globalLang = GetGlobalStringRaw(VarLanguage);
        return !string.IsNullOrEmpty(globalLang) ? NormalizeLanguage(globalLang) : DetectSystemLanguage();
    }

    private string NormalizeLanguage(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return DetectSystemLanguage();
        string s = raw.Trim().ToLowerInvariant().Replace("_", "-");
        switch (s)
        {
            case "custom": case "eigen": case "benutzerdefiniert": return "custom";
            case "de": case "german": case "deutsch": case "deu": return "de";
            case "en": case "english": case "eng": return "en";
            case "es": case "spanish": case "espanol": case "español": case "esp": return "es";
            case "fr": case "french": case "francais": case "français": case "fra": return "fr";
            case "pt": case "pt-br": case "ptbr": case "portuguese": case "portugues": case "português": case "por": return "pt-br";
            case "tr": case "turkish": case "turkce": case "türkçe": case "tur": return "tr";
            case "nl": case "dutch": case "nederlands": case "nld": return "nl";
            case "pl": case "polish": case "polski": case "pol": return "pl";
            default: return "en";
        }
    }

    private void SyncSettingsFromArgs(string lang)
    {
        string normalized = NormalizeLanguage(lang);
        SetVar(VarLanguage, normalized);

        // Sync config args into persistent globals when legacy Settings args are passed
        SyncArgIfPresent("giveawayDefaultPrize", VarDefaultPrize);
        SyncArgIfPresent("giveawayDefaultDurationMin", VarDefaultDurationMin);
        SyncArgIfPresent("giveawayAutoDrawOnClose", VarAutoDrawOnClose);
        SyncArgIfPresent("giveawayDrawDurationMs", VarDrawDurationMs);
        SyncArgIfPresent("giveawayOverlayAutoShow", VarOverlayAutoShow);
        SyncArgIfPresent("giveawayOverlayAutoHideSec", VarOverlayAutoHideSec);
        SyncArgIfPresent("giveawayWinnerActionName", VarWinnerActionName);
        SyncArgIfPresent("giveawayJoinCommand", VarJoinCommand);
        SyncArgIfPresent("giveawayTickTimerId", VarTickTimerId);

        SyncArgIfPresent("giveawayStreamDeckEnabled", VarStreamDeckEnabled);
        SyncArgIfPresent("giveawayStreamDeckButtonId", VarStreamDeckButtonId);
        SyncArgIfPresent("giveawayStreamDeckIndicatorButtonId", VarStreamDeckIndicatorButtonId);
        SyncArgIfPresent("giveawayStreamDeckInvertState", VarStreamDeckInvertState);
        SyncArgIfPresent("giveawayOnlineDeckEnabled", VarOnlineDeckEnabled);
        SyncArgIfPresent("giveawayOnlineDeckId", VarOnlineDeckId);
        SyncArgIfPresent("giveawayOnlineDeckItemId", VarOnlineDeckItemId);
        SyncArgIfPresent("giveawayOnlineDeckIndicatorItemId", VarOnlineDeckIndicatorItemId);
        SyncArgIfPresent("giveawayOnlineDeckInvertState", VarOnlineDeckInvertState);
        SyncArgIfPresent("giveawayDeckIndicatorTitleFormat", VarDeckIndicatorTitleFormat);
        SyncArgIfPresent("giveawayDeckIndicatorIdleTitle", VarDeckIndicatorIdleTitle);

        SyncArgIfPresent("giveawayTicketCost", VarTicketCost);
        SyncArgIfPresent("giveawayMinTicketsPerUser", VarMinTicketsPerUser);
        SyncArgIfPresent("giveawayMaxTicketsPerUser", VarMaxTicketsPerUser);
        SyncArgIfPresent("giveawayAllowTopUp", VarAllowTopUp);
        SyncArgIfPresent("giveawaySubMultiplier", VarSubMultiplier);
        SyncArgIfPresent("giveawayVipMultiplier", VarVipMultiplier);
        SyncArgIfPresent("giveawayFollowerMultiplier", VarFollowerMultiplier);
        SyncArgIfPresent("giveawayMultiplierMode", VarMultiplierMode);

        SyncArgIfPresent("giveawayCurrencySystem", VarCurrencySystem);
        SyncArgIfPresent("giveawayCurrencyVarName", VarCurrencyVarName);
        SyncArgIfPresent("giveawayCurrencyLabel", VarCurrencyLabel);
        SyncArgIfPresent("giveawayStreamElementsChannelId", VarStreamElementsChannelId);
        SyncArgIfPresent("giveawayRefundOnCancel", VarRefundOnCancel);

        SyncArgIfPresent("giveawayExcludedGroups", VarExcludedGroups);
        SyncArgIfPresent("giveawayExcludedUsers", VarExcludedUsers);
        SyncArgIfPresent("giveawayExcludeBroadcaster", VarExcludeBroadcaster);
        SyncArgIfPresent("giveawayRequireFollower", VarRequireFollower);
        SyncArgIfPresent("giveawayMinFollowDays", VarMinFollowDays);
        SyncArgIfPresent("giveawayMinFollowMinutes", VarMinFollowMinutes);
        SyncArgIfPresent("giveawayRequireSubscriber", VarRequireSubscriber);
        SyncArgIfPresent("giveawayRequireVip", VarRequireVip);
        SyncArgIfPresent("giveawayRankSystemName", VarRankSystemName);
        SyncArgIfPresent("giveawayRequiredRank", VarRequiredRank);

        SyncArgIfPresent("giveawayRequireClaim", VarRequireClaim);
        SyncArgIfPresent("giveawayClaimCommand", VarClaimCommand);
        SyncArgIfPresent("giveawayClaimTimeoutSec", VarClaimTimeoutSec);
        SyncArgIfPresent("giveawayAutoRerollOnClaimTimeout", VarAutoRerollOnClaimTimeout);

        SyncArgIfPresent("giveawayAnnounceEntries", VarAnnounceEntries);
        SyncArgIfPresent("giveawayReminderSeconds", VarReminderSeconds);

        SyncArgIfPresent("giveawayCheckForUpdates", VarCheckForUpdates);
        SyncArgIfPresent("giveawayUpdateNotifyChat", VarUpdateNotifyChat);
        SyncArgIfPresent("giveawayUpdateChannel", VarUpdateChannel);
        SyncArgIfPresent("giveawayDebugMode", VarDebugMode);

        // Persist custom language strings ONLY when 'custom' is active
        if (normalized == "custom")
        {
            for (int i = 0; i < CustomMessageKeys.Length; i++)
            {
                string key = CustomMessageKeys[i];
                string val = GetArgStringRaw(key);
                if (!string.IsNullOrEmpty(val))
                    SetVar(GlobalPrefix + key, val);
            }
        }
    }

    private void SyncArgIfPresent(string argName, string globalVarName)
    {
        if (TryGetScopedArg(argName, out object obj) && obj != null)
        {
            SetVar(globalVarName, obj.ToString().Trim());
        }
    }

    private string Msg(string key, string lang)
    {
        string normalized = NormalizeLanguage(lang);
        if (normalized == "custom")
        {
            string argVal = GetArgStringRaw(key);
            if (!string.IsNullOrEmpty(argVal))
            {
                SetVar(GlobalPrefix + key, argVal);
                return argVal;
            }

            if (HasSettingsFile())
            {
                PluginSettings settings = LoadSettings();
                if (settings.CustomMessages != null &&
                    settings.CustomMessages.TryGetValue(key, out string jsonVal) &&
                    !string.IsNullOrEmpty(jsonVal))
                {
                    return jsonVal;
                }
            }

            string savedVal = GetGlobalStringPreserveSpaces(GlobalPrefix + key);
            if (!string.IsNullOrEmpty(savedVal))
                return savedVal;

            return GetBuiltInMessage(key, "en");
        }
        return GetBuiltInMessage(key, normalized);
    }

    private string GetBuiltInMessage(string key, string lang)
    {
        switch (lang)
        {
            case "de": return GetMessagesDe(key);
            case "en": return GetMessagesEn(key);
            case "es": return GetMessagesEs(key);
            case "fr": return GetMessagesFr(key);
            case "pt-br": return GetMessagesPtBr(key);
            case "tr": return GetMessagesTr(key);
            case "nl": return GetMessagesNl(key);
            case "pl": return GetMessagesPl(key);
            default: return GetMessagesEn(key);
        }
    }

    private string GetMessagesDe(string key)
    {
        switch (key)
        {
            case "langMsgOpened": return "🎁 Giveaway gestartet: %prize%! Tippe %command% [Anzahl] (Preis: %cost% %currency%/Ticket, max. %maxTickets% Tickets | Laufzeit: %duration%)!";
            case "langMsgOpenedFree": return "🎁 Kostenloses Giveaway gestartet: %prize%! Tippe %command% [Anzahl] (max. %maxTickets% Tickets | Laufzeit: %duration%)!";
            case "langMsgAlreadyOpen": return "⚠️ Es läuft bereits ein Giveaway (%prize%)!";
            case "langMsgNotOpen": return "ℹ️ Aktuell ist kein Giveaway für Teilnahmen geöffnet.";
            case "langMsgNotActive": return "ℹ️ Aktuell ist kein Giveaway aktiv.";
            case "langMsgClosed": return "🔒 Giveaway '%prize%' geschlossen! Teilnehmer: %participants% | Tickets: %tickets%.";
            case "langMsgStatusOpen": return "🎁 Giveaway '%prize%' läuft! Teilnehmer: %participants% | Tickets: %tickets% | Restzeit: %time% | Mitmachen: %command%";
            case "langMsgStatusClosed": return "🔒 Giveaway '%prize%' ist geschlossen (%participants% Teilnehmer, %tickets% Tickets) – bereit zur Ziehung (!giveaway draw).";
            case "langMsgStatusPendingClaim": return "⏳ Giveaway '%prize%' wartet auf %user%! Tippe %claimCommand% (noch %seconds%s).";
            case "langMsgStatusClaimed": return "🏆 Giveaway '%prize%' wurde von %user% gewonnen und bestätigt!";
            case "langMsgCancelled": return "🚫 Giveaway '%prize%' wurde abgebrochen (Erstattungen: %refunded%).";
            case "langMsgReset": return "🧹 Giveaway wurde zurückgesetzt.";
            case "langMsgReminder": return "⏰ Nur noch %time% für das Giveaway '%prize%'! Jetzt noch mit %command% teilnehmen!";
            case "langMsgUserExcludedAdmin": return "🚫 %target% wurde für Giveaways ausgeschlossen.";
            case "langMsgUserUnexcludedAdmin": return "✅ Ausschluss für %target% wurde aufgehoben.";
            case "langMsgJoined": return "🎟️ %user% hat %added% Ticket(s) gekauft (-%cost% %currency%)! Gesamt: %tickets% Tickets (%multiplier%, Chance: %chance%%).";
            case "langMsgJoinedFree": return "🎟️ %user% nimmt mit %tickets% Ticket(s) teil (%multiplier%, Chance: %chance%%)!";
            case "langMsgInvalidTicketCount": return "❌ %user%, bitte gib eine gültige Ticket-Anzahl zwischen %min% und %max% an.";
            case "langMsgAlreadyEntered": return "ℹ️ %user%, du nimmst bereits mit %tickets% Ticket(s) teil.";
            case "langMsgMaxTicketsReached": return "⚠️ %user%, maximal %maxTickets% Ticket(s) pro Person erlaubt.";
            case "langMsgInsufficientCurrency": return "❌ %user%, nicht genug %currency%! Benötigt: %cost%, Guthaben: %balance%.";
            case "langMsgCurrencyError": return "⚠️ %user%, Währungsprüfung fehlgeschlagen. Bitte später erneut versuchen.";
            case "langMsgMyTickets": return "🎟️ %user%: %tickets%/%maxTickets% Tickets (%multiplier%) | Gewinnchance: %chance%% (%totalParticipants% Teilnehmer).";
            case "langMsgNotEntered": return "ℹ️ %user%, du bist noch nicht im Giveaway. Tippe %command% zum Mitmachen!";
            case "langMsgExcluded": return "🚫 %user%, dein Account ist von diesem Giveaway ausgeschlossen.";
            case "langMsgRequireFollower": return "❌ %user%, für dieses Giveaway musst du dem Kanal folgen!";
            case "langMsgRequireFollowAge": return "❌ %user%, du musst dem Kanal mindestens %required% folgen, um teilzunehmen!";
            case "langMsgFollowInfoMissing": return "⚠️ %user%, Follow-Status konnte nicht geprüft werden (Streamer.bot-Setup prüfen).";
            case "langMsgRequireSub": return "❌ %user%, dieses Giveaway ist nur für Subscriber!";
            case "langMsgRequireVip": return "❌ %user%, dieses Giveaway ist nur für VIPs!";
            case "langMsgRequireRank": return "❌ %user%, du benötigst mindestens den Rang \"%required%\" im System %system% (aktuell: %rank%, noch %needed% Punkte fehlen)!";
            case "langMsgRankCheckEligible": return "✅ %user%, dein %system%-Rang ist \"%rank%\" (%points% Punkte) – du bist für das Giveaway berechtigt!";
            case "langMsgRankCheckNotEligible": return "⏳ %user%, dein %system%-Rang ist \"%rank%\" (%points%/%requiredPoints% Punkte) – dir fehlen noch %needed% Punkte für \"%required%\"!";
            case "langMsgRankCheckDisabled": return "ℹ️ %user%, aktuell ist kein Rang-System für das Giveaway erforderlich.";
            case "langMsgRankSystemNotFound": return "⚠️ %user%, das Rang-System \"%system%\" wurde in Streamer.bot nicht gefunden.";
            case "langMsgNoParticipants": return "ℹ️ Keine Teilnehmer im Giveaway '%prize%' – Ziehung nicht möglich.";
            case "langMsgNoEligibleReroll": return "ℹ️ Keine weiteren Teilnehmer für einen Reroll in '%prize%' übrig.";
            case "langMsgDrawing": return "🎲 Ziehung für '%prize%' läuft... Viel Glück!";
            case "langMsgWinnerClaim": return "🎉 Gewinner für '%prize%': %user% (%tickets% Tickets, %chance%% Chance)! Tippe %claimCommand% innerhalb von %seconds%s zum Bestätigen!";
            case "langMsgWinnerInstant": return "🏆 Herzlichen Glückwunsch %user%! Du gewinnst '%prize%' (%tickets% Tickets, %chance%% Chance)!";
            case "langMsgClaimed": return "✅ %user% hat den Gewinn '%prize%' erfolgreich bestätigt! Herzlichen Glückwunsch!";
            case "langMsgClaimTimeout": return "⌛ %user% hat '%prize%' nicht rechtzeitig bestätigt! Nutze !giveaway reroll für einen neuen Gewinner.";
            case "langMsgClaimTimeoutReroll": return "⌛ %user% hat '%prize%' nicht rechtzeitig bestätigt! Starte automatischen Reroll...";
            case "langMsgTemplateNotFound": return "❌ Vorlage '%template%' nicht gefunden. Verfügbar: %templates%";
            case "langMsgTemplateList": return "📋 Giveaway-Vorlagen: %templates%";
            case "langMsgNoTemplates": return "ℹ️ Noch keine Giveaway-Vorlagen angelegt. Öffne die Settings-GUI → Tab 1 → Vorlagen.";
            case "langMsgPermissionDenied": return "❌ %user%, du hast keine Berechtigung für diesen Befehl! (Nur Moderatoren/Broadcaster)";
            case "langMsgUpdateAvailable": return "🔔 Giveaway-Update verfügbar! Aktuell: v%currentVersion% → Neu: v%latestVersion% | %url%";
            case "langMsgUpdateUpToDate": return "✅ Giveaway ist auf dem neuesten Stand (v%currentVersion%).";
            case "langMsgUpdateCheckFailed": return "⚠️ Update-Prüfung fehlgeschlagen (aktuell: v%currentVersion%). Details im Streamer.bot-Log.";
            case "langMsgUpdateDenied": return "❌ %user%, nur der Broadcaster darf den Update-Check ausführen!";
            case "langMsgUpdateDownloadSuccess": return "📦 Update v%latestVersion% gespeichert (%filePath%) & in die Zwischenablage kopiert! In Streamer.bot: Import → Strg+V → Import.";
            case "langMsgUpdateDownloadFileOnly": return "📦 Update v%latestVersion% gespeichert unter: %filePath% (Inhalt kopieren → Streamer.bot → Import).";
            case "langMsgUpdateDownloadFailed": return "❌ Download von Update v%latestVersion% fehlgeschlagen. Details im Streamer.bot-Log.";
            case "langMsgUpdateDownloadDenied": return "❌ %user%, nur der Broadcaster darf das Update herunterladen!";
            default: return "";
        }
    }

    private string GetMessagesEn(string key)
    {
        switch (key)
        {
            case "langMsgOpened": return "🎁 Giveaway started: %prize%! Type %command% [amount] (Cost: %cost% %currency%/ticket, max %maxTickets% tickets | Duration: %duration%)!";
            case "langMsgOpenedFree": return "🎁 Free giveaway started: %prize%! Type %command% [amount] (max %maxTickets% tickets | Duration: %duration%)!";
            case "langMsgAlreadyOpen": return "⚠️ A giveaway (%prize%) is already running!";
            case "langMsgNotOpen": return "ℹ️ No giveaway is currently open for entries.";
            case "langMsgNotActive": return "ℹ️ No giveaway is currently active.";
            case "langMsgClosed": return "🔒 Giveaway '%prize%' closed! Participants: %participants% | Tickets: %tickets%.";
            case "langMsgStatusOpen": return "🎁 Giveaway '%prize%' is open! Participants: %participants% | Tickets: %tickets% | Time left: %time% | Enter: %command%";
            case "langMsgStatusClosed": return "🔒 Giveaway '%prize%' is closed (%participants% participants, %tickets% tickets) – ready to draw (!giveaway draw).";
            case "langMsgStatusPendingClaim": return "⏳ Giveaway '%prize%' is waiting for %user%! Type %claimCommand% (%seconds%s left).";
            case "langMsgStatusClaimed": return "🏆 Giveaway '%prize%' was won and claimed by %user%!";
            case "langMsgCancelled": return "🚫 Giveaway '%prize%' cancelled (refunds processed: %refunded%).";
            case "langMsgReset": return "🧹 Giveaway has been reset.";
            case "langMsgReminder": return "⏰ Only %time% left for the '%prize%' giveaway! Enter now with %command%!";
            case "langMsgUserExcludedAdmin": return "🚫 %target% has been excluded from giveaways.";
            case "langMsgUserUnexcludedAdmin": return "✅ %target% exclusion has been removed.";
            case "langMsgJoined": return "🎟️ %user% bought %added% ticket(s) (-%cost% %currency%)! Total: %tickets% tickets (%multiplier%, chance: %chance%%).";
            case "langMsgJoinedFree": return "🎟️ %user% entered with %tickets% ticket(s) (%multiplier%, chance: %chance%%)!";
            case "langMsgInvalidTicketCount": return "❌ %user%, please enter a valid ticket count between %min% and %max%.";
            case "langMsgAlreadyEntered": return "ℹ️ %user%, you are already entered with %tickets% ticket(s).";
            case "langMsgMaxTicketsReached": return "⚠️ %user%, maximum %maxTickets% ticket(s) per user allowed.";
            case "langMsgInsufficientCurrency": return "❌ %user%, not enough %currency%! Required: %cost%, Balance: %balance%.";
            case "langMsgCurrencyError": return "⚠️ %user%, currency check failed. Please try again later.";
            case "langMsgMyTickets": return "🎟️ %user%: %tickets%/%maxTickets% tickets (%multiplier%) | Win chance: %chance%% (%totalParticipants% participants).";
            case "langMsgNotEntered": return "ℹ️ %user%, you haven't entered yet. Type %command% to join!";
            case "langMsgExcluded": return "🚫 %user%, your account is excluded from this giveaway.";
            case "langMsgRequireFollower": return "❌ %user%, you must follow the channel to enter this giveaway!";
            case "langMsgRequireFollowAge": return "❌ %user%, you must have followed the channel for at least %required% to enter!";
            case "langMsgFollowInfoMissing": return "⚠️ %user%, follow status could not be verified (check Streamer.bot setup).";
            case "langMsgRequireSub": return "❌ %user%, this giveaway is for subscribers only!";
            case "langMsgRequireVip": return "❌ %user%, this giveaway is for VIPs only!";
            case "langMsgRequireRank": return "❌ %user%, you need at least rank \"%required%\" in %system% (current: %rank%, %needed% points missing)!";
            case "langMsgRankCheckEligible": return "✅ %user%, your %system% rank is \"%rank%\" (%points% points) — you are eligible for the giveaway!";
            case "langMsgRankCheckNotEligible": return "⏳ %user%, your %system% rank is \"%rank%\" (%points%/%requiredPoints% points) — %needed% more points needed for \"%required%\"!";
            case "langMsgRankCheckDisabled": return "ℹ️ %user%, no rank requirement is currently configured for the giveaway.";
            case "langMsgRankSystemNotFound": return "⚠️ %user%, rank system \"%system%\" was not found in Streamer.bot.";
            case "langMsgNoParticipants": return "ℹ️ No participants in giveaway '%prize%' – cannot draw.";
            case "langMsgNoEligibleReroll": return "ℹ️ No remaining participants left to reroll for '%prize%'.";
            case "langMsgDrawing": return "🎲 Drawing winner for '%prize%'... Good luck!";
            case "langMsgWinnerClaim": return "🎉 Winner for '%prize%': %user% (%tickets% tickets, %chance%% chance)! Type %claimCommand% within %seconds%s to claim!";
            case "langMsgWinnerInstant": return "🏆 Congratulations %user%! You won '%prize%' (%tickets% tickets, %chance%% chance)!";
            case "langMsgClaimed": return "✅ %user% claimed '%prize%'! Congratulations!";
            case "langMsgClaimTimeout": return "⌛ %user% did not claim '%prize%' in time! Use !giveaway reroll to pick a new winner.";
            case "langMsgClaimTimeoutReroll": return "⌛ %user% did not claim '%prize%' in time! Starting automatic reroll...";
            case "langMsgTemplateNotFound": return "❌ Template '%template%' not found. Available: %templates%";
            case "langMsgTemplateList": return "📋 Giveaway templates: %templates%";
            case "langMsgNoTemplates": return "ℹ️ No giveaway templates configured yet. Open Settings GUI → Tab 1 → Templates.";
            case "langMsgPermissionDenied": return "❌ %user%, you don't have permission to use this command! (Moderators/Broadcaster only)";
            case "langMsgUpdateAvailable": return "🔔 Giveaway update available! Current: v%currentVersion% → Latest: v%latestVersion% | %url%";
            case "langMsgUpdateUpToDate": return "✅ Giveaway is up to date (v%currentVersion%).";
            case "langMsgUpdateCheckFailed": return "⚠️ Update check failed (current: v%currentVersion%). Check Streamer.bot logs for details.";
            case "langMsgUpdateDenied": return "❌ %user%, only the broadcaster can run the update check!";
            case "langMsgUpdateDownloadSuccess": return "📦 Update v%latestVersion% saved (%filePath%) & copied to clipboard! In Streamer.bot: Import → Ctrl+V → Import.";
            case "langMsgUpdateDownloadFileOnly": return "📦 Update v%latestVersion% saved to: %filePath% (copy contents → Streamer.bot → Import).";
            case "langMsgUpdateDownloadFailed": return "❌ Failed to download update v%latestVersion%. Check Streamer.bot logs for details.";
            case "langMsgUpdateDownloadDenied": return "❌ %user%, only the broadcaster can download updates!";
            default: return GetMessagesDe(key);
        }
    }

    private string GetMessagesEs(string key)
    {
        switch (key)
        {
            case "langMsgOpened": return "🎁 ¡Sorteo iniciado: %prize%! Escribe %command% [cantidad] (Costo: %cost% %currency%/ticket, máx. %maxTickets% | Duración: %duration%)!";
            case "langMsgOpenedFree": return "🎁 ¡Sorteo gratuito iniciado: %prize%! Escribe %command% [cantidad] (máx. %maxTickets% | Duración: %duration%)!";
            case "langMsgAlreadyOpen": return "⚠️ ¡Ya hay un sorteo activo (%prize%)!";
            case "langMsgNotOpen": return "ℹ️ No hay ningún sorteo abierto en este momento.";
            case "langMsgNotActive": return "ℹ️ No hay ningún sorteo activo.";
            case "langMsgClosed": return "🔒 ¡Sorteo '%prize%' cerrado! Participantes: %participants% | Tickets: %tickets%.";
            case "langMsgStatusOpen": return "🎁 ¡Sorteo '%prize%' activo! Participantes: %participants% | Tickets: %tickets% | Tiempo: %time% | Participar: %command%";
            case "langMsgStatusClosed": return "🔒 Sorteo '%prize%' cerrado (%participants% participantes, %tickets% tickets) – listo para sortear (!giveaway draw).";
            case "langMsgStatusPendingClaim": return "⏳ Sorteo '%prize%' esperando a %user%. Escribe %claimCommand% (%seconds%s restantes).";
            case "langMsgStatusClaimed": return "🏆 ¡El sorteo '%prize%' fue ganado y reclamado por %user%!";
            case "langMsgCancelled": return "🚫 Sorteo '%prize%' cancelado (reembolsos: %refunded%).";
            case "langMsgReset": return "🧹 Sorteo reiniciado.";
            case "langMsgReminder": return "⏰ ¡Solo quedan %time% para el sorteo '%prize%'! ¡Participa con %command%!";
            case "langMsgUserExcludedAdmin": return "🚫 %target% ha sido excluido de los sorteos.";
            case "langMsgUserUnexcludedAdmin": return "✅ Se eliminó la exclusión de %target%.";
            case "langMsgJoined": return "🎟️ ¡%user% compró %added% ticket(s) (-%cost% %currency%)! Total: %tickets% tickets (%multiplier%, probabilidad: %chance%%).";
            case "langMsgJoinedFree": return "🎟️ ¡%user% participa con %tickets% ticket(s) (%multiplier%, probabilidad: %chance%%)!";
            case "langMsgInvalidTicketCount": return "❌ %user%, indica una cantidad válida entre %min% y %max%.";
            case "langMsgAlreadyEntered": return "ℹ️ %user%, ya estás participando con %tickets% ticket(s).";
            case "langMsgMaxTicketsReached": return "⚠️ %user%, máximo %maxTickets% ticket(s) por persona.";
            case "langMsgInsufficientCurrency": return "❌ %user%, ¡no tienes suficientes %currency%! Necesitas: %cost%, Saldo: %balance%.";
            case "langMsgCurrencyError": return "⚠️ %user%, error al verificar la moneda. Inténtalo más tarde.";
            case "langMsgMyTickets": return "🎟️ %user%: %tickets%/%maxTickets% tickets (%multiplier%) | Probabilidad: %chance%% (%totalParticipants% participantes).";
            case "langMsgNotEntered": return "ℹ️ %user%, aún no participas. ¡Escribe %command% para entrar!";
            case "langMsgExcluded": return "🚫 %user%, tu cuenta está excluida de este sorteo.";
            case "langMsgRequireFollower": return "❌ %user%, ¡debes seguir el canal para participar!";
            case "langMsgRequireFollowAge": return "❌ %user%, ¡debes seguir el canal al menos %required% para participar!";
            case "langMsgFollowInfoMissing": return "⚠️ %user%, no se pudo comprobar el estado de seguidor (revisa la configuración).";
            case "langMsgRequireSub": return "❌ %user%, ¡este sorteo es solo para suscriptores!";
            case "langMsgRequireVip": return "❌ %user%, ¡este sorteo es solo para VIPs!";
            case "langMsgRequireRank": return "❌ %user%, necesitas al menos el rango \"%required%\" en %system% (actual: %rank%, faltan %needed% puntos)!";
            case "langMsgRankCheckEligible": return "✅ %user%, tu rango en %system% es \"%rank%\" (%points% puntos) — ¡eres elegible para el sorteo!";
            case "langMsgRankCheckNotEligible": return "⏳ %user%, tu rango en %system% es \"%rank%\" (%points%/%requiredPoints% puntos) — te faltan %needed% puntos para \"%required%\"!";
            case "langMsgRankCheckDisabled": return "ℹ️ %user%, actualmente no se requiere ningún rango para el sorteo.";
            case "langMsgRankSystemNotFound": return "⚠️ %user%, no se encontró el sistema de rangos \"%system%\" en Streamer.bot.";
            case "langMsgNoParticipants": return "ℹ️ No hay participantes en '%prize%' – no se puede sortear.";
            case "langMsgNoEligibleReroll": return "ℹ️ No quedan más participantes para repetir el sorteo de '%prize%'.";
            case "langMsgDrawing": return "🎲 Sorteando ganador de '%prize%'... ¡Buena suerte!";
            case "langMsgWinnerClaim": return "🎉 Ganador de '%prize%': %user% (%tickets% tickets, %chance%%)! ¡Escribe %claimCommand% en %seconds%s para reclamar!";
            case "langMsgWinnerInstant": return "🏆 ¡Felicidades %user%! ¡Ganaste '%prize%' (%tickets% tickets, %chance%%)!";
            case "langMsgClaimed": return "✅ ¡%user% reclamó '%prize%'! ¡Felicidades!";
            case "langMsgClaimTimeout": return "⌛ ¡%user% no reclamó '%prize%' a tiempo! Usa !giveaway reroll para un nuevo ganador.";
            case "langMsgClaimTimeoutReroll": return "⌛ ¡%user% no reclamó '%prize%' a tiempo! Iniciando nuevo sorteo automático...";
            case "langMsgTemplateNotFound": return "❌ Plantilla '%template%' no encontrada. Disponibles: %templates%";
            case "langMsgTemplateList": return "📋 Plantillas de sorteo: %templates%";
            case "langMsgNoTemplates": return "ℹ️ Aún no hay plantillas configuradas. Abre la GUI de ajustes → Pestaña 1 → Plantillas.";
            case "langMsgPermissionDenied": return "❌ %user%, no tienes permiso para usar este comando. (Solo Moderadores/Broadcaster)";
            case "langMsgUpdateAvailable": return "🔔 ¡Actualización de Giveaway disponible! Actual: v%currentVersion% → Nueva: v%latestVersion% | %url%";
            case "langMsgUpdateUpToDate": return "✅ Giveaway está actualizado (v%currentVersion%).";
            case "langMsgUpdateCheckFailed": return "⚠️ Error al comprobar actualizaciones (actual: v%currentVersion%). Revisa el registro de Streamer.bot.";
            case "langMsgUpdateDenied": return "❌ %user%, ¡solo el broadcaster puede comprobar actualizaciones!";
            case "langMsgUpdateDownloadSuccess": return "📦 ¡Actualización v%latestVersion% guardada (%filePath%) y copiada al portapapeles! En Streamer.bot: Import → Ctrl+V → Import.";
            case "langMsgUpdateDownloadFileOnly": return "📦 Actualización v%latestVersion% guardada en: %filePath% (copia el contenido → Streamer.bot → Import).";
            case "langMsgUpdateDownloadFailed": return "❌ Error al descargar la actualización v%latestVersion%. Revisa el registro de Streamer.bot.";
            case "langMsgUpdateDownloadDenied": return "❌ %user%, ¡solo el broadcaster puede descargar actualizaciones!";
            default: return GetMessagesEn(key);
        }
    }

    private string GetMessagesFr(string key)
    {
        switch (key)
        {
            case "langMsgOpened": return "🎁 Giveaway lancé : %prize% ! Tapez %command% [nombre] (Coût : %cost% %currency%/ticket, max %maxTickets% | Durée : %duration%) !";
            case "langMsgOpenedFree": return "🎁 Giveaway gratuit lancé : %prize% ! Tapez %command% [nombre] (max %maxTickets% | Durée : %duration%) !";
            case "langMsgAlreadyOpen": return "⚠️ Un giveaway (%prize%) est déjà en cours !";
            case "langMsgNotOpen": return "ℹ️ Aucun giveaway n'est actuellement ouvert.";
            case "langMsgNotActive": return "ℹ️ Aucun giveaway actif pour le moment.";
            case "langMsgClosed": return "🔒 Giveaway '%prize%' fermé ! Participants : %participants% | Tickets : %tickets%.";
            case "langMsgStatusOpen": return "🎁 Giveaway '%prize%' en cours ! Participants : %participants% | Tickets : %tickets% | Restant : %time% | Rejoindre : %command%";
            case "langMsgStatusClosed": return "🔒 Giveaway '%prize%' fermé (%participants% participants, %tickets% tickets) – prêt pour le tirage (!giveaway draw).";
            case "langMsgStatusPendingClaim": return "⏳ Giveaway '%prize%' attend %user% ! Tapez %claimCommand% (%seconds%s restantes).";
            case "langMsgStatusClaimed": return "🏆 Giveaway '%prize%' remporté et confirmé par %user% !";
            case "langMsgCancelled": return "🚫 Giveaway '%prize%' annulé (remboursements : %refunded%).";
            case "langMsgReset": return "🧹 Giveaway réinitialisé.";
            case "langMsgReminder": return "⏰ Plus que %time% pour le giveaway '%prize%' ! Participez avec %command% !";
            case "langMsgUserExcludedAdmin": return "🚫 %target% a été exclu des giveaways.";
            case "langMsgUserUnexcludedAdmin": return "✅ L'exclusion de %target% a été levée.";
            case "langMsgJoined": return "🎟️ %user% a acheté %added% ticket(s) (-%cost% %currency%) ! Total : %tickets% tickets (%multiplier%, chance : %chance%%).";
            case "langMsgJoinedFree": return "🎟️ %user% participe avec %tickets% ticket(s) (%multiplier%, chance : %chance%%) !";
            case "langMsgInvalidTicketCount": return "❌ %user%, indiquez un nombre valide entre %min% et %max%.";
            case "langMsgAlreadyEntered": return "ℹ️ %user%, vous participez déjà avec %tickets% ticket(s).";
            case "langMsgMaxTicketsReached": return "⚠️ %user%, maximum %maxTickets% ticket(s) par personne.";
            case "langMsgInsufficientCurrency": return "❌ %user%, pas assez de %currency% ! Requis : %cost%, Solde : %balance%.";
            case "langMsgCurrencyError": return "⚠️ %user%, échec de la vérification de la monnaie. Réessayez plus tard.";
            case "langMsgMyTickets": return "🎟️ %user% : %tickets%/%maxTickets% tickets (%multiplier%) | Chance : %chance%% (%totalParticipants% participants).";
            case "langMsgNotEntered": return "ℹ️ %user%, vous ne participez pas encore. Tapez %command% !";
            case "langMsgExcluded": return "🚫 %user%, votre compte est exclu de ce giveaway.";
            case "langMsgRequireFollower": return "❌ %user%, vous devez suivre la chaîne pour participer !";
            case "langMsgRequireFollowAge": return "❌ %user%, vous devez suivre la chaîne depuis au moins %required% !";
            case "langMsgFollowInfoMissing": return "⚠️ %user%, impossible de vérifier le statut de follower (vérifiez la config Streamer.bot).";
            case "langMsgRequireSub": return "❌ %user%, ce giveaway est réservé aux abonnés !";
            case "langMsgRequireVip": return "❌ %user%, ce giveaway est réservé aux VIP !";
            case "langMsgRequireRank": return "❌ %user%, il vous faut au moins le rang \"%required%\" dans %system% (actuel : %rank%, %needed% points manquants) !";
            case "langMsgRankCheckEligible": return "✅ %user%, votre rang %system% est \"%rank%\" (%points% points) — vous êtes éligible au giveaway !";
            case "langMsgRankCheckNotEligible": return "⏳ %user%, votre rang %system% est \"%rank%\" (%points%/%requiredPoints% points) — il manque %needed% points pour \"%required%\" !";
            case "langMsgRankCheckDisabled": return "ℹ️ %user%, aucun rang n'est actuellement requis pour le giveaway.";
            case "langMsgRankSystemNotFound": return "⚠️ %user%, le système de rangs \"%system%\" est introuvable dans Streamer.bot.";
            case "langMsgNoParticipants": return "ℹ️ Aucun participant dans '%prize%' – tirage impossible.";
            case "langMsgNoEligibleReroll": return "ℹ️ Aucun autre participant disponible pour un nouveau tirage de '%prize%'.";
            case "langMsgDrawing": return "🎲 Tirage au sort pour '%prize%' en cours... Bonne chance !";
            case "langMsgWinnerClaim": return "🎉 Gagnant pour '%prize%' : %user% (%tickets% tickets, %chance%%) ! Tapez %claimCommand% sous %seconds%s pour confirmer !";
            case "langMsgWinnerInstant": return "🏆 Félicitations %user% ! Vous remportez '%prize%' (%tickets% tickets, %chance%%) !";
            case "langMsgClaimed": return "✅ %user% a confirmé le gain '%prize%' ! Félicitations !";
            case "langMsgClaimTimeout": return "⌛ %user% n'a pas confirmé '%prize%' à temps ! Utilisez !giveaway reroll.";
            case "langMsgClaimTimeoutReroll": return "⌛ %user% n'a pas confirmé '%prize%' à temps ! Nouveau tirage automatique...";
            case "langMsgTemplateNotFound": return "❌ Modèle '%template%' introuvable. Disponibles : %templates%";
            case "langMsgTemplateList": return "📋 Modèles de giveaway : %templates%";
            case "langMsgNoTemplates": return "ℹ️ Aucun modèle configuré. Ouvre l'interface des paramètres → Onglet 1 → Modèles.";
            case "langMsgPermissionDenied": return "❌ %user%, vous n'avez pas la permission d'utiliser cette commande ! (Modérateurs/Broadcaster uniquement)";
            case "langMsgUpdateAvailable": return "🔔 Mise à jour Giveaway disponible ! Actuelle : v%currentVersion% → Nouvelle : v%latestVersion% | %url%";
            case "langMsgUpdateUpToDate": return "✅ Giveaway est à jour (v%currentVersion%).";
            case "langMsgUpdateCheckFailed": return "⚠️ Échec de la vérification de mise à jour (actuelle : v%currentVersion%). Voir les logs Streamer.bot.";
            case "langMsgUpdateDenied": return "❌ %user%, seul le broadcaster peut vérifier les mises à jour !";
            case "langMsgUpdateDownloadSuccess": return "📦 Mise à jour v%latestVersion% enregistrée (%filePath%) et copiée dans le presse-papiers ! Streamer.bot : Import → Ctrl+V → Import.";
            case "langMsgUpdateDownloadFileOnly": return "📦 Mise à jour v%latestVersion% enregistrée dans : %filePath% (copiez le contenu → Streamer.bot → Import).";
            case "langMsgUpdateDownloadFailed": return "❌ Échec du téléchargement de la mise à jour v%latestVersion%. Voir les logs Streamer.bot.";
            case "langMsgUpdateDownloadDenied": return "❌ %user%, seul le broadcaster peut télécharger les mises à jour !";
            default: return GetMessagesEn(key);
        }
    }

    private string GetMessagesPtBr(string key)
    {
        switch (key)
        {
            case "langMsgOpened": return "🎁 Sorteio iniciado: %prize%! Digite %command% [qtd] (Custo: %cost% %currency%/ticket, máx. %maxTickets% | Duração: %duration%)!";
            case "langMsgOpenedFree": return "🎁 Sorteio gratuito iniciado: %prize%! Digite %command% [qtd] (máx. %maxTickets% | Duração: %duration%)!";
            case "langMsgAlreadyOpen": return "⚠️ Já existe um sorteio ativo (%prize%)!";
            case "langMsgNotOpen": return "ℹ️ Nenhum sorteio está aberto no momento.";
            case "langMsgNotActive": return "ℹ️ Nenhum sorteio ativo no momento.";
            case "langMsgClosed": return "🔒 Sorteio '%prize%' encerrado! Participantes: %participants% | Tickets: %tickets%.";
            case "langMsgStatusOpen": return "🎁 Sorteio '%prize%' aberto! Participantes: %participants% | Tickets: %tickets% | Restante: %time% | Participar: %command%";
            case "langMsgStatusClosed": return "🔒 Sorteio '%prize%' fechado (%participants% participantes, %tickets% tickets) – pronto para sortear (!giveaway draw).";
            case "langMsgStatusPendingClaim": return "⏳ Sorteio '%prize%' aguardando %user%! Digite %claimCommand% (%seconds%s restantes).";
            case "langMsgStatusClaimed": return "🏆 Sorteio '%prize%' vencido e confirmado por %user%!";
            case "langMsgCancelled": return "🚫 Sorteio '%prize%' cancelado (reembolsos: %refunded%).";
            case "langMsgReset": return "🧹 Sorteio reiniciado.";
            case "langMsgReminder": return "⏰ Faltam apenas %time% para o sorteio '%prize%'! Participe com %command%!";
            case "langMsgUserExcludedAdmin": return "🚫 %target% foi excluído dos sorteios.";
            case "langMsgUserUnexcludedAdmin": return "✅ Exclusão de %target% removida.";
            case "langMsgJoined": return "🎟️ %user% comprou %added% ticket(s) (-%cost% %currency%)! Total: %tickets% tickets (%multiplier%, chance: %chance%%).";
            case "langMsgJoinedFree": return "🎟️ %user% entrou com %tickets% ticket(s) (%multiplier%, chance: %chance%%)!";
            case "langMsgInvalidTicketCount": return "❌ %user%, informe uma quantidade válida entre %min% e %max%.";
            case "langMsgAlreadyEntered": return "ℹ️ %user%, você já está participando com %tickets% ticket(s).";
            case "langMsgMaxTicketsReached": return "⚠️ %user%, máximo de %maxTickets% ticket(s) por pessoa.";
            case "langMsgInsufficientCurrency": return "❌ %user%, %currency% insuficientes! Necessário: %cost%, Saldo: %balance%.";
            case "langMsgCurrencyError": return "⚠️ %user%, falha ao verificar saldo. Tente novamente mais tarde.";
            case "langMsgMyTickets": return "🎟️ %user%: %tickets%/%maxTickets% tickets (%multiplier%) | Chance: %chance%% (%totalParticipants% participantes).";
            case "langMsgNotEntered": return "ℹ️ %user%, você ainda não entrou. Digite %command% para participar!";
            case "langMsgExcluded": return "🚫 %user%, sua conta está excluída deste sorteio.";
            case "langMsgRequireFollower": return "❌ %user%, você precisa seguir o canal para participar!";
            case "langMsgRequireFollowAge": return "❌ %user%, você precisa seguir o canal há pelo menos %required%!";
            case "langMsgFollowInfoMissing": return "⚠️ %user%, não foi possível verificar o status de seguidor (verifique o Streamer.bot).";
            case "langMsgRequireSub": return "❌ %user%, este sorteio é exclusivo para inscritos!";
            case "langMsgRequireVip": return "❌ %user%, este sorteio é exclusivo para VIPs!";
            case "langMsgRequireRank": return "❌ %user%, você precisa de pelo menos o rank \"%required%\" em %system% (atual: %rank%, faltam %needed% pontos)!";
            case "langMsgRankCheckEligible": return "✅ %user%, seu rank em %system% é \"%rank%\" (%points% pontos) — você está elegível para o sorteio!";
            case "langMsgRankCheckNotEligible": return "⏳ %user%, seu rank em %system% é \"%rank%\" (%points%/%requiredPoints% pontos) — faltam %needed% pontos para \"%required%\"!";
            case "langMsgRankCheckDisabled": return "ℹ️ %user%, nenhum rank é necessário para o sorteio no momento.";
            case "langMsgRankSystemNotFound": return "⚠️ %user%, o sistema de ranks \"%system%\" não foi encontrado no Streamer.bot.";
            case "langMsgNoParticipants": return "ℹ️ Sem participantes em '%prize%' – não é possível sortear.";
            case "langMsgNoEligibleReroll": return "ℹ️ Não há mais participantes disponíveis para reroll em '%prize%'.";
            case "langMsgDrawing": return "🎲 Sorteando vencedor para '%prize%'... Boa sorte!";
            case "langMsgWinnerClaim": return "🎉 Vencedor de '%prize%': %user% (%tickets% tickets, %chance%%)! Digite %claimCommand% em %seconds%s para confirmar!";
            case "langMsgWinnerInstant": return "🏆 Parabéns %user%! Você ganhou '%prize%' (%tickets% tickets, %chance%%)!";
            case "langMsgClaimed": return "✅ %user% confirmou o prêmio '%prize%'! Parabéns!";
            case "langMsgClaimTimeout": return "⌛ %user% não confirmou '%prize%' a tempo! Use !giveaway reroll.";
            case "langMsgClaimTimeoutReroll": return "⌛ %user% não confirmou '%prize%' a tempo! Iniciando reroll automático...";
            case "langMsgTemplateNotFound": return "❌ Modelo '%template%' não encontrado. Disponíveis: %templates%";
            case "langMsgTemplateList": return "📋 Modelos de sorteio: %templates%";
            case "langMsgNoTemplates": return "ℹ️ Nenhum modelo configurado ainda. Abra a GUI de configurações → Aba 1 → Modelos.";
            case "langMsgPermissionDenied": return "❌ %user%, você não tem permissão para usar este comando! (Apenas Moderadores/Broadcaster)";
            case "langMsgUpdateAvailable": return "🔔 Atualização de Giveaway disponível! Atual: v%currentVersion% → Nova: v%latestVersion% | %url%";
            case "langMsgUpdateUpToDate": return "✅ Giveaway está atualizado (v%currentVersion%).";
            case "langMsgUpdateCheckFailed": return "⚠️ Falha ao verificar atualizações (atual: v%currentVersion%). Veja os logs do Streamer.bot.";
            case "langMsgUpdateDenied": return "❌ %user%, apenas o broadcaster pode verificar atualizações!";
            case "langMsgUpdateDownloadSuccess": return "📦 Atualização v%latestVersion% salva (%filePath%) e copiada para a área de transferência! Streamer.bot: Import → Ctrl+V → Import.";
            case "langMsgUpdateDownloadFileOnly": return "📦 Atualização v%latestVersion% salva em: %filePath% (copie o conteúdo → Streamer.bot → Import).";
            case "langMsgUpdateDownloadFailed": return "❌ Falha ao baixar a atualização v%latestVersion%. Veja os logs do Streamer.bot.";
            case "langMsgUpdateDownloadDenied": return "❌ %user%, apenas o broadcaster pode baixar atualizações!";
            default: return GetMessagesEn(key);
        }
    }

    private string GetMessagesTr(string key)
    {
        switch (key)
        {
            case "langMsgOpened": return "🎁 Çekiliş başladı: %prize%! Katılmak için %command% [adet] yazın (Ücret: %cost% %currency%/bilet, maks. %maxTickets% | Süre: %duration%)!";
            case "langMsgOpenedFree": return "🎁 Ücretsiz çekiliş başladı: %prize%! Katılmak için %command% [adet] yazın (maks. %maxTickets% | Süre: %duration%)!";
            case "langMsgAlreadyOpen": return "⚠️ Zaten aktif bir çekiliş var (%prize%)!";
            case "langMsgNotOpen": return "ℹ️ Şu anda katılıma açık bir çekiliş yok.";
            case "langMsgNotActive": return "ℹ️ Şu anda aktif bir çekiliş yok.";
            case "langMsgClosed": return "🔒 '%prize%' çekilişi kapandı! Katılımcılar: %participants% | Biletler: %tickets%.";
            case "langMsgStatusOpen": return "🎁 '%prize%' çekilişi açık! Katılımcılar: %participants% | Biletler: %tickets% | Kalan: %time% | Katıl: %command%";
            case "langMsgStatusClosed": return "🔒 '%prize%' çekilişi kapalı (%participants% katılımcı, %tickets% bilet) – çekime hazır (!giveaway draw).";
            case "langMsgStatusPendingClaim": return "⏳ '%prize%' için %user% bekleniyor! %claimCommand% yaz (%seconds%s kaldı).";
            case "langMsgStatusClaimed": return "🏆 '%prize%' çekilişini %user% kazandı ve onayladı!";
            case "langMsgCancelled": return "🚫 '%prize%' çekilişi iptal edildi (iade: %refunded%).";
            case "langMsgReset": return "🧹 Çekiliş sıfırlandı.";
            case "langMsgReminder": return "⏰ '%prize%' çekilişi için son %time%! %command% ile katıl!";
            case "langMsgUserExcludedAdmin": return "🚫 %target% çekilişlerden hariç tutuldu.";
            case "langMsgUserUnexcludedAdmin": return "✅ %target% hariç tutma kaldırıldı.";
            case "langMsgJoined": return "🎟️ %user% %added% bilet aldı (-%cost% %currency%)! Toplam: %tickets% bilet (%multiplier%, şans: %chance%%).";
            case "langMsgJoinedFree": return "🎟️ %user% %tickets% bilet ile katıldı (%multiplier%, şans: %chance%%)!";
            case "langMsgInvalidTicketCount": return "❌ %user%, lütfen %min% ile %max% arasında geçerli bir bilet sayısı girin.";
            case "langMsgAlreadyEntered": return "ℹ️ %user%, zaten %tickets% bilet ile katıldın.";
            case "langMsgMaxTicketsReached": return "⚠️ %user%, kişi başı en fazla %maxTickets% bilet alınabilir.";
            case "langMsgInsufficientCurrency": return "❌ %user%, yeterli %currency% yok! Gerekli: %cost%, Bakiye: %balance%.";
            case "langMsgCurrencyError": return "⚠️ %user%, bakiye kontrolü başarısız. Lütfen daha sonra tekrar deneyin.";
            case "langMsgMyTickets": return "🎟️ %user%: %tickets%/%maxTickets% bilet (%multiplier%) | Şans: %chance%% (%totalParticipants% katılımcı).";
            case "langMsgNotEntered": return "ℹ️ %user%, henüz katılmadın. Katılmak için %command% yaz!";
            case "langMsgExcluded": return "🚫 %user%, hesabın bu çekilişten hariç tutulmuş.";
            case "langMsgRequireFollower": return "❌ %user%, katılmak için kanalı takip etmelisin!";
            case "langMsgRequireFollowAge": return "❌ %user%, katılmak için en az %required% takip ediyor olmalısın!";
            case "langMsgFollowInfoMissing": return "⚠️ %user%, takip durumu doğrulanamadı (Streamer.bot ayarını kontrol edin).";
            case "langMsgRequireSub": return "❌ %user%, bu çekiliş sadece aboneler içindir!";
            case "langMsgRequireVip": return "❌ %user%, bu çekiliş sadece VIP üyeler içindir!";
            case "langMsgRequireRank": return "❌ %user%, %system% sisteminde en az \"%required%\" rütbesi gerekiyor (mevcut: %rank%, %needed% puan eksik)!";
            case "langMsgRankCheckEligible": return "✅ %user%, %system% rütben \"%rank%\" (%points% puan) — çekilişe katılabilirsin!";
            case "langMsgRankCheckNotEligible": return "⏳ %user%, %system% rütben \"%rank%\" (%points%/%requiredPoints% puan) — \"%required%\" için %needed% puan daha gerekiyor!";
            case "langMsgRankCheckDisabled": return "ℹ️ %user%, çekiliş için şu anda rütbe şartı yok.";
            case "langMsgRankSystemNotFound": return "⚠️ %user%, \"%system%\" rütbe sistemi Streamer.bot içinde bulunamadı.";
            case "langMsgNoParticipants": return "ℹ️ '%prize%' çekilişinde katılımcı yok – çekim yapılamaz.";
            case "langMsgNoEligibleReroll": return "ℹ️ '%prize%' için yeniden çekilebilecek katılımcı kalmadı.";
            case "langMsgDrawing": return "🎲 '%prize%' kazananı çekiliyor... Bol şans!";
            case "langMsgWinnerClaim": return "🎉 '%prize%' kazananı: %user% (%tickets% bilet, %chance%% şans)! Onaylamak için %seconds%s içinde %claimCommand% yaz!";
            case "langMsgWinnerInstant": return "🏆 Tebrikler %user%! '%prize%' kazandın (%tickets% bilet, %chance%% şans)!";
            case "langMsgClaimed": return "✅ %user% '%prize%' ödülünü onayladı! Tebrikler!";
            case "langMsgClaimTimeout": return "⌛ %user% '%prize%' ödülünü zamanında onaylamadı! Yeni çekim için !giveaway reroll kullanın.";
            case "langMsgClaimTimeoutReroll": return "⌛ %user% '%prize%' ödülünü zamanında onaylamadı! Otomatik yeniden çekim başlıyor...";
            case "langMsgTemplateNotFound": return "❌ '%template%' şablonu bulunamadı. Mevcut şablonlar: %templates%";
            case "langMsgTemplateList": return "📋 Çekiliş şablonları: %templates%";
            case "langMsgNoTemplates": return "ℹ️ Henüz çekiliş şablonu oluşturulmadı. Ayarlar GUI → Sekme 1 → Şablonlar.";
            case "langMsgPermissionDenied": return "❌ %user%, bu komutu kullanma yetkiniz yok! (Sadece Moderatörler/Yayıncı)";
            case "langMsgUpdateAvailable": return "🔔 Giveaway güncellemesi mevcut! Mevcut: v%currentVersion% → Yeni: v%latestVersion% | %url%";
            case "langMsgUpdateUpToDate": return "✅ Giveaway güncel (v%currentVersion%).";
            case "langMsgUpdateCheckFailed": return "⚠️ Güncelleme kontrolü başarısız (mevcut: v%currentVersion%). Streamer.bot loglarını kontrol edin.";
            case "langMsgUpdateDenied": return "❌ %user%, güncelleme kontrolünü sadece yayıncı çalıştırabilir!";
            case "langMsgUpdateDownloadSuccess": return "📦 v%latestVersion% güncellemesi kaydedildi (%filePath%) ve panoya kopyalandı! Streamer.bot: Import → Ctrl+V → Import.";
            case "langMsgUpdateDownloadFileOnly": return "📦 v%latestVersion% güncellemesi şuraya kaydedildi: %filePath% (içeriği kopyala → Streamer.bot → Import).";
            case "langMsgUpdateDownloadFailed": return "❌ v%latestVersion% güncellemesi indirilemedi. Streamer.bot loglarını kontrol edin.";
            case "langMsgUpdateDownloadDenied": return "❌ %user%, güncellemeleri sadece yayıncı indirebilir!";
            default: return GetMessagesEn(key);
        }
    }

    private string GetMessagesNl(string key)
    {
        switch (key)
        {
            case "langMsgOpened": return "🎁 Giveaway gestart: %prize%! Typ %command% [aantal] (Kosten: %cost% %currency%/ticket, max %maxTickets% | Duur: %duration%)!";
            case "langMsgOpenedFree": return "🎁 Gratis giveaway gestart: %prize%! Typ %command% [aantal] (max %maxTickets% | Duur: %duration%)!";
            case "langMsgAlreadyOpen": return "⚠️ Er loopt al een giveaway (%prize%)!";
            case "langMsgNotOpen": return "ℹ️ Er is momenteel geen giveaway open voor deelname.";
            case "langMsgNotActive": return "ℹ️ Er is momenteel geen giveaway actief.";
            case "langMsgClosed": return "🔒 Giveaway '%prize%' gesloten! Deelnemers: %participants% | Tickets: %tickets%.";
            case "langMsgStatusOpen": return "🎁 Giveaway '%prize%' is open! Deelnemers: %participants% | Tickets: %tickets% | Resterend: %time% | Meedoen: %command%";
            case "langMsgStatusClosed": return "🔒 Giveaway '%prize%' is gesloten (%participants% deelnemers, %tickets% tickets) – klaar voor trekking (!giveaway draw).";
            case "langMsgStatusPendingClaim": return "⏳ Giveaway '%prize%' wacht op %user%! Typ %claimCommand% (nog %seconds%s).";
            case "langMsgStatusClaimed": return "🏆 Giveaway '%prize%' gewonnen en bevestigd door %user%!";
            case "langMsgCancelled": return "🚫 Giveaway '%prize%' geannuleerd (terugbetalingen: %refunded%).";
            case "langMsgReset": return "🧹 Giveaway is gereset.";
            case "langMsgReminder": return "⏰ Nog maar %time% voor de giveaway '%prize%'! Doe mee met %command%!";
            case "langMsgUserExcludedAdmin": return "🚫 %target% is uitgesloten van giveaways.";
            case "langMsgUserUnexcludedAdmin": return "✅ Uitsluiting voor %target% verwijderd.";
            case "langMsgJoined": return "🎟️ %user% kocht %added% ticket(s) (-%cost% %currency%)! Totaal: %tickets% tickets (%multiplier%, kans: %chance%%).";
            case "langMsgJoinedFree": return "🎟️ %user% doet mee met %tickets% ticket(s) (%multiplier%, kans: %chance%%)!";
            case "langMsgInvalidTicketCount": return "❌ %user%, geef een geldig aantal tickets tussen %min% en %max% op.";
            case "langMsgAlreadyEntered": return "ℹ️ %user%, je doet al mee met %tickets% ticket(s).";
            case "langMsgMaxTicketsReached": return "⚠️ %user%, maximaal %maxTickets% ticket(s) per persoon toegestaan.";
            case "langMsgInsufficientCurrency": return "❌ %user%, niet genoeg %currency%! Nodig: %cost%, Saldo: %balance%.";
            case "langMsgCurrencyError": return "⚠️ %user%, saldocontrole mislukt. Probeer het later opnieuw.";
            case "langMsgMyTickets": return "🎟️ %user%: %tickets%/%maxTickets% tickets (%multiplier%) | Winkans: %chance%% (%totalParticipants% deelnemers).";
            case "langMsgNotEntered": return "ℹ️ %user%, je doet nog niet mee. Typ %command%!";
            case "langMsgExcluded": return "🚫 %user%, je account is uitgesloten van deze giveaway.";
            case "langMsgRequireFollower": return "❌ %user%, je moet het kanaal volgen om mee te doen!";
            case "langMsgRequireFollowAge": return "❌ %user%, je moet het kanaal minstens %required% volgen!";
            case "langMsgFollowInfoMissing": return "⚠️ %user%, volgstatus kon niet worden gecontroleerd (controleer Streamer.bot-setup).";
            case "langMsgRequireSub": return "❌ %user%, deze giveaway is alleen voor abonnees!";
            case "langMsgRequireVip": return "❌ %user%, deze giveaway is alleen voor VIP's!";
            case "langMsgRequireRank": return "❌ %user%, je hebt minimaal rang \"%required%\" in %system% nodig (huidig: %rank%, nog %needed% punten nodig)!";
            case "langMsgRankCheckEligible": return "✅ %user%, je %system%-rang is \"%rank%\" (%points% punten) — je mag meedoen aan de giveaway!";
            case "langMsgRankCheckNotEligible": return "⏳ %user%, je %system%-rang is \"%rank%\" (%points%/%requiredPoints% punten) — nog %needed% punten nodig voor \"%required%\"!";
            case "langMsgRankCheckDisabled": return "ℹ️ %user%, er is momenteel geen rang vereist voor de giveaway.";
            case "langMsgRankSystemNotFound": return "⚠️ %user%, rangsysteem \"%system%\" niet gevonden in Streamer.bot.";
            case "langMsgNoParticipants": return "ℹ️ Geen deelnemers in '%prize%' – trekking niet mogelijk.";
            case "langMsgNoEligibleReroll": return "ℹ️ Geen deelnemers meer over voor een reroll in '%prize%'.";
            case "langMsgDrawing": return "🎲 Winnaar voor '%prize%' wordt getrokken... Veel succes!";
            case "langMsgWinnerClaim": return "🎉 Winnaar voor '%prize%': %user% (%tickets% tickets, %chance%% kans)! Typ %claimCommand% binnen %seconds%s om te bevestigen!";
            case "langMsgWinnerInstant": return "🏆 Gefeliciteerd %user%! Je wint '%prize%' (%tickets% tickets, %chance%% kans)!";
            case "langMsgClaimed": return "✅ %user% heeft '%prize%' bevestigd! Gefeliciteerd!";
            case "langMsgClaimTimeout": return "⌛ %user% heeft '%prize%' niet op tijd bevestigd! Gebruik !giveaway reroll.";
            case "langMsgClaimTimeoutReroll": return "⌛ %user% heeft '%prize%' niet op tijd bevestigd! Automatische reroll start...";
            case "langMsgTemplateNotFound": return "❌ Sjabloon '%template%' niet gevonden. Beschikbaar: %templates%";
            case "langMsgTemplateList": return "📋 Giveaway-sjablonen: %templates%";
            case "langMsgNoTemplates": return "ℹ️ Nog geen giveaway-sjablonen ingesteld. Open Instellingen-GUI → Tab 1 → Sjablonen.";
            case "langMsgPermissionDenied": return "❌ %user%, je hebt geen rechten voor dit commando! (Alleen Moderators/Broadcaster)";
            case "langMsgUpdateAvailable": return "🔔 Giveaway-update beschikbaar! Huidig: v%currentVersion% → Nieuw: v%latestVersion% | %url%";
            case "langMsgUpdateUpToDate": return "✅ Giveaway is up-to-date (v%currentVersion%).";
            case "langMsgUpdateCheckFailed": return "⚠️ Update-controle mislukt (huidig: v%currentVersion%). Controleer de Streamer.bot-logs.";
            case "langMsgUpdateDenied": return "❌ %user%, alleen de broadcaster mag op updates controleren!";
            case "langMsgUpdateDownloadSuccess": return "📦 Update v%latestVersion% opgeslagen (%filePath%) & naar klembord gekopieerd! Streamer.bot: Import → Ctrl+V → Import.";
            case "langMsgUpdateDownloadFileOnly": return "📦 Update v%latestVersion% opgeslagen in: %filePath% (kopieer inhoud → Streamer.bot → Import).";
            case "langMsgUpdateDownloadFailed": return "❌ Downloaden van update v%latestVersion% mislukt. Controleer de Streamer.bot-logs.";
            case "langMsgUpdateDownloadDenied": return "❌ %user%, alleen de broadcaster mag updates downloaden!";
            default: return GetMessagesEn(key);
        }
    }

    private string GetMessagesPl(string key)
    {
        switch (key)
        {
            case "langMsgOpened": return "🎁 Giveaway rozpoczęty: %prize%! Wpisz %command% [ilość] (Koszt: %cost% %currency%/los, maks. %maxTickets% | Czas: %duration%)!";
            case "langMsgOpenedFree": return "🎁 Darmowy giveaway rozpoczęty: %prize%! Wpisz %command% [ilość] (maks. %maxTickets% | Czas: %duration%)!";
            case "langMsgAlreadyOpen": return "⚠️ Giveaway (%prize%) jest już w trakcie!";
            case "langMsgNotOpen": return "ℹ️ Obecnie żaden giveaway nie jest otwarty.";
            case "langMsgNotActive": return "ℹ️ Obecnie żaden giveaway nie jest aktywny.";
            case "langMsgClosed": return "🔒 Giveaway '%prize%' zamknięty! Uczestnicy: %participants% | Losy: %tickets%.";
            case "langMsgStatusOpen": return "🎁 Giveaway '%prize%' trwa! Uczestnicy: %participants% | Losy: %tickets% | Pozostało: %time% | Dołącz: %command%";
            case "langMsgStatusClosed": return "🔒 Giveaway '%prize%' zamknięty (%participants% uczestników, %tickets% losów) – gotowy do losowania (!giveaway draw).";
            case "langMsgStatusPendingClaim": return "⏳ Giveaway '%prize%' czeka na %user%! Wpisz %claimCommand% (pozostało %seconds%s).";
            case "langMsgStatusClaimed": return "🏆 Giveaway '%prize%' wygrany i potwierdzony przez %user%!";
            case "langMsgCancelled": return "🚫 Giveaway '%prize%' anulowany (zwroty: %refunded%).";
            case "langMsgReset": return "🧹 Giveaway został zresetowany.";
            case "langMsgReminder": return "⏰ Zostało tylko %time% na giveaway '%prize%'! Dołącz przez %command%!";
            case "langMsgUserExcludedAdmin": return "🚫 %target% został wykluczony z giveawayów.";
            case "langMsgUserUnexcludedAdmin": return "✅ Usunięto wykluczenie dla %target%.";
            case "langMsgJoined": return "🎟️ %user% kupił %added% los(ów) (-%cost% %currency%)! Razem: %tickets% losów (%multiplier%, szansa: %chance%%).";
            case "langMsgJoinedFree": return "🎟️ %user% dołączył z %tickets% los(ami) (%multiplier%, szansa: %chance%%)!";
            case "langMsgInvalidTicketCount": return "❌ %user%, podaj prawidłową liczbę losów od %min% do %max%.";
            case "langMsgAlreadyEntered": return "ℹ️ %user%, już bierzesz udział z %tickets% los(ami).";
            case "langMsgMaxTicketsReached": return "⚠️ %user%, maksymalnie %maxTickets% los(ów) na osobę.";
            case "langMsgInsufficientCurrency": return "❌ %user%, za mało %currency%! Wymagane: %cost%, Saldo: %balance%.";
            case "langMsgCurrencyError": return "⚠️ %user%, błąd sprawdzania salda. Spróbuj ponownie później.";
            case "langMsgMyTickets": return "🎟️ %user%: %tickets%/%maxTickets% losów (%multiplier%) | Szansa: %chance%% (%totalParticipants% uczestników).";
            case "langMsgNotEntered": return "ℹ️ %user%, jeszcze nie bierzesz udziału. Wpisz %command%!";
            case "langMsgExcluded": return "🚫 %user%, Twoje konto jest wykluczone z tego giveawaya.";
            case "langMsgRequireFollower": return "❌ %user%, musisz obserwować kanał, aby wziąć udział!";
            case "langMsgRequireFollowAge": return "❌ %user%, musisz obserwować kanał przez co najmniej %required%!";
            case "langMsgFollowInfoMissing": return "⚠️ %user%, nie można sprawdzić statusu obserwowania (sprawdź konfigurację Streamer.bot).";
            case "langMsgRequireSub": return "❌ %user%, ten giveaway jest tylko dla subskrybentów!";
            case "langMsgRequireVip": return "❌ %user%, ten giveaway jest tylko dla VIP-ów!";
            case "langMsgRequireRank": return "❌ %user%, wymagana jest co najmniej ranga \"%required%\" w %system% (obecna: %rank%, brakuje %needed% pkt)!";
            case "langMsgRankCheckEligible": return "✅ %user%, twoja ranga %system% to \"%rank%\" (%points% pkt) — możesz wziąć udział w giveawayu!";
            case "langMsgRankCheckNotEligible": return "⏳ %user%, twoja ranga %system% to \"%rank%\" (%points%/%requiredPoints% pkt) — brakuje %needed% pkt do \"%required%\"!";
            case "langMsgRankCheckDisabled": return "ℹ️ %user%, obecnie żadna ranga nie jest wymagana do udziału w giveawayu.";
            case "langMsgRankSystemNotFound": return "⚠️ %user%, nie znaleziono systemu rang \"%system%\" w Streamer.bot.";
            case "langMsgNoParticipants": return "ℹ️ Brak uczestników w '%prize%' – nie można wylosować.";
            case "langMsgNoEligibleReroll": return "ℹ️ Brak pozostałych uczestników do ponownego losowania '%prize%'.";
            case "langMsgDrawing": return "🎲 Losowanie zwycięzcy '%prize%'... Powodzenia!";
            case "langMsgWinnerClaim": return "🎉 Zwycięzca '%prize%': %user% (%tickets% losów, %chance%% szansy)! Wpisz %claimCommand% w ciągu %seconds%s, aby potwierdzić!";
            case "langMsgWinnerInstant": return "🏆 Gratulacje %user%! Wygrywasz '%prize%' (%tickets% losów, %chance%% szansy)!";
            case "langMsgClaimed": return "✅ %user% potwierdził nagrodę '%prize%'! Gratulacje!";
            case "langMsgClaimTimeout": return "⌛ %user% nie potwierdził '%prize%' na czas! Użyj !giveaway reroll.";
            case "langMsgClaimTimeoutReroll": return "⌛ %user% nie potwierdził '%prize%' na czas! Rozpoczynam automatyczne ponowne losowanie...";
            case "langMsgTemplateNotFound": return "❌ Nie znaleziono szablonu '%template%'. Dostępne: %templates%";
            case "langMsgTemplateList": return "📋 Szablony giveaway: %templates%";
            case "langMsgNoTemplates": return "ℹ️ Brak skonfigurowanych szablonów. Otwórz GUI ustawień → Zakładka 1 → Szablony.";
            case "langMsgPermissionDenied": return "❌ %user%, nie masz uprawnień do użycia tej komendy! (Tylko Moderatorzy/Streamer)";
            case "langMsgUpdateAvailable": return "🔔 Dostępna aktualizacja Giveaway! Obecna: v%currentVersion% → Nowa: v%latestVersion% | %url%";
            case "langMsgUpdateUpToDate": return "✅ Giveaway jest aktualny (v%currentVersion%).";
            case "langMsgUpdateCheckFailed": return "⚠️ Sprawdzanie aktualizacji nie powiodło się (obecna: v%currentVersion%). Sprawdź logi Streamer.bot.";
            case "langMsgUpdateDenied": return "❌ %user%, tylko streamer może sprawdzać aktualizacje!";
            case "langMsgUpdateDownloadSuccess": return "📦 Aktualizacja v%latestVersion% zapisana (%filePath%) i skopiowana do schowka! Streamer.bot: Import → Ctrl+V → Import.";
            case "langMsgUpdateDownloadFileOnly": return "📦 Aktualizacja v%latestVersion% zapisana w: %filePath% (skopiuj zawartość → Streamer.bot → Import).";
            case "langMsgUpdateDownloadFailed": return "❌ Pobieranie aktualizacji v%latestVersion% nie powiodło się. Sprawdź logi Streamer.bot.";
            case "langMsgUpdateDownloadDenied": return "❌ %user%, tylko streamer może pobierać aktualizacje!";
            default: return GetMessagesEn(key);
        }
    }

    // =========================================================================
    // 13 - ATOMIC JSON SETTINGS PERSISTENCE, 10-BACKUP ROTATION & LEGACY MIGRATION
    // =========================================================================
    public class GiveawayTemplate
    {
        public string Key { get; set; } = "vorlage";
        public string Prize { get; set; } = "Mystery Prize";
        public int DurationMin { get; set; } = 5;
        public string JoinCommand { get; set; } = "";
        public string ClaimCommand { get; set; } = "";
        public string CurrencySystem { get; set; } = ""; // "" = Globaler Standard, or uservar / streamelements / none
        public int TicketCost { get; set; } = 100;
        public int MinTicketsPerUser { get; set; } = 1;
        public int MaxTicketsPerUser { get; set; } = 10;
        public bool AllowTopUp { get; set; } = true;
        public double SubMultiplier { get; set; } = 2.0;
        public double VipMultiplier { get; set; } = 1.5;
        public double FollowerMultiplier { get; set; } = 1.0;
        public string MultiplierMode { get; set; } = "highest";
        public bool RequireFollower { get; set; } = false;
        public int MinFollowDays { get; set; } = 0;
        public int MinFollowMinutes { get; set; } = 0;
        public bool RequireSubscriber { get; set; } = false;
        public bool RequireVip { get; set; } = false;
        public string RankSystemName { get; set; } = "";
        public string RequiredRank { get; set; } = "";
        public bool RequireClaim { get; set; } = true;
        public int ClaimTimeoutSec { get; set; } = 60;
        public bool AutoRerollOnClaimTimeout { get; set; } = false;
        public bool AutoDrawOnClose { get; set; } = true;
        public string WinnerActionName { get; set; } = "";

        public GiveawayTemplate Clone()
        {
            return new GiveawayTemplate
            {
                Key = Key,
                Prize = Prize,
                DurationMin = DurationMin,
                JoinCommand = JoinCommand,
                ClaimCommand = ClaimCommand,
                CurrencySystem = CurrencySystem,
                TicketCost = TicketCost,
                MinTicketsPerUser = MinTicketsPerUser,
                MaxTicketsPerUser = MaxTicketsPerUser,
                AllowTopUp = AllowTopUp,
                SubMultiplier = SubMultiplier,
                VipMultiplier = VipMultiplier,
                FollowerMultiplier = FollowerMultiplier,
                MultiplierMode = MultiplierMode,
                RequireFollower = RequireFollower,
                MinFollowDays = MinFollowDays,
                MinFollowMinutes = MinFollowMinutes,
                RequireSubscriber = RequireSubscriber,
                RequireVip = RequireVip,
                RankSystemName = RankSystemName,
                RequiredRank = RequiredRank,
                RequireClaim = RequireClaim,
                ClaimTimeoutSec = ClaimTimeoutSec,
                AutoRerollOnClaimTimeout = AutoRerollOnClaimTimeout,
                AutoDrawOnClose = AutoDrawOnClose,
                WinnerActionName = WinnerActionName
            };
        }

        public static GiveawayTemplate FromSettings(PluginSettings s, string key)
        {
            PluginSettings src = s ?? new PluginSettings();
            return new GiveawayTemplate
            {
                Key = key ?? "vorlage",
                Prize = src.DefaultPrize ?? "Mystery Prize",
                DurationMin = src.DefaultDurationMin,
                JoinCommand = "",
                ClaimCommand = "",
                CurrencySystem = "",
                TicketCost = src.TicketCost,
                MinTicketsPerUser = src.MinTicketsPerUser,
                MaxTicketsPerUser = src.MaxTicketsPerUser,
                AllowTopUp = src.AllowTopUp,
                SubMultiplier = src.SubMultiplier,
                VipMultiplier = src.VipMultiplier,
                FollowerMultiplier = src.FollowerMultiplier,
                MultiplierMode = src.MultiplierMode ?? "highest",
                RequireFollower = src.RequireFollower,
                MinFollowDays = src.MinFollowDays,
                MinFollowMinutes = src.MinFollowMinutes,
                RequireSubscriber = src.RequireSubscriber,
                RequireVip = src.RequireVip,
                RankSystemName = src.RankSystemName ?? "",
                RequiredRank = src.RequiredRank ?? "",
                RequireClaim = src.RequireClaim,
                ClaimTimeoutSec = src.ClaimTimeoutSec,
                AutoRerollOnClaimTimeout = src.AutoRerollOnClaimTimeout,
                AutoDrawOnClose = src.AutoDrawOnClose,
                WinnerActionName = src.WinnerActionName ?? ""
            };
        }
    }

    public class PluginSettings
    {
        // 1. General & Timing
        public string DefaultPrize { get; set; } = "Mystery Prize";
        public int DefaultDurationMin { get; set; } = 5;
        public bool AutoDrawOnClose { get; set; } = true;
        public int DrawDurationMs { get; set; } = 6500;
        public bool OverlayAutoShow { get; set; } = true;
        public int OverlayAutoHideSec { get; set; } = 30;
        public string WinnerActionName { get; set; } = "";
        public string JoinCommand { get; set; } = "!join";
        public string TickTimerId { get; set; } = DefaultTickTimerId;

        // 2. Tickets & Role Multipliers
        public int TicketCost { get; set; } = 100;
        public int MinTicketsPerUser { get; set; } = 1;
        public int MaxTicketsPerUser { get; set; } = 10;
        public bool AllowTopUp { get; set; } = true;
        public double SubMultiplier { get; set; } = 2.0;
        public double VipMultiplier { get; set; } = 1.5;
        public double FollowerMultiplier { get; set; } = 1.0;
        public string MultiplierMode { get; set; } = "highest";

        // 3. Currency (NO StreamElements JWT stored here!)
        public string CurrencySystem { get; set; } = "uservar";
        public string CurrencyVarName { get; set; } = "points";
        public string CurrencyLabel { get; set; } = "Rubine";
        public string StreamElementsChannelId { get; set; } = "";
        public bool RefundOnCancel { get; set; } = true;

        // 4. Eligibility & Exclusions
        public string ExcludedGroups { get; set; } = "Bots";
        public string ExcludedUsers { get; set; } = "";
        public bool ExcludeBroadcaster { get; set; } = true;
        public bool RequireFollower { get; set; } = false;
        public int MinFollowDays { get; set; } = 0;
        public int MinFollowMinutes { get; set; } = 0;
        public bool RequireSubscriber { get; set; } = false;
        public bool RequireVip { get; set; } = false;
        public string RankSystemName { get; set; } = "";
        public string RequiredRank { get; set; } = "";

        // 5. Claim & Reminders
        public bool RequireClaim { get; set; } = true;
        public string ClaimCommand { get; set; } = "!claim";
        public int ClaimTimeoutSec { get; set; } = 60;
        public bool AutoRerollOnClaimTimeout { get; set; } = false;
        public bool AnnounceEntries { get; set; } = true;
        public string ReminderSeconds { get; set; } = "60,10";

        // 6. Standard Core Settings
        public string Language { get; set; } = "";
        public Dictionary<string, string> CustomMessages { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);
        public string UpdateChannel { get; set; } = DefaultUpdateChannel;
        public bool CheckForUpdates { get; set; } = true;
        public bool UpdateNotifyChat { get; set; } = true;
        public bool DebugMode { get; set; } = false;

        // 7. Giveaway Templates & Default Template
        public string DefaultTemplateKey { get; set; } = "";
        public List<GiveawayTemplate> Templates { get; set; } = new List<GiveawayTemplate>();

        // 8. Stream Deck & Online Deck Sync
        public bool StreamDeckEnabled { get; set; } = false;
        public string StreamDeckButtonId { get; set; } = "";
        public string StreamDeckIndicatorButtonId { get; set; } = "";
        public bool StreamDeckInvertState { get; set; } = false;
        public bool OnlineDeckEnabled { get; set; } = false;
        public string OnlineDeckId { get; set; } = "";
        public string OnlineDeckItemId { get; set; } = "";
        public string OnlineDeckIndicatorItemId { get; set; } = "";
        public bool OnlineDeckInvertState { get; set; } = false;
        public string DeckIndicatorTitleFormat { get; set; } = "👥 %participants%";
        public string DeckIndicatorIdleTitle { get; set; } = "—";

        public static PluginSettings CreateDefaults()
        {
            return new PluginSettings();
        }

        public PluginSettings Clone()
        {
            var copy = new PluginSettings
            {
                DefaultPrize = DefaultPrize,
                DefaultDurationMin = DefaultDurationMin,
                AutoDrawOnClose = AutoDrawOnClose,
                DrawDurationMs = DrawDurationMs,
                OverlayAutoShow = OverlayAutoShow,
                OverlayAutoHideSec = OverlayAutoHideSec,
                WinnerActionName = WinnerActionName,
                JoinCommand = JoinCommand,
                TickTimerId = TickTimerId,

                StreamDeckEnabled = StreamDeckEnabled,
                StreamDeckButtonId = StreamDeckButtonId,
                StreamDeckIndicatorButtonId = StreamDeckIndicatorButtonId,
                StreamDeckInvertState = StreamDeckInvertState,
                OnlineDeckEnabled = OnlineDeckEnabled,
                OnlineDeckId = OnlineDeckId,
                OnlineDeckItemId = OnlineDeckItemId,
                OnlineDeckIndicatorItemId = OnlineDeckIndicatorItemId,
                OnlineDeckInvertState = OnlineDeckInvertState,
                DeckIndicatorTitleFormat = DeckIndicatorTitleFormat,
                DeckIndicatorIdleTitle = DeckIndicatorIdleTitle,

                TicketCost = TicketCost,
                MinTicketsPerUser = MinTicketsPerUser,
                MaxTicketsPerUser = MaxTicketsPerUser,
                AllowTopUp = AllowTopUp,
                SubMultiplier = SubMultiplier,
                VipMultiplier = VipMultiplier,
                FollowerMultiplier = FollowerMultiplier,
                MultiplierMode = MultiplierMode,

                CurrencySystem = CurrencySystem,
                CurrencyVarName = CurrencyVarName,
                CurrencyLabel = CurrencyLabel,
                StreamElementsChannelId = StreamElementsChannelId,
                RefundOnCancel = RefundOnCancel,

                ExcludedGroups = ExcludedGroups,
                ExcludedUsers = ExcludedUsers,
                ExcludeBroadcaster = ExcludeBroadcaster,
                RequireFollower = RequireFollower,
                MinFollowDays = MinFollowDays,
                MinFollowMinutes = MinFollowMinutes,
                RequireSubscriber = RequireSubscriber,
                RequireVip = RequireVip,
                RankSystemName = RankSystemName,
                RequiredRank = RequiredRank,

                RequireClaim = RequireClaim,
                ClaimCommand = ClaimCommand,
                ClaimTimeoutSec = ClaimTimeoutSec,
                AutoRerollOnClaimTimeout = AutoRerollOnClaimTimeout,
                AnnounceEntries = AnnounceEntries,
                ReminderSeconds = ReminderSeconds,

                Language = Language,
                UpdateChannel = UpdateChannel,
                CheckForUpdates = CheckForUpdates,
                UpdateNotifyChat = UpdateNotifyChat,
                DebugMode = DebugMode,
                CustomMessages = new Dictionary<string, string>(StringComparer.Ordinal),

                DefaultTemplateKey = DefaultTemplateKey,
                Templates = new List<GiveawayTemplate>()
            };

            if (CustomMessages != null)
            {
                foreach (var kv in CustomMessages)
                {
                    if (!string.IsNullOrEmpty(kv.Key))
                        copy.CustomMessages[kv.Key] = kv.Value ?? "";
                }
            }
            if (Templates != null)
            {
                for (int i = 0; i < Templates.Count; i++)
                {
                    if (Templates[i] != null)
                        copy.Templates.Add(Templates[i].Clone());
                }
            }
            return copy;
        }
    }

    private string NormalizeTemplateKey(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        string cleaned = StripControlChars(raw).Trim().ToLowerInvariant();
        var sb = new StringBuilder(cleaned.Length);
        for (int i = 0; i < cleaned.Length; i++)
        {
            char c = cleaned[i];
            if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-')
            {
                sb.Append(c);
            }
            else if (char.IsWhiteSpace(c))
            {
                if (sb.Length > 0 && sb[sb.Length - 1] != '-')
                    sb.Append('-');
            }
        }
        string key = sb.ToString().Trim('-');
        if (key.Length > 32) key = key.Substring(0, 32).TrimEnd('-');
        return SafeTemplateKeyRegex.IsMatch(key) ? key : "";
    }

    private GiveawayTemplate FindTemplateByKey(PluginSettings settings, string key)
    {
        if (settings == null || settings.Templates == null || string.IsNullOrWhiteSpace(key))
            return null;
        string norm = NormalizeTemplateKey(key);
        if (string.IsNullOrEmpty(norm)) return null;
        for (int i = 0; i < settings.Templates.Count; i++)
        {
            GiveawayTemplate t = settings.Templates[i];
            if (t != null && string.Equals(t.Key, norm, StringComparison.OrdinalIgnoreCase))
                return t;
        }
        return null;
    }

    private GiveawayTemplate NormalizeTemplate(GiveawayTemplate raw)
    {
        if (raw == null) return null;
        string key = NormalizeTemplateKey(raw.Key);
        if (string.IsNullOrEmpty(key)) return null;

        GiveawayTemplate t = raw.Clone();
        t.Key = key;
        t.Prize = SanitizePrize(t.Prize);
        t.DurationMin = ClampInt(t.DurationMin, 0, 1440);
        t.JoinCommand = string.IsNullOrWhiteSpace(t.JoinCommand)
            ? ""
            : NormalizeCommandToken(t.JoinCommand, "!join");
        t.ClaimCommand = string.IsNullOrWhiteSpace(t.ClaimCommand)
            ? ""
            : NormalizeCommandToken(t.ClaimCommand, "!claim");
        t.CurrencySystem = string.IsNullOrWhiteSpace(t.CurrencySystem)
            ? ""
            : NormalizeCurrencySystem(t.CurrencySystem);
        t.TicketCost = t.CurrencySystem == "none" ? 0 : ClampInt(t.TicketCost, 0, 10000000);
        t.MinTicketsPerUser = ClampInt(t.MinTicketsPerUser, 1, 1000);
        t.MaxTicketsPerUser = ClampInt(t.MaxTicketsPerUser, t.MinTicketsPerUser, 10000);
        t.SubMultiplier = ClampDouble(t.SubMultiplier, 1.0, 100.0);
        t.VipMultiplier = ClampDouble(t.VipMultiplier, 1.0, 100.0);
        t.FollowerMultiplier = ClampDouble(t.FollowerMultiplier, 1.0, 100.0);
        t.MultiplierMode = NormalizeMultiplierMode(t.MultiplierMode);
        t.MinFollowDays = ClampInt(t.MinFollowDays, 0, 10000);
        t.MinFollowMinutes = ClampInt(t.MinFollowMinutes, 0, 10000000);
        t.RankSystemName = StripControlChars(t.RankSystemName ?? "").Trim();
        t.RequiredRank = StripControlChars(t.RequiredRank ?? "").Trim();
        t.ClaimTimeoutSec = ClampInt(t.ClaimTimeoutSec, 10, 600);
        t.WinnerActionName = StripControlChars(t.WinnerActionName ?? "").Trim();
        return t;
    }

    private PluginSettings NormalizeSettings(PluginSettings raw)
    {
        PluginSettings s = raw != null ? raw.Clone() : new PluginSettings();

        s.DefaultPrize = SanitizePrize(s.DefaultPrize);
        s.DefaultDurationMin = ClampInt(s.DefaultDurationMin, 0, 1440);
        s.DrawDurationMs = ClampInt(s.DrawDurationMs, 0, 20000);
        s.OverlayAutoHideSec = ClampInt(s.OverlayAutoHideSec, 0, 3600);
        s.WinnerActionName = StripControlChars(s.WinnerActionName ?? "").Trim();
        s.JoinCommand = NormalizeCommandToken(s.JoinCommand, "!join");
        s.TickTimerId = string.IsNullOrWhiteSpace(s.TickTimerId)
            ? DefaultTickTimerId
            : StripControlChars(s.TickTimerId).Trim();

        s.TicketCost = ClampInt(s.TicketCost, 0, 10000000);
        s.MinTicketsPerUser = ClampInt(s.MinTicketsPerUser, 1, 1000);
        s.MaxTicketsPerUser = ClampInt(s.MaxTicketsPerUser, s.MinTicketsPerUser, 10000);
        s.SubMultiplier = ClampDouble(s.SubMultiplier, 1.0, 100.0);
        s.VipMultiplier = ClampDouble(s.VipMultiplier, 1.0, 100.0);
        s.FollowerMultiplier = ClampDouble(s.FollowerMultiplier, 1.0, 100.0);
        s.MultiplierMode = NormalizeMultiplierMode(s.MultiplierMode);

        s.CurrencySystem = NormalizeCurrencySystem(s.CurrencySystem);
        string varName = StripControlChars(s.CurrencyVarName ?? "").Trim();
        s.CurrencyVarName = SafeVarNameRegex.IsMatch(varName) ? varName : "points";
        s.CurrencyLabel = s.CurrencyLabel == null
            ? "Rubine"
            : SanitizeLabel(s.CurrencyLabel, "Rubine");
        s.StreamElementsChannelId = StripControlChars(s.StreamElementsChannelId ?? "").Trim();

        s.ExcludedGroups = StripControlChars(s.ExcludedGroups ?? "").Trim();
        s.ExcludedUsers = StripControlChars(s.ExcludedUsers ?? "").Trim();
        s.MinFollowDays = ClampInt(s.MinFollowDays, 0, 10000);
        s.MinFollowMinutes = ClampInt(s.MinFollowMinutes, 0, 10000000);
        s.RankSystemName = StripControlChars(s.RankSystemName ?? "").Trim();
        s.RequiredRank = StripControlChars(s.RequiredRank ?? "").Trim();

        s.ClaimCommand = NormalizeCommandToken(s.ClaimCommand, "!claim");
        s.ClaimTimeoutSec = ClampInt(s.ClaimTimeoutSec, 10, 600);
        s.ReminderSeconds = StripControlChars(s.ReminderSeconds ?? "").Trim();

        s.Language = NormalizeLanguage(s.Language);
        s.UpdateChannel = NormalizeUpdateChannel(s.UpdateChannel);
        if (s.CustomMessages == null)
            s.CustomMessages = new Dictionary<string, string>(StringComparer.Ordinal);

        var normalizedTemplates = new List<GiveawayTemplate>();
        var seenTemplateKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (s.Templates != null)
        {
            for (int i = 0; i < s.Templates.Count; i++)
            {
                GiveawayTemplate nt = NormalizeTemplate(s.Templates[i]);
                if (nt != null && seenTemplateKeys.Add(nt.Key))
                    normalizedTemplates.Add(nt);
            }
        }
        s.Templates = normalizedTemplates;

        string defKey = NormalizeTemplateKey(s.DefaultTemplateKey);
        s.DefaultTemplateKey = (!string.IsNullOrEmpty(defKey) && seenTemplateKeys.Contains(defKey)) ? defKey : "";

        return s;
    }

    private bool TryGetSettingValueByGlobalVar(PluginSettings s, string globalVarName, out string value)
    {
        value = null;
        if (s == null || string.IsNullOrEmpty(globalVarName)) return false;

        switch (globalVarName)
        {
            case VarLanguage: value = s.Language; return true;
            case VarDefaultPrize: value = s.DefaultPrize; return true;
            case VarDefaultDurationMin: value = s.DefaultDurationMin.ToString(CultureInfo.InvariantCulture); return true;
            case VarAutoDrawOnClose: value = s.AutoDrawOnClose ? "true" : "false"; return true;
            case VarDrawDurationMs: value = s.DrawDurationMs.ToString(CultureInfo.InvariantCulture); return true;
            case VarOverlayAutoShow: value = s.OverlayAutoShow ? "true" : "false"; return true;
            case VarOverlayAutoHideSec: value = s.OverlayAutoHideSec.ToString(CultureInfo.InvariantCulture); return true;
            case VarWinnerActionName: value = s.WinnerActionName; return true;
            case VarJoinCommand: value = s.JoinCommand; return true;
            case VarTickTimerId: value = s.TickTimerId; return true;

            case VarStreamDeckEnabled: value = s.StreamDeckEnabled ? "true" : "false"; return true;
            case VarStreamDeckButtonId: value = s.StreamDeckButtonId ?? ""; return true;
            case VarStreamDeckIndicatorButtonId: value = s.StreamDeckIndicatorButtonId ?? ""; return true;
            case VarStreamDeckInvertState: value = s.StreamDeckInvertState ? "true" : "false"; return true;
            case VarOnlineDeckEnabled: value = s.OnlineDeckEnabled ? "true" : "false"; return true;
            case VarOnlineDeckId: value = s.OnlineDeckId ?? ""; return true;
            case VarOnlineDeckItemId: value = s.OnlineDeckItemId ?? ""; return true;
            case VarOnlineDeckIndicatorItemId: value = s.OnlineDeckIndicatorItemId ?? ""; return true;
            case VarOnlineDeckInvertState: value = s.OnlineDeckInvertState ? "true" : "false"; return true;
            case VarDeckIndicatorTitleFormat: value = s.DeckIndicatorTitleFormat ?? "👥 %participants%"; return true;
            case VarDeckIndicatorIdleTitle: value = s.DeckIndicatorIdleTitle ?? "—"; return true;

            case VarTicketCost: value = s.TicketCost.ToString(CultureInfo.InvariantCulture); return true;
            case VarMinTicketsPerUser: value = s.MinTicketsPerUser.ToString(CultureInfo.InvariantCulture); return true;
            case VarMaxTicketsPerUser: value = s.MaxTicketsPerUser.ToString(CultureInfo.InvariantCulture); return true;
            case VarAllowTopUp: value = s.AllowTopUp ? "true" : "false"; return true;
            case VarSubMultiplier: value = s.SubMultiplier.ToString(CultureInfo.InvariantCulture); return true;
            case VarVipMultiplier: value = s.VipMultiplier.ToString(CultureInfo.InvariantCulture); return true;
            case VarFollowerMultiplier: value = s.FollowerMultiplier.ToString(CultureInfo.InvariantCulture); return true;
            case VarMultiplierMode: value = s.MultiplierMode; return true;

            case VarCurrencySystem: value = s.CurrencySystem; return true;
            case VarCurrencyVarName: value = s.CurrencyVarName; return true;
            case VarCurrencyLabel: value = s.CurrencyLabel; return true;
            case VarStreamElementsChannelId: value = s.StreamElementsChannelId; return true;
            case VarRefundOnCancel: value = s.RefundOnCancel ? "true" : "false"; return true;

            case VarExcludedGroups: value = s.ExcludedGroups; return true;
            case VarExcludedUsers: value = s.ExcludedUsers; return true;
            case VarExcludeBroadcaster: value = s.ExcludeBroadcaster ? "true" : "false"; return true;
            case VarRequireFollower: value = s.RequireFollower ? "true" : "false"; return true;
            case VarMinFollowDays: value = s.MinFollowDays.ToString(CultureInfo.InvariantCulture); return true;
            case VarMinFollowMinutes: value = s.MinFollowMinutes.ToString(CultureInfo.InvariantCulture); return true;
            case VarRequireSubscriber: value = s.RequireSubscriber ? "true" : "false"; return true;
            case VarRequireVip: value = s.RequireVip ? "true" : "false"; return true;
            case VarRankSystemName: value = s.RankSystemName; return true;
            case VarRequiredRank: value = s.RequiredRank; return true;

            case VarRequireClaim: value = s.RequireClaim ? "true" : "false"; return true;
            case VarClaimCommand: value = s.ClaimCommand; return true;
            case VarClaimTimeoutSec: value = s.ClaimTimeoutSec.ToString(CultureInfo.InvariantCulture); return true;
            case VarAutoRerollOnClaimTimeout: value = s.AutoRerollOnClaimTimeout ? "true" : "false"; return true;

            case VarAnnounceEntries: value = s.AnnounceEntries ? "true" : "false"; return true;
            case VarReminderSeconds: value = s.ReminderSeconds; return true;

            case VarCheckForUpdates: value = s.CheckForUpdates ? "true" : "false"; return true;
            case VarUpdateNotifyChat: value = s.UpdateNotifyChat ? "true" : "false"; return true;
            case VarUpdateChannel: value = s.UpdateChannel; return true;
            case VarDebugMode: value = s.DebugMode ? "true" : "false"; return true;
            default: return false;
        }
    }

    protected PluginSettings LoadSettings(bool forceReload = false)
    {
        string path = GetSettingsFilePath();
        lock (StateLock)
        {
            try
            {
                if (File.Exists(path))
                {
                    DateTime writeUtc = File.GetLastWriteTimeUtc(path);
                    if (!forceReload &&
                        CachedSettings != null &&
                        string.Equals(CachedSettingsPath, path, StringComparison.OrdinalIgnoreCase) &&
                        writeUtc == CachedSettingsWriteUtc)
                    {
                        return CachedSettings;
                    }

                    string json = File.ReadAllText(path, Encoding.UTF8);
                    PluginSettings loaded = JsonConvert.DeserializeObject<PluginSettings>(json);
                    CachedSettings = NormalizeSettings(loaded);
                    CachedSettingsWriteUtc = writeUtc;
                    CachedSettingsPath = path;
                    return CachedSettings;
                }
            }
            catch (Exception ex)
            {
                CPH.LogWarn($"{LogTag} Failed to read settings.json: {SanitizeLogText(ex.Message)}");
            }

            if (CachedSettings != null &&
                !forceReload &&
                File.Exists(path) &&
                string.Equals(CachedSettingsPath, path, StringComparison.OrdinalIgnoreCase))
            {
                return CachedSettings;
            }

            PluginSettings defaults = new PluginSettings();
            if (HasLegacySettings())
            {
                ApplyLegacySettingsTo(defaults);
                try
                {
                    SaveSettingsInternal(defaults, createBackup: false);
                    CPH.LogInfo($"{LogTag} Migrated legacy GlobalVars to settings.json.");
                }
                catch { }
            }
            CachedSettings = NormalizeSettings(defaults);
            CachedSettingsPath = path;
            if (!File.Exists(path))
                CachedSettingsWriteUtc = DateTime.MinValue;
            return CachedSettings;
        }
    }

    private string GetLegacyOrCurrentGlobal(string unifiedKey)
    {
        string v = GetGlobalStringRaw(unifiedKey);
        if (!string.IsNullOrEmpty(v)) return v;
        if (unifiedKey != null && unifiedKey.StartsWith(GlobalPrefix, StringComparison.Ordinal))
            return GetGlobalStringRaw(LegacyGlobalPrefix + unifiedKey.Substring(GlobalPrefix.Length));
        return "";
    }

    private string GetLegacyOrCurrentGlobalPreserveSpaces(string unifiedKey)
    {
        string v = GetGlobalStringPreserveSpaces(unifiedKey);
        if (!string.IsNullOrEmpty(v)) return v;
        if (unifiedKey != null && unifiedKey.StartsWith(GlobalPrefix, StringComparison.Ordinal))
            return GetGlobalStringPreserveSpaces(LegacyGlobalPrefix + unifiedKey.Substring(GlobalPrefix.Length));
        return "";
    }

    protected bool HasLegacySettings()
    {
        string[] legacyConfigVars = new string[]
        {
            VarLanguage, VarDefaultPrize, VarDefaultDurationMin, VarAutoDrawOnClose,
            VarDrawDurationMs, VarOverlayAutoShow, VarOverlayAutoHideSec, VarWinnerActionName,
            VarJoinCommand, VarTickTimerId, VarTicketCost, VarMinTicketsPerUser,
            VarMaxTicketsPerUser, VarAllowTopUp, VarSubMultiplier, VarVipMultiplier,
            VarFollowerMultiplier, VarMultiplierMode, VarCurrencySystem, VarCurrencyVarName,
            VarCurrencyLabel, VarStreamElementsChannelId, VarRefundOnCancel, VarExcludedGroups,
            VarExcludedUsers, VarExcludeBroadcaster, VarRequireFollower, VarMinFollowDays,
            VarMinFollowMinutes, VarRequireSubscriber, VarRequireVip, VarRankSystemName,
            VarRequiredRank, VarRequireClaim, VarClaimCommand, VarClaimTimeoutSec,
            VarAutoRerollOnClaimTimeout, VarAnnounceEntries, VarReminderSeconds,
            VarCheckForUpdates, VarUpdateNotifyChat, VarUpdateChannel, VarDebugMode
        };
        for (int i = 0; i < legacyConfigVars.Length; i++)
        {
            if (!string.IsNullOrEmpty(GetLegacyOrCurrentGlobal(legacyConfigVars[i])))
                return true;
        }

        for (int i = 0; i < CustomMessageKeys.Length; i++)
        {
            string key = CustomMessageKeys[i];
            string val = GetLegacyOrCurrentGlobalPreserveSpaces(GlobalPrefix + key);
            if (!string.IsNullOrEmpty(val) &&
                !string.Equals(val, GetBuiltInMessage(key, "de"), StringComparison.Ordinal) &&
                !string.Equals(val, GetBuiltInMessage(key, "en"), StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private void ApplyLegacySettingsTo(PluginSettings target)
    {
        if (target == null) return;

        string raw;
        int parsedInt;
        double parsedDouble;

        raw = GetLegacyOrCurrentGlobal(VarLanguage); if (!string.IsNullOrEmpty(raw)) target.Language = NormalizeLanguage(raw);
        raw = GetLegacyOrCurrentGlobal(VarDefaultPrize); if (!string.IsNullOrEmpty(raw)) target.DefaultPrize = raw;
        raw = GetLegacyOrCurrentGlobal(VarDefaultDurationMin); if (!string.IsNullOrEmpty(raw) && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedInt)) target.DefaultDurationMin = parsedInt;
        raw = GetLegacyOrCurrentGlobal(VarAutoDrawOnClose); if (!string.IsNullOrEmpty(raw)) target.AutoDrawOnClose = ParseBoolLoose(raw, target.AutoDrawOnClose);
        raw = GetLegacyOrCurrentGlobal(VarDrawDurationMs); if (!string.IsNullOrEmpty(raw) && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedInt)) target.DrawDurationMs = parsedInt;
        raw = GetLegacyOrCurrentGlobal(VarOverlayAutoShow); if (!string.IsNullOrEmpty(raw)) target.OverlayAutoShow = ParseBoolLoose(raw, target.OverlayAutoShow);
        raw = GetLegacyOrCurrentGlobal(VarOverlayAutoHideSec); if (!string.IsNullOrEmpty(raw) && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedInt)) target.OverlayAutoHideSec = parsedInt;
        raw = GetLegacyOrCurrentGlobal(VarWinnerActionName); if (!string.IsNullOrEmpty(raw)) target.WinnerActionName = raw;
        raw = GetLegacyOrCurrentGlobal(VarJoinCommand); if (!string.IsNullOrEmpty(raw)) target.JoinCommand = raw;
        raw = GetLegacyOrCurrentGlobal(VarTickTimerId); if (!string.IsNullOrEmpty(raw)) target.TickTimerId = raw;

        raw = GetLegacyOrCurrentGlobal(VarTicketCost); if (!string.IsNullOrEmpty(raw) && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedInt)) target.TicketCost = parsedInt;
        raw = GetLegacyOrCurrentGlobal(VarMinTicketsPerUser); if (!string.IsNullOrEmpty(raw) && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedInt)) target.MinTicketsPerUser = parsedInt;
        raw = GetLegacyOrCurrentGlobal(VarMaxTicketsPerUser); if (!string.IsNullOrEmpty(raw) && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedInt)) target.MaxTicketsPerUser = parsedInt;
        raw = GetLegacyOrCurrentGlobal(VarAllowTopUp); if (!string.IsNullOrEmpty(raw)) target.AllowTopUp = ParseBoolLoose(raw, target.AllowTopUp);
        raw = GetLegacyOrCurrentGlobal(VarSubMultiplier); if (!string.IsNullOrEmpty(raw) && TryParseInvariantDouble(raw, out parsedDouble)) target.SubMultiplier = parsedDouble;
        raw = GetLegacyOrCurrentGlobal(VarVipMultiplier); if (!string.IsNullOrEmpty(raw) && TryParseInvariantDouble(raw, out parsedDouble)) target.VipMultiplier = parsedDouble;
        raw = GetLegacyOrCurrentGlobal(VarFollowerMultiplier); if (!string.IsNullOrEmpty(raw) && TryParseInvariantDouble(raw, out parsedDouble)) target.FollowerMultiplier = parsedDouble;
        raw = GetLegacyOrCurrentGlobal(VarMultiplierMode); if (!string.IsNullOrEmpty(raw)) target.MultiplierMode = NormalizeMultiplierMode(raw);

        raw = GetLegacyOrCurrentGlobal(VarCurrencySystem); if (!string.IsNullOrEmpty(raw)) target.CurrencySystem = NormalizeCurrencySystem(raw);
        raw = GetLegacyOrCurrentGlobal(VarCurrencyVarName); if (!string.IsNullOrEmpty(raw)) target.CurrencyVarName = raw;
        raw = GetLegacyOrCurrentGlobal(VarCurrencyLabel); if (!string.IsNullOrEmpty(raw)) target.CurrencyLabel = raw;
        raw = GetLegacyOrCurrentGlobal(VarStreamElementsChannelId); if (!string.IsNullOrEmpty(raw)) target.StreamElementsChannelId = raw;
        raw = GetLegacyOrCurrentGlobal(VarRefundOnCancel); if (!string.IsNullOrEmpty(raw)) target.RefundOnCancel = ParseBoolLoose(raw, target.RefundOnCancel);

        raw = GetLegacyOrCurrentGlobal(VarExcludedGroups); if (!string.IsNullOrEmpty(raw)) target.ExcludedGroups = raw;
        raw = GetLegacyOrCurrentGlobal(VarExcludedUsers); if (!string.IsNullOrEmpty(raw)) target.ExcludedUsers = raw;
        raw = GetLegacyOrCurrentGlobal(VarExcludeBroadcaster); if (!string.IsNullOrEmpty(raw)) target.ExcludeBroadcaster = ParseBoolLoose(raw, target.ExcludeBroadcaster);
        raw = GetLegacyOrCurrentGlobal(VarRequireFollower); if (!string.IsNullOrEmpty(raw)) target.RequireFollower = ParseBoolLoose(raw, target.RequireFollower);
        raw = GetLegacyOrCurrentGlobal(VarMinFollowDays); if (!string.IsNullOrEmpty(raw) && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedInt)) target.MinFollowDays = parsedInt;
        raw = GetLegacyOrCurrentGlobal(VarMinFollowMinutes); if (!string.IsNullOrEmpty(raw) && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedInt)) target.MinFollowMinutes = parsedInt;
        raw = GetLegacyOrCurrentGlobal(VarRequireSubscriber); if (!string.IsNullOrEmpty(raw)) target.RequireSubscriber = ParseBoolLoose(raw, target.RequireSubscriber);
        raw = GetLegacyOrCurrentGlobal(VarRequireVip); if (!string.IsNullOrEmpty(raw)) target.RequireVip = ParseBoolLoose(raw, target.RequireVip);
        raw = GetLegacyOrCurrentGlobal(VarRankSystemName); if (!string.IsNullOrEmpty(raw)) target.RankSystemName = raw;
        raw = GetLegacyOrCurrentGlobal(VarRequiredRank); if (!string.IsNullOrEmpty(raw)) target.RequiredRank = raw;

        raw = GetLegacyOrCurrentGlobal(VarRequireClaim); if (!string.IsNullOrEmpty(raw)) target.RequireClaim = ParseBoolLoose(raw, target.RequireClaim);
        raw = GetLegacyOrCurrentGlobal(VarClaimCommand); if (!string.IsNullOrEmpty(raw)) target.ClaimCommand = raw;
        raw = GetLegacyOrCurrentGlobal(VarClaimTimeoutSec); if (!string.IsNullOrEmpty(raw) && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedInt)) target.ClaimTimeoutSec = parsedInt;
        raw = GetLegacyOrCurrentGlobal(VarAutoRerollOnClaimTimeout); if (!string.IsNullOrEmpty(raw)) target.AutoRerollOnClaimTimeout = ParseBoolLoose(raw, target.AutoRerollOnClaimTimeout);
        raw = GetLegacyOrCurrentGlobal(VarAnnounceEntries); if (!string.IsNullOrEmpty(raw)) target.AnnounceEntries = ParseBoolLoose(raw, target.AnnounceEntries);
        raw = GetLegacyOrCurrentGlobal(VarReminderSeconds); if (!string.IsNullOrEmpty(raw)) target.ReminderSeconds = raw;

        raw = GetLegacyOrCurrentGlobal(VarCheckForUpdates); if (!string.IsNullOrEmpty(raw)) target.CheckForUpdates = ParseBoolLoose(raw, target.CheckForUpdates);
        raw = GetLegacyOrCurrentGlobal(VarUpdateNotifyChat); if (!string.IsNullOrEmpty(raw)) target.UpdateNotifyChat = ParseBoolLoose(raw, target.UpdateNotifyChat);
        raw = GetLegacyOrCurrentGlobal(VarUpdateChannel); if (!string.IsNullOrEmpty(raw)) target.UpdateChannel = NormalizeUpdateChannel(raw);
        raw = GetLegacyOrCurrentGlobal(VarDebugMode); if (!string.IsNullOrEmpty(raw)) target.DebugMode = ParseBoolLoose(raw, target.DebugMode);

        if (target.CustomMessages == null)
            target.CustomMessages = new Dictionary<string, string>(StringComparer.Ordinal);

        for (int i = 0; i < CustomMessageKeys.Length; i++)
        {
            string key = CustomMessageKeys[i];
            string val = GetLegacyOrCurrentGlobalPreserveSpaces(GlobalPrefix + key);
            if (!string.IsNullOrEmpty(val) &&
                !string.Equals(val, GetBuiltInMessage(key, "de"), StringComparison.Ordinal) &&
                !string.Equals(val, GetBuiltInMessage(key, "en"), StringComparison.Ordinal))
            {
                target.CustomMessages[key] = val;
            }
        }
    }

    protected bool SaveSettings(PluginSettings settings)
    {
        lock (StateLock)
        {
            return SaveSettingsInternal(settings, createBackup: true);
        }
    }

    private bool SaveSettingsInternal(PluginSettings settings, bool createBackup)
    {
        try
        {
            EnsurePluginDirectoryAndReadmeLink();
            PluginSettings normalized = NormalizeSettings(settings);
            string dataDir = GetDataDirectory();
            Directory.CreateDirectory(dataDir);

            string settingsPath = GetSettingsFilePath();
            if (createBackup && File.Exists(settingsPath))
            {
                try
                {
                    string backupsDir = GetSettingsBackupsDirectory();
                    Directory.CreateDirectory(backupsDir);
                    string stamp = GetUtcNow().ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture);
                    string backupPath = Path.Combine(backupsDir, "settings_" + stamp + ".json");
                    int suffix = 1;
                    while (File.Exists(backupPath))
                    {
                        backupPath = Path.Combine(backupsDir, "settings_" + stamp + "_" + suffix.ToString("D3", CultureInfo.InvariantCulture) + ".json");
                        suffix++;
                    }
                    File.Copy(settingsPath, backupPath, true);

                    string[] existingBackups = Directory.GetFiles(backupsDir, "settings_*.json");
                    if (existingBackups.Length > MaxSettingsBackups)
                    {
                        Array.Sort(existingBackups, StringComparer.OrdinalIgnoreCase);
                        int toDelete = existingBackups.Length - MaxSettingsBackups;
                        for (int i = 0; i < toDelete; i++)
                        {
                            try { File.Delete(existingBackups[i]); } catch { }
                        }
                    }
                }
                catch { }
            }

            string json = JsonConvert.SerializeObject(normalized, Formatting.Indented);
            string tmpPath = settingsPath + ".tmp";
            File.WriteAllText(tmpPath, json, new UTF8Encoding(false));
            if (File.Exists(settingsPath))
            {
                File.Copy(tmpPath, settingsPath, true);
                File.Delete(tmpPath);
            }
            else
            {
                File.Move(tmpPath, settingsPath);
            }

            CachedSettings = normalized;
            CachedSettingsWriteUtc = File.GetLastWriteTimeUtc(settingsPath);
            CachedSettingsPath = settingsPath;

            // Keep core GlobalVars synced (NEVER write unmodified CustomMessages or secrets!)
            SetVar(VarLanguage, normalized.Language);
            SetVar(VarCheckForUpdates, normalized.CheckForUpdates ? "true" : "false");
            SetVar(VarUpdateNotifyChat, normalized.UpdateNotifyChat ? "true" : "false");
            SetVar(VarUpdateChannel, normalized.UpdateChannel);
            SetVar(VarDebugMode, normalized.DebugMode ? "true" : "false");

            return true;
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Failed to save settings.json: {SanitizeLogText(ex.Message)}");
            return false;
        }
    }

    // =========================================================================
    // 14 - NATIVE WPF + XAML DARK-MODE SETTINGS GUI (6 TABS + CHANGELOG)
    // =========================================================================
    public bool OpenSettingsGui()
    {
        try
        {
            EnsurePluginDirectoryAndReadmeLink();
            LoadSettings();

            lock (UiLock)
            {
                if (ActiveSettingsWindow != null)
                {
                    try
                    {
                        ActiveSettingsWindow.Dispatcher.Invoke((Action)delegate
                        {
                            if (ActiveSettingsWindow.WindowState == WindowState.Minimized)
                                ActiveSettingsWindow.WindowState = WindowState.Normal;
                            ActiveSettingsWindow.Activate();
                            ActiveSettingsWindow.Topmost = true;
                            ActiveSettingsWindow.Topmost = false;
                        });
                        return true;
                    }
                    catch
                    {
                        ActiveSettingsWindow = null;
                    }
                }
            }

            var uiThread = new Thread(RunSettingsGuiThread);
            uiThread.SetApartmentState(ApartmentState.STA);
            uiThread.IsBackground = true;
            uiThread.Start();
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Error opening Settings GUI: {SanitizeLogText(ex.Message)}");
        }
        return true;
    }

    private class ChangelogEntry
    {
        public string Badge { get; set; }
        public string RefCode { get; set; }
        public string DateText { get; set; }
        public string Title { get; set; }
        public string Details { get; set; }
        public string Url { get; set; }
    }

    private string FormatIsoLocalShort(string rawIso)
    {
        if (TryParseIsoUtc(rawIso, out DateTime dt))
            return dt.ToLocalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
        return !string.IsNullOrEmpty(rawIso) && rawIso.Length >= 10 ? rawIso.Substring(0, 10) : "";
    }

    private List<ChangelogEntry> FetchRepositoryChangelog(string mode, bool forceRefresh, out string errorMsg)
    {
        errorMsg = "";
        bool isDev = !string.Equals(mode, "stable", StringComparison.OrdinalIgnoreCase);
        string cacheKey = isDev ? "dev" : "stable";

        lock (StateLock)
        {
            if (!forceRefresh && ChangelogCache.TryGetValue(cacheKey, out List<ChangelogEntry> cached) && cached != null)
                return cached;
        }

        var items = new List<ChangelogEntry>();
        string apiUrl = isDev ? GitHubDevCommitsListUrl : GitHubReleasesListUrl;

        try
        {
            string json = FetchChangelogJson(apiUrl, UpdateDownloadTimeoutMs);
            if (string.IsNullOrEmpty(json))
            {
                errorMsg = "Keine Antwort von GitHub.";
                return items;
            }

            JArray arr = JArray.Parse(json);
            for (int i = 0; i < arr.Count; i++)
            {
                JObject obj = arr[i] as JObject;
                if (obj == null) continue;

                if (isDev)
                {
                    string sha = (obj["sha"] != null ? obj["sha"].ToString() : "").Trim();
                    string shortSha = sha.Length >= 7 ? sha.Substring(0, 7) : sha;
                    string htmlUrl = ValidateReleaseUrl(obj["html_url"] != null ? obj["html_url"].ToString().Trim() : "");
                    if (htmlUrl == GitHubReleasesFallbackUrl)
                        htmlUrl = GitHubDevCommitsWebUrl;

                    JObject commitObj = obj["commit"] as JObject;
                    string rawMsg = commitObj != null && commitObj["message"] != null ? commitObj["message"].ToString() : "";
                    string dateRaw = "";
                    if (commitObj != null)
                    {
                        JObject authorObj = commitObj["author"] as JObject;
                        if (authorObj != null && authorObj["date"] != null)
                            dateRaw = authorObj["date"].ToString();
                    }

                    string[] lines = rawMsg.Replace("\r\n", "\n").Split('\n');
                    string title = lines.Length > 0 ? lines[0].Trim() : "(ohne Nachricht)";
                    var detailSb = new StringBuilder();
                    for (int l = 1; l < lines.Length; l++)
                    {
                        string ln = lines[l].Trim();
                        if (ln.Length == 0) continue;
                        if (detailSb.Length > 0) detailSb.Append("\n");
                        detailSb.Append(ln);
                        if (detailSb.Length >= 280) break;
                    }

                    string badge = "CHORE";
                    string lowerTitle = title.ToLowerInvariant();
                    if (lowerTitle.StartsWith("fix") || lowerTitle.Contains("bugfix") || lowerTitle.Contains("hotfix")) badge = "FIX";
                    else if (lowerTitle.StartsWith("feat") || lowerTitle.StartsWith("add ")) badge = "FEAT";
                    else if (lowerTitle.StartsWith("refactor") || lowerTitle.StartsWith("perf") || lowerTitle.StartsWith("improve") || lowerTitle.StartsWith("style")) badge = "IMPROVE";
                    else if (lowerTitle.StartsWith("docs")) badge = "DOCS";
                    else if (lowerTitle.StartsWith("release") || lowerTitle.StartsWith("v")) badge = "RELEASE";

                    items.Add(new ChangelogEntry
                    {
                        Badge = badge,
                        RefCode = shortSha,
                        DateText = FormatIsoLocalShort(dateRaw),
                        Title = title,
                        Details = detailSb.ToString(),
                        Url = htmlUrl
                    });
                }
                else
                {
                    bool isDraft = obj["draft"] != null && obj["draft"].Value<bool>();
                    if (isDraft) continue;

                    string tag = (obj["tag_name"] != null ? obj["tag_name"].ToString() : "").Trim();
                    string name = (obj["name"] != null ? obj["name"].ToString() : "").Trim();
                    if (string.IsNullOrEmpty(name)) name = tag;
                    string published = obj["published_at"] != null ? obj["published_at"].ToString() : "";
                    string body = (obj["body"] != null ? obj["body"].ToString() : "").Replace("\r\n", "\n").Trim();
                    if (body.Length > 420)
                        body = body.Substring(0, 417).TrimEnd() + "...";
                    string htmlUrl = ValidateReleaseUrl(obj["html_url"] != null ? obj["html_url"].ToString() : "");
                    if (htmlUrl == GitHubReleasesFallbackUrl)
                        htmlUrl = GitHubReleasesWebUrl;

                    items.Add(new ChangelogEntry
                    {
                        Badge = "RELEASE",
                        RefCode = tag,
                        DateText = FormatIsoLocalShort(published),
                        Title = name,
                        Details = body,
                        Url = htmlUrl
                    });
                }
            }

            lock (StateLock)
            {
                ChangelogCache[cacheKey] = items;
            }
        }
        catch (Exception ex)
        {
            errorMsg = SanitizeLogText(ex.Message);
        }

        return items;
    }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private static void TryEnableDarkTitleBar(IntPtr handle)
    {
        try
        {
            if (handle == IntPtr.Zero) return;
            int useDark = 1;
            if (DwmSetWindowAttribute(handle, 20, ref useDark, sizeof(int)) != 0)
                DwmSetWindowAttribute(handle, 19, ref useDark, sizeof(int));
        }
        catch { }
    }

    // Custom 32x32 Giveaway Gift-Box Vector Icon
    private ImageSource CreatePluginWindowIcon()
    {
        try
        {
            var visual = new DrawingVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                var bgBrush = new SolidColorBrush(Color.FromRgb(28, 28, 38));
                var purplePen = new Pen(new SolidColorBrush(Color.FromRgb(145, 70, 255)), 2.0);
                dc.DrawRoundedRectangle(bgBrush, purplePen, new Rect(2, 2, 28, 28), 6, 6);

                var boxBrush = new SolidColorBrush(Color.FromRgb(119, 44, 232));
                var boxLidBrush = new SolidColorBrush(Color.FromRgb(169, 112, 255));
                var ribbonBrush = new SolidColorBrush(Color.FromRgb(245, 158, 11));
                var ribbonPen = new Pen(ribbonBrush, 2.2);

                // Gift box body & lid
                dc.DrawRoundedRectangle(boxBrush, null, new Rect(7, 13, 18, 13), 2, 2);
                dc.DrawRoundedRectangle(boxLidBrush, null, new Rect(6, 10, 20, 4.5), 1.5, 1.5);

                // Vertical & horizontal amber ribbons + bow loops
                dc.DrawLine(ribbonPen, new Point(16, 10), new Point(16, 26));
                dc.DrawLine(ribbonPen, new Point(7, 19), new Point(25, 19));
                dc.DrawEllipse(ribbonBrush, null, new Point(13.2, 8.2), 2.8, 2.0);
                dc.DrawEllipse(ribbonBrush, null, new Point(18.8, 8.2), 2.8, 2.0);
            }

            var bmp = new RenderTargetBitmap(32, 32, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(visual);
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    private void OpenDirectoryInExplorer(string dirPath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dirPath)) return;
            Directory.CreateDirectory(dirPath);
            Process.Start(new ProcessStartInfo { FileName = dirPath, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} Could not open directory: {SanitizeLogText(ex.Message)}");
        }
    }

    private void RunSettingsGuiThread()
    {
        try
        {
            Window win = BuildSettingsWindow();
            lock (UiLock)
            {
                ActiveSettingsWindow = win;
            }

            win.Closed += delegate
            {
                lock (UiLock)
                {
                    if (ActiveSettingsWindow == win)
                        ActiveSettingsWindow = null;
                }
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            };

            win.Show();
            Dispatcher.Run();
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} WPF Settings GUI error: {SanitizeLogText(ex.Message)}");
        }
    }

    private class PluginVarDescriptor
    {
        public string Key { get; set; }
        public string Category { get; set; }
        public string Type { get; set; } // "int", "long", "bool", "string"
        public string DefaultValue { get; set; }
        public string Description { get; set; }
        public bool Persisted { get; set; }

        public PluginVarDescriptor(string key, string category, string type, string defaultValue, string description, bool persisted = true)
        {
            Key = key;
            Category = category;
            Type = type;
            DefaultValue = defaultValue;
            Description = description;
            Persisted = persisted;
        }
    }

    private PluginVarDescriptor[] GetKnownPluginVariables()
    {
        return new PluginVarDescriptor[]
        {
            new PluginVarDescriptor(VarStateJson, "Live-State & Overlay", "string", "", "Aktueller Giveaway-Zustand inkl. Teilnehmer & Tickets (JSON)"),
            new PluginVarDescriptor(VarOverlayVisible, "Live-State & Overlay", "bool", "false", "Giveaway-Overlay aktuell sichtbar"),
            new PluginVarDescriptor(VarStreamDeckEnabled, "Deck Sync", "bool", "false", "Elgato Stream Deck Sync aktiv"),
            new PluginVarDescriptor(VarStreamDeckButtonId, "Deck Sync", "string", "", "Elgato Stream Deck Overlay-Toggle Button-ID"),
            new PluginVarDescriptor(VarStreamDeckIndicatorButtonId, "Deck Sync", "string", "", "Elgato Stream Deck Indicator Button-ID (Status & Teilnehmer)"),
            new PluginVarDescriptor(VarStreamDeckInvertState, "Deck Sync", "bool", "false", "Elgato Stream Deck Status invertieren (An=0, Aus=1)"),
            new PluginVarDescriptor(VarOnlineDeckEnabled, "Deck Sync", "bool", "false", "Streamer.bot Online Deck Sync aktiv"),
            new PluginVarDescriptor(VarOnlineDeckId, "Deck Sync", "string", "", "Streamer.bot Online Deck ID"),
            new PluginVarDescriptor(VarOnlineDeckItemId, "Deck Sync", "string", "", "Streamer.bot Online Deck Overlay-Toggle Item-ID"),
            new PluginVarDescriptor(VarOnlineDeckIndicatorItemId, "Deck Sync", "string", "", "Streamer.bot Online Deck Indicator Item-ID (Status & Teilnehmer)"),
            new PluginVarDescriptor(VarOnlineDeckInvertState, "Deck Sync", "bool", "false", "Streamer.bot Online Deck Status invertieren (An=0, Aus=1)"),
            new PluginVarDescriptor(VarDeckIndicatorTitleFormat, "Deck Sync", "string", "👥 %participants%", "Titel-Vorlage für Indicator-Button bei aktivem Giveaway"),
            new PluginVarDescriptor(VarDeckIndicatorIdleTitle, "Deck Sync", "string", "—", "Titel für Indicator-Button bei IDLE"),
            new PluginVarDescriptor(VarRuntimeExcludedUsers, "Live-State & Overlay", "string", "[]", "Temporär ausgeschlossene User (JSON-Array)"),
            new PluginVarDescriptor(VarLanguage, "Basis & Tickets (Legacy)", "string", "de", "Gespeicherte Sprache (Legacy / Sync)"),
            new PluginVarDescriptor(VarDefaultPrize, "Basis & Tickets (Legacy)", "string", "", "Standard-Preis für neue Giveaways"),
            new PluginVarDescriptor(VarDefaultDurationMin, "Basis & Tickets (Legacy)", "int", "10", "Standard-Dauer in Minuten"),
            new PluginVarDescriptor(VarAutoDrawOnClose, "Basis & Tickets (Legacy)", "bool", "false", "Automatisch auslosen beim Schließen"),
            new PluginVarDescriptor(VarDrawDurationMs, "Basis & Tickets (Legacy)", "int", "5000", "Dauer der Auslosungs-Animation (ms)"),
            new PluginVarDescriptor(VarOverlayAutoShow, "Basis & Tickets (Legacy)", "bool", "true", "Overlay beim Start automatisch einblenden"),
            new PluginVarDescriptor(VarOverlayAutoHideSec, "Basis & Tickets (Legacy)", "int", "30", "Overlay nach Gewinn automatisch ausblenden (Sekunden)"),
            new PluginVarDescriptor(VarWinnerActionName, "Basis & Tickets (Legacy)", "string", "", "Streamer.bot Action bei Gewinner-Auslosung"),
            new PluginVarDescriptor(VarJoinCommand, "Basis & Tickets (Legacy)", "string", "!join", "Chat-Befehl zum Teilnehmen"),
            new PluginVarDescriptor(VarTickTimerId, "Basis & Tickets (Legacy)", "string", "", "Timed-Action-ID für den Giveaway-Tick"),
            new PluginVarDescriptor(VarTicketCost, "Basis & Tickets (Legacy)", "int", "0", "Punktekosten pro Ticket"),
            new PluginVarDescriptor(VarMinTicketsPerUser, "Basis & Tickets (Legacy)", "int", "1", "Minimale Tickets pro User"),
            new PluginVarDescriptor(VarMaxTicketsPerUser, "Basis & Tickets (Legacy)", "int", "10", "Maximale Tickets pro User"),
            new PluginVarDescriptor(VarAllowTopUp, "Basis & Tickets (Legacy)", "bool", "true", "Nachkaufen von Tickets erlauben"),
            new PluginVarDescriptor(VarSubMultiplier, "Basis & Tickets (Legacy)", "string", "2", "Ticket-Multiplikator für Subscriber"),
            new PluginVarDescriptor(VarVipMultiplier, "Basis & Tickets (Legacy)", "string", "1.5", "Ticket-Multiplikator für VIPs"),
            new PluginVarDescriptor(VarFollowerMultiplier, "Basis & Tickets (Legacy)", "string", "1", "Ticket-Multiplikator für Follower"),
            new PluginVarDescriptor(VarMultiplierMode, "Basis & Tickets (Legacy)", "string", "highest", "Multiplikator-Modus (highest / multiply / additive)"),
            new PluginVarDescriptor(VarCurrencySystem, "Basis & Tickets (Legacy)", "string", "none", "Punktesystem (none / streamerbot / streamelements)"),
            new PluginVarDescriptor(VarCurrencyVarName, "Basis & Tickets (Legacy)", "string", "points", "Name der Streamer.bot User-Variable für Punkte"),
            new PluginVarDescriptor(VarCurrencyLabel, "Basis & Tickets (Legacy)", "string", "Punkte", "Anzeigename der Währung"),
            new PluginVarDescriptor(VarStreamElementsChannelId, "Basis & Tickets (Legacy)", "string", "", "StreamElements Channel-ID"),
            new PluginVarDescriptor(VarRefundOnCancel, "Basis & Tickets (Legacy)", "bool", "true", "Punkte bei Abbruch zurückerstatten"),
            new PluginVarDescriptor(VarExcludedGroups, "Regeln & Claim (Legacy)", "string", "", "Ausgeschlossene Streamer.bot-Gruppen"),
            new PluginVarDescriptor(VarExcludedUsers, "Regeln & Claim (Legacy)", "string", "", "Ausgeschlossene Usernamen"),
            new PluginVarDescriptor(VarExcludeBroadcaster, "Regeln & Claim (Legacy)", "bool", "true", "Broadcaster von Teilnahme ausschließen"),
            new PluginVarDescriptor(VarRequireFollower, "Regeln & Claim (Legacy)", "bool", "false", "Follow erforderlich"),
            new PluginVarDescriptor(VarMinFollowDays, "Regeln & Claim (Legacy)", "int", "0", "Mindest-Follow-Dauer in Tagen"),
            new PluginVarDescriptor(VarMinFollowMinutes, "Regeln & Claim (Legacy)", "int", "0", "Mindest-Follow-Dauer in Minuten"),
            new PluginVarDescriptor(VarRequireSubscriber, "Regeln & Claim (Legacy)", "bool", "false", "Subscriber-Status erforderlich"),
            new PluginVarDescriptor(VarRequireVip, "Regeln & Claim (Legacy)", "bool", "false", "VIP-Status erforderlich"),
            new PluginVarDescriptor(VarRankSystemName, "Regeln & Claim (Legacy)", "string", "", "Multirank-Systemname für Mindest-Rang"),
            new PluginVarDescriptor(VarRequiredRank, "Regeln & Claim (Legacy)", "string", "", "Erforderlicher Mindest-Rang"),
            new PluginVarDescriptor(VarRequireClaim, "Regeln & Claim (Legacy)", "bool", "false", "Gewinn-Bestätigung (!claim) erforderlich"),
            new PluginVarDescriptor(VarClaimCommand, "Regeln & Claim (Legacy)", "string", "!claim", "Chat-Befehl für Claim"),
            new PluginVarDescriptor(VarClaimTimeoutSec, "Regeln & Claim (Legacy)", "int", "60", "Claim-Zeitlimit in Sekunden"),
            new PluginVarDescriptor(VarAutoRerollOnClaimTimeout, "Regeln & Claim (Legacy)", "bool", "false", "Bei Claim-Timeout automatisch neu auslosen"),
            new PluginVarDescriptor(VarAnnounceEntries, "Regeln & Claim (Legacy)", "bool", "false", "Teilnahmen im Chat ankündigen"),
            new PluginVarDescriptor(VarReminderSeconds, "Regeln & Claim (Legacy)", "string", "300,60,10", "Erinnerungs-Zeitpunkte in Sekunden"),
            new PluginVarDescriptor(VarDebugMode, "Updater & System", "bool", "false", "Debug-Logging aktiv"),
            new PluginVarDescriptor(VarCheckForUpdates, "Updater & System", "bool", "true", "Automatische Update-Prüfung aktiv"),
            new PluginVarDescriptor(VarUpdateNotifyChat, "Updater & System", "bool", "true", "Update-Hinweis im Chat senden"),
            new PluginVarDescriptor(VarUpdateChannel, "Updater & System", "string", DefaultUpdateChannel, "Aktiver Update-Kanal (stable / dev)"),
            new PluginVarDescriptor(VarScriptVersion, "Updater & System", "string", ScriptVersion, "Installierte Script-Version"),
            new PluginVarDescriptor(VarLatestVersion, "Updater & System", "string", "", "Zuletzt ermittelte Zielversion"),
            new PluginVarDescriptor(VarUpdateAvailable, "Updater & System", "string", "false", "Update verfügbar (true / false)"),
            new PluginVarDescriptor(VarLastUpdateCheckIso, "Updater & System", "string", "", "Letzte Update-Prüfung (ISO-8601 UTC)"),
            new PluginVarDescriptor(VarLastManualUpdateIso, "Updater & System", "string", "", "Letzte manuelle Update-Prüfung"),
            new PluginVarDescriptor(VarInstalledDevSha, "Updater & System", "string", "", "Installierter Dev-Commit-SHA"),
            new PluginVarDescriptor(VarLatestDevSha, "Updater & System", "string", "", "Aktuellster Dev-Commit-SHA auf GitHub")
        };
    }

    private string ReadLivePluginVariable(string key, string type, bool persisted)
    {
        if (string.IsNullOrWhiteSpace(key)) return "";
        try
        {
            if (string.Equals(type, "int", StringComparison.OrdinalIgnoreCase))
                return CPH.GetGlobalVar<int>(key, persisted).ToString(CultureInfo.InvariantCulture);
            if (string.Equals(type, "long", StringComparison.OrdinalIgnoreCase))
                return CPH.GetGlobalVar<long>(key, persisted).ToString(CultureInfo.InvariantCulture);
            if (string.Equals(type, "bool", StringComparison.OrdinalIgnoreCase))
                return CPH.GetGlobalVar<bool>(key, persisted) ? "true" : "false";
            object rawObj = CPH.GetGlobalVar<object>(key, persisted);
            return rawObj != null ? rawObj.ToString() : "";
        }
        catch
        {
            return "";
        }
    }

    private bool WriteLivePluginVariable(string key, string type, string rawValue, bool persisted, out string error)
    {
        error = "";
        if (string.IsNullOrWhiteSpace(key))
        {
            error = "Variablenname darf nicht leer sein.";
            return false;
        }
        string cleanKey = key.Trim();
        try
        {
            if (string.Equals(type, "int", StringComparison.OrdinalIgnoreCase))
            {
                int parsedInt;
                if (!int.TryParse((rawValue ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedInt))
                {
                    error = "Ungültige Ganzzahl für '" + cleanKey + "'.";
                    return false;
                }
                CPH.SetGlobalVar(cleanKey, parsedInt, persisted);
                return true;
            }
            if (string.Equals(type, "long", StringComparison.OrdinalIgnoreCase))
            {
                long parsedLong;
                if (!long.TryParse((rawValue ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedLong))
                {
                    error = "Ungültige Ganzzahl (long) für '" + cleanKey + "'.";
                    return false;
                }
                CPH.SetGlobalVar(cleanKey, parsedLong, persisted);
                return true;
            }
            if (string.Equals(type, "bool", StringComparison.OrdinalIgnoreCase))
            {
                string trimmed = (rawValue ?? "").Trim();
                bool parsedBool = string.Equals(trimmed, "true", StringComparison.OrdinalIgnoreCase) ||
                                  trimmed == "1" ||
                                  string.Equals(trimmed, "yes", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(trimmed, "on", StringComparison.OrdinalIgnoreCase);
                CPH.SetGlobalVar(cleanKey, parsedBool, persisted);
                return true;
            }
            CPH.SetGlobalVar(cleanKey, rawValue ?? "", persisted);
            return true;
        }
        catch (Exception ex)
        {
            error = SanitizeLogText(ex.Message);
            return false;
        }
    }

    protected virtual string BuildSettingsXaml()
    {
        return @"<Window
  xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
  xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""
  Title=""Giveaway System Settings""
  Width=""980"" Height=""710"" MinWidth=""860"" MinHeight=""620""
  WindowStartupLocation=""CenterScreen""
  Background=""#1C1C23"" Foreground=""#F0F0F8"" FontFamily=""Segoe UI"" FontSize=""13""
  UseLayoutRounding=""True"" SnapsToDevicePixels=""True"">

  <Window.Resources>
    <SolidColorBrush x:Key=""BgWindow"" Color=""#1C1C23""/>
    <SolidColorBrush x:Key=""BgBar"" Color=""#16161C""/>
    <SolidColorBrush x:Key=""BgNav"" Color=""#191920""/>
    <SolidColorBrush x:Key=""BgCard"" Color=""#23232D""/>
    <SolidColorBrush x:Key=""BgInput"" Color=""#17171E""/>
    <SolidColorBrush x:Key=""BorderSubtle"" Color=""#323242""/>
    <SolidColorBrush x:Key=""BorderInput"" Color=""#3A3A4C""/>
    <SolidColorBrush x:Key=""AccentPurple"" Color=""#9146FF""/>
    <SolidColorBrush x:Key=""AccentPurpleHover"" Color=""#A970FF""/>
    <SolidColorBrush x:Key=""TextPrimary"" Color=""#F0F0F8""/>
    <SolidColorBrush x:Key=""TextMuted"" Color=""#9A9AB0""/>

    <Style x:Key=""CardStyle"" TargetType=""Border"">
      <Setter Property=""Background"" Value=""{StaticResource BgCard}""/>
      <Setter Property=""BorderBrush"" Value=""{StaticResource BorderSubtle}""/>
      <Setter Property=""BorderThickness"" Value=""1""/>
      <Setter Property=""CornerRadius"" Value=""8""/>
      <Setter Property=""Padding"" Value=""16,14""/>
    </Style>

    <Style x:Key=""CardTitleStyle"" TargetType=""TextBlock"">
      <Setter Property=""Foreground"" Value=""#D7C2FF""/>
      <Setter Property=""FontWeight"" Value=""Bold""/>
      <Setter Property=""FontSize"" Value=""12.5""/>
      <Setter Property=""Margin"" Value=""0,0,0,8""/>
    </Style>

    <Style x:Key=""FieldLabelStyle"" TargetType=""TextBlock"">
      <Setter Property=""Foreground"" Value=""#D4D4E6""/>
      <Setter Property=""FontSize"" Value=""12""/>
      <Setter Property=""FontWeight"" Value=""SemiBold""/>
      <Setter Property=""Margin"" Value=""0,0,0,4""/>
    </Style>

    <Style x:Key=""HintStyle"" TargetType=""TextBlock"">
      <Setter Property=""Foreground"" Value=""{StaticResource TextMuted}""/>
      <Setter Property=""FontSize"" Value=""11""/>
      <Setter Property=""TextWrapping"" Value=""Wrap""/>
    </Style>

    <Style x:Key=""DarkTextBox"" TargetType=""TextBox"">
      <Setter Property=""Background"" Value=""{StaticResource BgInput}""/>
      <Setter Property=""Foreground"" Value=""{StaticResource TextPrimary}""/>
      <Setter Property=""CaretBrush"" Value=""#A970FF""/>
      <Setter Property=""BorderBrush"" Value=""{StaticResource BorderInput}""/>
      <Setter Property=""BorderThickness"" Value=""1""/>
      <Setter Property=""Padding"" Value=""8,5""/>
      <Setter Property=""VerticalContentAlignment"" Value=""Center""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""TextBox"">
            <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""5"">
              <ScrollViewer x:Name=""PART_ContentHost"" Margin=""0""/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsFocused"" Value=""True"">
                <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""#9146FF""/>
              </Trigger>
              <Trigger Property=""IsEnabled"" Value=""False"">
                <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.45""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style x:Key=""DarkPasswordBox"" TargetType=""PasswordBox"">
      <Setter Property=""Background"" Value=""{StaticResource BgInput}""/>
      <Setter Property=""Foreground"" Value=""{StaticResource TextPrimary}""/>
      <Setter Property=""CaretBrush"" Value=""#A970FF""/>
      <Setter Property=""BorderBrush"" Value=""{StaticResource BorderInput}""/>
      <Setter Property=""BorderThickness"" Value=""1""/>
      <Setter Property=""Padding"" Value=""8,5""/>
      <Setter Property=""VerticalContentAlignment"" Value=""Center""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""PasswordBox"">
            <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""5"">
              <ScrollViewer x:Name=""PART_ContentHost"" Margin=""0""/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsFocused"" Value=""True"">
                <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""#9146FF""/>
              </Trigger>
              <Trigger Property=""IsEnabled"" Value=""False"">
                <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.45""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style x:Key=""DarkButton"" TargetType=""Button"">
      <Setter Property=""Background"" Value=""#272733""/>
      <Setter Property=""Foreground"" Value=""#E8E8F4""/>
      <Setter Property=""BorderBrush"" Value=""#3C3C4E""/>
      <Setter Property=""BorderThickness"" Value=""1""/>
      <Setter Property=""Padding"" Value=""14,7""/>
      <Setter Property=""FontWeight"" Value=""SemiBold""/>
      <Setter Property=""FontSize"" Value=""12.5""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""Button"">
            <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""6"" Padding=""{TemplateBinding Padding}"">
              <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsMouseOver"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#333344""/>
              </Trigger>
              <Trigger Property=""IsPressed"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.85""/>
              </Trigger>
              <Trigger Property=""IsEnabled"" Value=""False"">
                <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.45""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style x:Key=""PrimaryButton"" TargetType=""Button"" BasedOn=""{StaticResource DarkButton}"">
      <Setter Property=""Background"" Value=""#9146FF""/>
      <Setter Property=""BorderBrush"" Value=""#A970FF""/>
      <Setter Property=""Foreground"" Value=""#FFFFFF""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""Button"">
            <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""1"" CornerRadius=""6"" Padding=""{TemplateBinding Padding}"">
              <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsMouseOver"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#A970FF""/>
              </Trigger>
              <Trigger Property=""IsPressed"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#772CE8""/>
              </Trigger>
              <Trigger Property=""IsEnabled"" Value=""False"">
                <Setter TargetName=""bd"" Property=""Opacity"" Value=""0.45""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style x:Key=""GreenButton"" TargetType=""Button"" BasedOn=""{StaticResource DarkButton}"">
      <Setter Property=""Background"" Value=""#143222""/>
      <Setter Property=""BorderBrush"" Value=""#22C55E""/>
      <Setter Property=""Foreground"" Value=""#86EFAC""/>
    </Style>

    <Style x:Key=""AmberButton"" TargetType=""Button"" BasedOn=""{StaticResource DarkButton}"">
      <Setter Property=""Background"" Value=""#2E2414""/>
      <Setter Property=""BorderBrush"" Value=""#F59E0B""/>
      <Setter Property=""Foreground"" Value=""#FCD34D""/>
    </Style>

    <Style x:Key=""DangerButton"" TargetType=""Button"" BasedOn=""{StaticResource DarkButton}"">
      <Setter Property=""Background"" Value=""#331A1D""/>
      <Setter Property=""BorderBrush"" Value=""#EF4444""/>
      <Setter Property=""Foreground"" Value=""#FCA5A5""/>
    </Style>

    <Style x:Key=""NavButton"" TargetType=""Button"">
      <Setter Property=""Background"" Value=""Transparent""/>
      <Setter Property=""Foreground"" Value=""#9A9AB0""/>
      <Setter Property=""BorderThickness"" Value=""0,0,0,2""/>
      <Setter Property=""BorderBrush"" Value=""Transparent""/>
      <Setter Property=""Padding"" Value=""13,10""/>
      <Setter Property=""FontSize"" Value=""12.5""/>
      <Setter Property=""FontWeight"" Value=""Medium""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""Button"">
            <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"" Padding=""{TemplateBinding Padding}"">
              <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center""/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsMouseOver"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#22222C""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style x:Key=""PurpleSlider"" TargetType=""Slider"">
      <Setter Property=""Minimum"" Value=""0""/>
      <Setter Property=""Maximum"" Value=""100""/>
      <Setter Property=""Height"" Value=""22""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""Slider"">
            <Grid VerticalAlignment=""Center"">
              <Border Height=""8"" CornerRadius=""4"" Background=""#15151C"" BorderBrush=""#2E2E3D"" BorderThickness=""1""/>
              <Track x:Name=""PART_Track"">
                <Track.DecreaseRepeatButton>
                  <RepeatButton Command=""Slider.DecreaseLarge"" Focusable=""False"">
                    <RepeatButton.Template>
                      <ControlTemplate TargetType=""RepeatButton"">
                        <Border Height=""8"" CornerRadius=""4,0,0,4"">
                          <Border.Background>
                            <LinearGradientBrush StartPoint=""0,0"" EndPoint=""1,0"">
                              <GradientStop Color=""#772CE8"" Offset=""0""/>
                              <GradientStop Color=""#A970FF"" Offset=""1""/>
                            </LinearGradientBrush>
                          </Border.Background>
                        </Border>
                      </ControlTemplate>
                    </RepeatButton.Template>
                  </RepeatButton>
                </Track.DecreaseRepeatButton>
                <Track.IncreaseRepeatButton>
                  <RepeatButton Command=""Slider.IncreaseLarge"" Focusable=""False"">
                    <RepeatButton.Template>
                      <ControlTemplate TargetType=""RepeatButton"">
                        <Border Height=""8"" Background=""Transparent""/>
                      </ControlTemplate>
                    </RepeatButton.Template>
                  </RepeatButton>
                </Track.IncreaseRepeatButton>
                <Track.Thumb>
                  <Thumb Width=""16"" Height=""16"">
                    <Thumb.Template>
                      <ControlTemplate TargetType=""Thumb"">
                        <Ellipse Fill=""#A970FF"" Stroke=""#FFFFFF"" StrokeThickness=""1.5""/>
                      </ControlTemplate>
                    </Thumb.Template>
                  </Thumb>
                </Track.Thumb>
              </Track>
            </Grid>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style x:Key=""DarkCheckBox"" TargetType=""CheckBox"">
      <Setter Property=""Foreground"" Value=""#E0E0F0""/>
      <Setter Property=""FontSize"" Value=""12.5""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""CheckBox"">
            <StackPanel Orientation=""Horizontal"" VerticalAlignment=""Center"">
              <Border x:Name=""box"" Width=""17"" Height=""17"" CornerRadius=""4"" Background=""#16161D"" BorderBrush=""#52526B"" BorderThickness=""1.5"" Margin=""0,0,9,0"" VerticalAlignment=""Center"">
                <TextBlock x:Name=""chk"" Text=""✓"" Foreground=""#FFFFFF"" FontSize=""11"" FontWeight=""Bold"" HorizontalAlignment=""Center"" VerticalAlignment=""Center"" Visibility=""Collapsed""/>
              </Border>
              <ContentPresenter VerticalAlignment=""Center""/>
            </StackPanel>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsChecked"" Value=""True"">
                <Setter TargetName=""box"" Property=""Background"" Value=""#9146FF""/>
                <Setter TargetName=""box"" Property=""BorderBrush"" Value=""#A970FF""/>
                <Setter TargetName=""chk"" Property=""Visibility"" Value=""Visible""/>
              </Trigger>
              <Trigger Property=""IsMouseOver"" Value=""True"">
                <Setter TargetName=""box"" Property=""BorderBrush"" Value=""#A970FF""/>
              </Trigger>
              <Trigger Property=""IsEnabled"" Value=""False"">
                <Setter Property=""Opacity"" Value=""0.45""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style x:Key=""DarkRadio"" TargetType=""RadioButton"">
      <Setter Property=""Foreground"" Value=""#F0F0F8""/>
      <Setter Property=""FontWeight"" Value=""SemiBold""/>
      <Setter Property=""FontSize"" Value=""12.5""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""RadioButton"">
            <StackPanel Orientation=""Horizontal"" VerticalAlignment=""Center"">
              <Border x:Name=""outer"" Width=""16"" Height=""16"" CornerRadius=""8"" Background=""#16161D"" BorderBrush=""#6A6A84"" BorderThickness=""2"" Margin=""0,0,9,0"" VerticalAlignment=""Center"">
                <Ellipse x:Name=""dot"" Width=""7"" Height=""7"" Fill=""#A970FF"" Visibility=""Collapsed""/>
              </Border>
              <ContentPresenter VerticalAlignment=""Center""/>
            </StackPanel>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsChecked"" Value=""True"">
                <Setter TargetName=""outer"" Property=""BorderBrush"" Value=""#A970FF""/>
                <Setter TargetName=""dot"" Property=""Visibility"" Value=""Visible""/>
              </Trigger>
              <Trigger Property=""IsMouseOver"" Value=""True"">
                <Setter TargetName=""outer"" Property=""BorderBrush"" Value=""#A970FF""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style TargetType=""ComboBoxItem"">
      <Setter Property=""Background"" Value=""#1C1C23""/>
      <Setter Property=""Foreground"" Value=""#F0F0F8""/>
      <Setter Property=""Padding"" Value=""10,6""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""ComboBoxItem"">
            <Border x:Name=""bd"" Background=""{TemplateBinding Background}"" Padding=""{TemplateBinding Padding}"">
              <ContentPresenter/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsHighlighted"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#3A285C""/>
              </Trigger>
              <Trigger Property=""IsSelected"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#4D3182""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style x:Key=""DarkComboBox"" TargetType=""ComboBox"">
      <Setter Property=""Background"" Value=""#17171E""/>
      <Setter Property=""MinHeight"" Value=""32""/>
      <Setter Property=""Foreground"" Value=""#F0F0F8""/>
      <Setter Property=""BorderBrush"" Value=""#3A3A4C""/>
      <Setter Property=""BorderThickness"" Value=""1""/>
      <Setter Property=""Padding"" Value=""10,5""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""ComboBox"">
            <Grid MinHeight=""32"">
              <ToggleButton x:Name=""ToggleButton"" Focusable=""False"" IsChecked=""{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}"" ClickMode=""Press"">
                <ToggleButton.Template>
                  <ControlTemplate TargetType=""ToggleButton"">
                    <Border x:Name=""bd"" Background=""#17171E"" BorderBrush=""#3A3A4C"" BorderThickness=""1"" CornerRadius=""5"">
                      <Grid>
                        <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""28""/></Grid.ColumnDefinitions>
                        <TextBlock Grid.Column=""1"" Text=""▾"" Foreground=""#A8A8C0"" HorizontalAlignment=""Center"" VerticalAlignment=""Center"" FontSize=""12""/>
                      </Grid>
                    </Border>
                    <ControlTemplate.Triggers>
                      <Trigger Property=""IsMouseOver"" Value=""True"">
                        <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""#9146FF""/>
                      </Trigger>
                      <Trigger Property=""IsChecked"" Value=""True"">
                        <Setter TargetName=""bd"" Property=""BorderBrush"" Value=""#9146FF""/>
                      </Trigger>
                    </ControlTemplate.Triggers>
                  </ControlTemplate>
                </ToggleButton.Template>
              </ToggleButton>
              <ContentPresenter IsHitTestVisible=""False"" Content=""{TemplateBinding SelectionBoxItem}"" ContentTemplate=""{TemplateBinding SelectionBoxItemTemplate}"" Margin=""10,0,28,0"" VerticalAlignment=""Center"" HorizontalAlignment=""Left""/>
              <Popup IsOpen=""{TemplateBinding IsDropDownOpen}"" Placement=""Bottom"" AllowsTransparency=""True"" Focusable=""False"" PopupAnimation=""Slide"">
                <Border MinWidth=""{TemplateBinding ActualWidth}"" MaxHeight=""240"" Background=""#1C1C23"" BorderBrush=""#52526B"" BorderThickness=""1"" CornerRadius=""6"" Margin=""0,2,0,0"" Padding=""2"">
                  <ScrollViewer VerticalScrollBarVisibility=""Auto"">
                    <ItemsPresenter/>
                  </ScrollViewer>
                </Border>
              </Popup>
            </Grid>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style TargetType=""ListBoxItem"">
      <Setter Property=""Foreground"" Value=""#D4D4E4""/>
      <Setter Property=""Padding"" Value=""8,5""/>
      <Setter Property=""Cursor"" Value=""Hand""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""ListBoxItem"">
            <Border x:Name=""bd"" Background=""Transparent"" CornerRadius=""4"" Padding=""{TemplateBinding Padding}"" Margin=""0,1"">
              <ContentPresenter/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property=""IsMouseOver"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#282836""/>
              </Trigger>
              <Trigger Property=""IsSelected"" Value=""True"">
                <Setter TargetName=""bd"" Property=""Background"" Value=""#3A285C""/>
                <Setter Property=""Foreground"" Value=""#FFFFFF""/>
                <Setter Property=""FontWeight"" Value=""SemiBold""/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style TargetType=""ScrollBar"">
      <Setter Property=""Width"" Value=""8""/>
      <Setter Property=""MinWidth"" Value=""8""/>
      <Setter Property=""Background"" Value=""#15151C""/>
      <Setter Property=""Template"">
        <Setter.Value>
          <ControlTemplate TargetType=""ScrollBar"">
            <Border Background=""#15151C"" CornerRadius=""4"" Margin=""2,0,0,0"">
              <Track x:Name=""PART_Track"" IsDirectionReversed=""True"">
                <Track.Thumb>
                  <Thumb>
                    <Thumb.Template>
                      <ControlTemplate TargetType=""Thumb"">
                        <Border x:Name=""thumbBd"" Background=""#3A3A4E"" CornerRadius=""4""/>
                        <ControlTemplate.Triggers>
                          <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""thumbBd"" Property=""Background"" Value=""#9146FF""/>
                          </Trigger>
                        </ControlTemplate.Triggers>
                      </ControlTemplate>
                    </Thumb.Template>
                  </Thumb>
                </Track.Thumb>
              </Track>
            </Border>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
  </Window.Resources>

  <DockPanel LastChildFill=""True"">
    <!-- HEADER -->
    <Border DockPanel.Dock=""Top"" Background=""{StaticResource BgBar}"" BorderBrush=""{StaticResource BorderSubtle}"" BorderThickness=""0,0,0,1"" Padding=""18,10"">
      <StackPanel Orientation=""Horizontal"" VerticalAlignment=""Center"">
        <TextBlock Text=""🎁 Giveaway System Settings"" Tag=""i18n:hdr_title"" FontSize=""15"" FontWeight=""Bold"" Foreground=""#F5F5FF"" VerticalAlignment=""Center""/>
        <Border Background=""#2E2248"" BorderBrush=""#6B3FA0"" BorderThickness=""1"" CornerRadius=""10"" Padding=""9,2"" Margin=""12,0,0,0"" VerticalAlignment=""Center"">
          <TextBlock x:Name=""TxtVerBadge"" Text=""v2.0.0-dev"" Foreground=""#C49BFF"" FontSize=""11"" FontWeight=""Bold""/>
        </Border>
        <Border x:Name=""BdChanBadge"" Background=""#3A2B12"" BorderBrush=""#B47409"" BorderThickness=""1"" CornerRadius=""10"" Padding=""9,2"" Margin=""8,0,0,0"" VerticalAlignment=""Center"">
          <TextBlock x:Name=""TxtChanBadge"" Text=""CHANNEL: DEV"" Foreground=""#FBBF24"" FontSize=""11"" FontWeight=""Bold""/>
        </Border>
      </StackPanel>
    </Border>

    <!-- NAV TABS -->
    <Border DockPanel.Dock=""Top"" Background=""{StaticResource BgNav}"" BorderBrush=""{StaticResource BorderSubtle}"" BorderThickness=""0,0,0,1"" Padding=""12,0"">
      <StackPanel Orientation=""Horizontal"">
        <Button x:Name=""NavBtn0"" Content=""1. Giveaway &amp; Tickets"" Tag=""i18n:nav_0"" Style=""{StaticResource NavButton}""/>
        <Button x:Name=""NavBtn1"" Content=""2. Währung &amp; Kriterien"" Tag=""i18n:nav_1"" Style=""{StaticResource NavButton}""/>
        <Button x:Name=""NavBtn2"" Content=""3. Sprache &amp; Texte"" Tag=""i18n:nav_2"" Style=""{StaticResource NavButton}""/>
        <Button x:Name=""NavBtn3"" Content=""4. Update &amp; Kanal"" Tag=""i18n:nav_3"" Style=""{StaticResource NavButton}""/>
        <Button x:Name=""NavBtn4"" Content=""5. System &amp; Status"" Tag=""i18n:nav_4"" Style=""{StaticResource NavButton}""/>
        <Button x:Name=""NavBtn5"" Content=""6. Changelog"" Tag=""i18n:nav_5"" Style=""{StaticResource NavButton}""/>
      </StackPanel>
    </Border>

    <!-- FOOTER -->
    <Border DockPanel.Dock=""Bottom"" Background=""{StaticResource BgBar}"" BorderBrush=""{StaticResource BorderSubtle}"" BorderThickness=""0,1,0,0"" Padding=""18,10"">
      <Grid>
        <Grid.ColumnDefinitions>
          <ColumnDefinition Width=""*""/>
          <ColumnDefinition Width=""Auto""/>
        </Grid.ColumnDefinitions>
        <StackPanel Orientation=""Horizontal"" VerticalAlignment=""Center"">
          <Ellipse x:Name=""EllStatusDot"" Width=""8"" Height=""8"" Fill=""#22C55E"" Margin=""0,0,8,0""/>
          <TextBlock x:Name=""TxtStatus"" Text=""settings.json geladen"" Foreground=""{StaticResource TextMuted}"" FontSize=""12"" VerticalAlignment=""Center""/>
        </StackPanel>
        <StackPanel Grid.Column=""1"" Orientation=""Horizontal"">
          <Button x:Name=""BtnDefaults"" Content=""↺ Standardwerte"" Tag=""i18n:btn_defaults"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,0"" MinWidth=""125""/>
          <Button x:Name=""BtnCancel"" Content=""Schließen"" Tag=""i18n:btn_close"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,0""/>
          <Button x:Name=""BtnSave"" Content=""💾 Speichern"" Tag=""i18n:btn_save"" Style=""{StaticResource PrimaryButton}"" MinWidth=""125""/>
        </StackPanel>
      </Grid>
    </Border>

    <!-- TAB CONTENT AREA -->
    <Grid Margin=""18,16"">

      <!-- TAB 1: GIVEAWAY & TICKETS -->
      <Grid x:Name=""TabPanel0"" Visibility=""Visible"">
        <Grid.RowDefinitions>
          <RowDefinition Height=""Auto""/>
          <RowDefinition Height=""12""/>
          <RowDefinition Height=""*""/>
        </Grid.RowDefinitions>

        <Border Grid.Row=""0"" Style=""{StaticResource CardStyle}"" Padding=""12,8"">
          <StackPanel Orientation=""Horizontal"">
            <Button x:Name=""Tab1SubBtn0"" Content=""⚙️ Allgemein"" Tag=""i18n:subtab_general"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,0"" Padding=""14,6""/>
            <Button x:Name=""Tab1SubBtn1"" Content=""📋 Vorlagen"" Tag=""i18n:subtab_templates"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,0"" Padding=""14,6""/>
            <Button x:Name=""Tab1SubBtn2"" Content=""🔧 Erweitert (Variablen)"" Tag=""i18n:subtab_vars"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,0"" Padding=""14,6""/>
            <Button x:Name=""Tab1SubBtn3"" Content=""🎛️ Deck Sync"" Tag=""i18n:subtab_deck"" Style=""{StaticResource DarkButton}"" Padding=""14,6""/>
          </StackPanel>
        </Border>

        <!-- TAB 1 SUBMENÜ 0: ALLGEMEIN -->
        <Grid x:Name=""Tab1SubPanel0"" Grid.Row=""2"" Visibility=""Visible"">
        <Grid.ColumnDefinitions>
          <ColumnDefinition Width=""*""/>
          <ColumnDefinition Width=""16""/>
          <ColumnDefinition Width=""*""/>
        </Grid.ColumnDefinitions>

        <ScrollViewer Grid.Column=""0"" VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Disabled"">
          <Border Style=""{StaticResource CardStyle}"" Margin=""0,0,4,0"">
            <StackPanel>
              <TextBlock Text=""🎁 ALLGEMEIN, TIMING &amp; OVERLAY"" Tag=""i18n:t1_gen_title"" Style=""{StaticResource CardTitleStyle}""/>
              <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,10""/>

              <TextBlock Text=""Default-Giveaway (für !giveaway start ohne Parameter)"" Tag=""i18n:t1_def_tpl"" Style=""{StaticResource FieldLabelStyle}""/>
              <ComboBox x:Name=""CmbDefaultTemplate"" Style=""{StaticResource DarkComboBox}"" Height=""32"" Margin=""0,0,0,9""/>

              <TextBlock Text=""Standard-Gewinnpreis"" Tag=""i18n:t1_def_prize"" Style=""{StaticResource FieldLabelStyle}""/>
              <TextBox x:Name=""TxtDefaultPrize"" Style=""{StaticResource DarkTextBox}"" Height=""30"" Margin=""0,0,0,9""/>

              <Grid Margin=""0,0,0,9"">
                <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/> <ColumnDefinition Width=""10""/> <ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                <StackPanel Grid.Column=""0"">
                  <TextBlock Text=""Standard-Dauer (Min)"" Tag=""i18n:t1_def_dur"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtDefaultDurationMin"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                </StackPanel>
                <StackPanel Grid.Column=""2"">
                  <TextBlock Text=""Ziehungsdauer (ms)"" Tag=""i18n:t1_draw_ms"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtDrawDurationMs"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                </StackPanel>
              </Grid>

              <Grid Margin=""0,0,0,9"">
                <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/> <ColumnDefinition Width=""10""/> <ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                <StackPanel Grid.Column=""0"">
                  <TextBlock Text=""Teilnahme-Befehl"" Tag=""i18n:t1_join_cmd"" Style=""{StaticResource FieldLabelStyle}""/>
                  <ComboBox x:Name=""CmbJoinCommand"" Style=""{StaticResource DarkComboBox}"" Height=""30""/>
                </StackPanel>
                <StackPanel Grid.Column=""2"">
                  <TextBlock Text=""Overlay Auto-Hide (Sek.)"" Tag=""i18n:t1_autohide"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtOverlayAutoHideSec"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                </StackPanel>
              </Grid>

              <TextBlock Text=""Erinnerungen (Rest-Sek., Komma-getrennt)"" Tag=""i18n:t1_reminders"" Style=""{StaticResource FieldLabelStyle}""/>
              <TextBox x:Name=""TxtReminderSeconds"" Style=""{StaticResource DarkTextBox}"" Height=""30"" Margin=""0,0,0,9""/>

              <TextBlock Text=""Optionale Gewinner-Action (leer = aus)"" Tag=""i18n:t1_winner_act"" Style=""{StaticResource FieldLabelStyle}""/>
              <TextBox x:Name=""TxtWinnerActionName"" Style=""{StaticResource DarkTextBox}"" Height=""30"" Margin=""0,0,0,9""/>

              <TextBlock Text=""Tick-Timer GUID (Standard: Giveaway Tick Timer)"" Tag=""i18n:t1_tick_id"" Style=""{StaticResource FieldLabelStyle}""/>
              <TextBox x:Name=""TxtTickTimerId"" Style=""{StaticResource DarkTextBox}"" Height=""30"" Margin=""0,0,0,10""/>

              <CheckBox x:Name=""ChkAutoDrawOnClose"" Content=""Nach Timer-Ablauf automatisch schließen &amp; ziehen"" Tag=""i18n:t1_chk_autodraw"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,8""/>
              <CheckBox x:Name=""ChkOverlayAutoShow"" Content=""Overlay bei Start automatisch anzeigen"" Tag=""i18n:t1_chk_autoshow"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,8""/>
              <CheckBox x:Name=""ChkAnnounceEntries"" Content=""Ticket-Käufe im Chat ankündigen"" Tag=""i18n:t1_chk_announce"" Style=""{StaticResource DarkCheckBox}""/>
            </StackPanel>
          </Border>
        </ScrollViewer>

        <ScrollViewer Grid.Column=""2"" VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Disabled"">
          <Border Style=""{StaticResource CardStyle}"" Margin=""0,0,4,0"">
            <StackPanel>
              <TextBlock Text=""🎟️ TICKETS &amp; ROLLEN-MULTIPLIKATOREN"" Tag=""i18n:t1_tickets_title"" Style=""{StaticResource CardTitleStyle}""/>
              <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,10""/>

              <Grid Margin=""0,0,0,9"">
                <Grid.ColumnDefinitions>
                  <ColumnDefinition Width=""*""/> <ColumnDefinition Width=""8""/>
                  <ColumnDefinition Width=""*""/> <ColumnDefinition Width=""8""/>
                  <ColumnDefinition Width=""*""/>
                </Grid.ColumnDefinitions>
                <StackPanel Grid.Column=""0"">
                  <TextBlock Text=""Ticket-Preis"" Tag=""i18n:t1_ticket_cost"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtTicketCost"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                </StackPanel>
                <StackPanel Grid.Column=""2"">
                  <TextBlock Text=""Min. Tickets"" Tag=""i18n:t1_min_tickets"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtMinTickets"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                </StackPanel>
                <StackPanel Grid.Column=""4"">
                  <TextBlock Text=""Max. Tickets"" Tag=""i18n:t1_max_tickets"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtMaxTickets"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                </StackPanel>
              </Grid>

              <CheckBox x:Name=""ChkAllowTopUp"" Content=""Nachkauf weiterer Tickets bis zum Maximum erlauben"" Tag=""i18n:t1_chk_topup"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,10""/>

              <Grid Margin=""0,0,0,9"">
                <Grid.ColumnDefinitions>
                  <ColumnDefinition Width=""*""/> <ColumnDefinition Width=""8""/>
                  <ColumnDefinition Width=""*""/> <ColumnDefinition Width=""8""/>
                  <ColumnDefinition Width=""*""/>
                </Grid.ColumnDefinitions>
                <StackPanel Grid.Column=""0"">
                  <TextBlock Text=""Sub-Faktor"" Tag=""i18n:t1_sub_mult"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtSubMult"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                </StackPanel>
                <StackPanel Grid.Column=""2"">
                  <TextBlock Text=""VIP-Faktor"" Tag=""i18n:t1_vip_mult"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtVipMult"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                </StackPanel>
                <StackPanel Grid.Column=""4"">
                  <TextBlock Text=""Follower-Faktor"" Tag=""i18n:t1_fol_mult"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtFolMult"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                </StackPanel>
              </Grid>

              <TextBlock Text=""Multiplikator-Modus"" Tag=""i18n:t1_mult_mode"" Style=""{StaticResource FieldLabelStyle}""/>
              <ComboBox x:Name=""CmbMultMode"" Style=""{StaticResource DarkComboBox}"" Height=""32"" Margin=""0,0,0,14""/>

              <TextBlock Text=""⏱️ GEWINNER-CLAIM &amp; REROLL"" Tag=""i18n:t1_claim_title"" Style=""{StaticResource CardTitleStyle}""/>
              <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,10""/>

              <CheckBox x:Name=""ChkRequireClaim"" Content=""Gewinner muss Preis per Befehl bestätigen"" Tag=""i18n:t1_chk_claim"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,9""/>

              <Grid Margin=""0,0,0,9"">
                <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/> <ColumnDefinition Width=""10""/> <ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                <StackPanel Grid.Column=""0"">
                  <TextBlock Text=""Claim-Befehl"" Tag=""i18n:t1_claim_cmd"" Style=""{StaticResource FieldLabelStyle}""/>
                  <ComboBox x:Name=""CmbClaimCommand"" Style=""{StaticResource DarkComboBox}"" Height=""30""/>
                </StackPanel>
                <StackPanel Grid.Column=""2"">
                  <TextBlock Text=""Claim-Timeout (Sek.)"" Tag=""i18n:t1_claim_to"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtClaimTimeoutSec"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                </StackPanel>
              </Grid>

              <CheckBox x:Name=""ChkAutoReroll"" Content=""Bei Claim-Timeout automatisch neu auslosen (Reroll)"" Tag=""i18n:t1_chk_reroll"" Style=""{StaticResource DarkCheckBox}""/>
            </StackPanel>
          </Border>
        </ScrollViewer>
      </Grid>

        <!-- TAB 1 SUBMENÜ 1: GIVEAWAY-VORLAGEN (TEMPLATES) -->
        <Grid x:Name=""Tab1SubPanel1"" Grid.Row=""2"" Visibility=""Collapsed"">
          <Grid.ColumnDefinitions>
            <ColumnDefinition Width=""320""/>
            <ColumnDefinition Width=""16""/>
            <ColumnDefinition Width=""*""/>
          </Grid.ColumnDefinitions>

          <!-- LINKE SPALTE: VORLAGEN-LISTE & AKTIONEN -->
          <Border Grid.Column=""0"" Style=""{StaticResource CardStyle}"" Padding=""12,10"">
            <DockPanel LastChildFill=""True"">
              <StackPanel DockPanel.Dock=""Top"">
                <TextBlock Text=""📋 GIVEAWAY-VORLAGEN"" Tag=""i18n:t1_tpl_title"" Style=""{StaticResource CardTitleStyle}""/>
                <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,8""/>
                <TextBlock Text=""Starten via !giveaway start &lt;key&gt; oder !giveaway start (Default)."" Style=""{StaticResource HintStyle}"" Margin=""0,0,0,8""/>
              </StackPanel>

              <StackPanel DockPanel.Dock=""Bottom"" Margin=""0,10,0,0"">
                <Grid Margin=""0,0,0,6"">
                  <Grid.ColumnDefinitions>
                    <ColumnDefinition Width=""*""/> <ColumnDefinition Width=""6""/>
                    <ColumnDefinition Width=""*""/> <ColumnDefinition Width=""6""/>
                    <ColumnDefinition Width=""Auto""/>
                  </Grid.ColumnDefinitions>
                  <Button x:Name=""BtnTplAdd"" Grid.Column=""0"" Content=""➕ Neu"" Tag=""i18n:t1_tpl_btn_add"" Style=""{StaticResource PrimaryButton}"" Padding=""8,6""/>
                  <Button x:Name=""BtnTplDup"" Grid.Column=""2"" Content=""📋 Kopie"" Tag=""i18n:t1_tpl_btn_dup"" Style=""{StaticResource DarkButton}"" Padding=""8,6""/>
                  <Button x:Name=""BtnTplDelete"" Grid.Column=""4"" Content=""🗑️"" Style=""{StaticResource DangerButton}"" Padding=""10,6"" ToolTip=""Ausgewählte Vorlage löschen""/>
                </Grid>
                <Grid>
                  <Grid.ColumnDefinitions>
                    <ColumnDefinition Width=""*""/> <ColumnDefinition Width=""6""/>
                    <ColumnDefinition Width=""*""/>
                  </Grid.ColumnDefinitions>
                  <Button x:Name=""BtnTplSetDefault"" Grid.Column=""0"" Content=""⭐ Als Default"" Tag=""i18n:t1_tpl_btn_def"" Style=""{StaticResource AmberButton}"" Padding=""8,6""/>
                  <Button x:Name=""BtnTplStartNow"" Grid.Column=""2"" Content=""▶ Starten"" Tag=""i18n:t1_tpl_btn_start"" Style=""{StaticResource GreenButton}"" Padding=""8,6""/>
                </Grid>
              </StackPanel>

              <ListBox x:Name=""ListTemplates"" Background=""#16161D"" BorderBrush=""#323242"" Foreground=""#ECECF4"" FontFamily=""Consolas"" FontSize=""12""/>
            </DockPanel>
          </Border>

          <!-- RECHTE SPALTE: VORLAGE BEARBEITEN -->
          <ScrollViewer Grid.Column=""2"" VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Disabled"">
            <Border Style=""{StaticResource CardStyle}"" Margin=""0,0,4,0"">
              <StackPanel>
                <TextBlock Text=""✏️ VORLAGE BEARBEITEN"" Tag=""i18n:t1_tpl_edit_title"" Style=""{StaticResource CardTitleStyle}""/>
                <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,10""/>

                <TextBlock x:Name=""TxtTplEmptyHint"" Text=""Noch keine Vorlage ausgewählt. Klicke links auf '➕ Neu', um eine Giveaway-Vorlage anzulegen (z. B. 'steamkey')."" Style=""{StaticResource HintStyle}"" Margin=""0,6,0,6"" Visibility=""Visible""/>

                <StackPanel x:Name=""PnlTplEditor"" Visibility=""Collapsed"">
                  <Border Background=""#17171E"" BorderBrush=""#6B3FA0"" BorderThickness=""1"" CornerRadius=""6"" Padding=""10,7"" Margin=""0,0,0,12"">
                    <TextBlock x:Name=""TxtTplCmdPreview"" Text=""💬 Chat-Befehl: !giveaway start steamkey"" FontFamily=""Consolas"" FontSize=""12"" Foreground=""#C49BFF"" TextWrapping=""Wrap""/>
                  </Border>

                  <!-- BASIS -->
                  <Grid Margin=""0,0,0,9"">
                    <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/> <ColumnDefinition Width=""10""/> <ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                    <StackPanel Grid.Column=""0"">
                      <TextBlock Text=""Vorlagen-Key (für !giveaway start &lt;key&gt;)"" Style=""{StaticResource FieldLabelStyle}""/>
                      <TextBox x:Name=""TxtTplKey"" Style=""{StaticResource DarkTextBox}"" Height=""30"" ToolTip=""Nur Buchstaben, Ziffern, - und _ (z. B. steamkey)""/>
                    </StackPanel>
                    <StackPanel Grid.Column=""2"">
                      <TextBlock Text=""Gewinnpreis"" Style=""{StaticResource FieldLabelStyle}""/>
                      <TextBox x:Name=""TxtTplPrize"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                    </StackPanel>
                  </Grid>

                  <Grid Margin=""0,0,0,9"">
                    <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/> <ColumnDefinition Width=""10""/> <ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                    <StackPanel Grid.Column=""0"">
                      <TextBlock Text=""Dauer (Min., 0 = unbegrenzt)"" Style=""{StaticResource FieldLabelStyle}""/>
                      <TextBox x:Name=""TxtTplDuration"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                    </StackPanel>
                    <StackPanel Grid.Column=""2"">
                      <TextBlock Text=""Währungssystem"" Style=""{StaticResource FieldLabelStyle}""/>
                      <ComboBox x:Name=""CmbTplCurrency"" Style=""{StaticResource DarkComboBox}"" Height=""32""/>
                    </StackPanel>
                  </Grid>

                  <Grid Margin=""0,0,0,9"">
                    <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/> <ColumnDefinition Width=""10""/> <ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                    <StackPanel Grid.Column=""0"">
                      <TextBlock Text=""Teilnahme-Befehl (Join)"" Style=""{StaticResource FieldLabelStyle}""/>
                      <ComboBox x:Name=""CmbTplJoinCmd"" Style=""{StaticResource DarkComboBox}"" Height=""32""/>
                    </StackPanel>
                    <StackPanel Grid.Column=""2"">
                      <TextBlock Text=""Claim-Befehl"" Style=""{StaticResource FieldLabelStyle}""/>
                      <ComboBox x:Name=""CmbTplClaimCmd"" Style=""{StaticResource DarkComboBox}"" Height=""32""/>
                    </StackPanel>
                  </Grid>

                  <!-- TICKETS & MULTIPLIKATOREN -->
                  <Grid Margin=""0,0,0,9"">
                    <Grid.ColumnDefinitions>
                      <ColumnDefinition Width=""*""/> <ColumnDefinition Width=""8""/>
                      <ColumnDefinition Width=""*""/> <ColumnDefinition Width=""8""/>
                      <ColumnDefinition Width=""*""/>
                    </Grid.ColumnDefinitions>
                    <StackPanel Grid.Column=""0"">
                      <TextBlock Text=""Ticket-Preis"" Style=""{StaticResource FieldLabelStyle}""/>
                      <TextBox x:Name=""TxtTplCost"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                    </StackPanel>
                    <StackPanel Grid.Column=""2"">
                      <TextBlock Text=""Min. Tickets"" Style=""{StaticResource FieldLabelStyle}""/>
                      <TextBox x:Name=""TxtTplMinTickets"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                    </StackPanel>
                    <StackPanel Grid.Column=""4"">
                      <TextBlock Text=""Max. Tickets"" Style=""{StaticResource FieldLabelStyle}""/>
                      <TextBox x:Name=""TxtTplMaxTickets"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                    </StackPanel>
                  </Grid>

                  <CheckBox x:Name=""ChkTplAllowTopUp"" Content=""Nachkauf weiterer Tickets bis zum Maximum erlauben"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,9""/>

                  <Grid Margin=""0,0,0,9"">
                    <Grid.ColumnDefinitions>
                      <ColumnDefinition Width=""*""/> <ColumnDefinition Width=""8""/>
                      <ColumnDefinition Width=""*""/> <ColumnDefinition Width=""8""/>
                      <ColumnDefinition Width=""*""/> <ColumnDefinition Width=""8""/>
                      <ColumnDefinition Width=""*""/>
                    </Grid.ColumnDefinitions>
                    <StackPanel Grid.Column=""0"">
                      <TextBlock Text=""Sub-Faktor"" Style=""{StaticResource FieldLabelStyle}""/>
                      <TextBox x:Name=""TxtTplSubMult"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                    </StackPanel>
                    <StackPanel Grid.Column=""2"">
                      <TextBlock Text=""VIP-Faktor"" Style=""{StaticResource FieldLabelStyle}""/>
                      <TextBox x:Name=""TxtTplVipMult"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                    </StackPanel>
                    <StackPanel Grid.Column=""4"">
                      <TextBlock Text=""Follower-Faktor"" Style=""{StaticResource FieldLabelStyle}""/>
                      <TextBox x:Name=""TxtTplFolMult"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                    </StackPanel>
                    <StackPanel Grid.Column=""6"">
                      <TextBlock Text=""Multi-Modus"" Style=""{StaticResource FieldLabelStyle}""/>
                      <ComboBox x:Name=""CmbTplMultMode"" Style=""{StaticResource DarkComboBox}"" Height=""32""/>
                    </StackPanel>
                  </Grid>

                  <!-- TEILNAHMEKRITERIEN -->
                  <Border Height=""1"" Background=""#30303E"" Margin=""0,4,0,10""/>
                  <Grid Margin=""0,0,0,8"">
                    <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/> <ColumnDefinition Width=""8""/> <ColumnDefinition Width=""*""/> <ColumnDefinition Width=""8""/> <ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                    <CheckBox x:Name=""ChkTplReqFollower"" Grid.Column=""0"" Content=""Nur Follower"" Style=""{StaticResource DarkCheckBox}""/>
                    <CheckBox x:Name=""ChkTplReqSub"" Grid.Column=""2"" Content=""Subscriber-Only"" Style=""{StaticResource DarkCheckBox}""/>
                    <CheckBox x:Name=""ChkTplReqVip"" Grid.Column=""4"" Content=""VIP-Only"" Style=""{StaticResource DarkCheckBox}""/>
                  </Grid>

                  <Grid Margin=""0,0,0,9"">
                    <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/> <ColumnDefinition Width=""10""/> <ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                    <StackPanel Grid.Column=""0"">
                      <TextBlock Text=""Min. Follow-Tage"" Style=""{StaticResource FieldLabelStyle}""/>
                      <TextBox x:Name=""TxtTplMinFollowDays"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                    </StackPanel>
                    <StackPanel Grid.Column=""2"">
                      <TextBlock Text=""Zusätzl. Follow-Min."" Style=""{StaticResource FieldLabelStyle}""/>
                      <TextBox x:Name=""TxtTplMinFollowMin"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                    </StackPanel>
                  </Grid>

                  <Grid Margin=""0,0,0,9"">
                    <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/> <ColumnDefinition Width=""10""/> <ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                    <StackPanel Grid.Column=""0"">
                      <TextBlock Text=""MultiRank-System (optional)"" Style=""{StaticResource FieldLabelStyle}""/>
                      <ComboBox x:Name=""CmbTplRankSystem"" Style=""{StaticResource DarkComboBox}"" Height=""32""/>
                    </StackPanel>
                    <StackPanel Grid.Column=""2"">
                      <TextBlock Text=""Mindestrang (optional)"" Style=""{StaticResource FieldLabelStyle}""/>
                      <ComboBox x:Name=""CmbTplReqRank"" Style=""{StaticResource DarkComboBox}"" Height=""32""/>
                    </StackPanel>
                  </Grid>

                  <!-- CLAIM & GEWINNER-ACTION -->
                  <Border Height=""1"" Background=""#30303E"" Margin=""0,4,0,10""/>
                  <Grid Margin=""0,0,0,8"">
                    <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/> <ColumnDefinition Width=""10""/> <ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                    <CheckBox x:Name=""ChkTplReqClaim"" Grid.Column=""0"" Content=""Claim erforderlich"" Style=""{StaticResource DarkCheckBox}"" VerticalAlignment=""Center""/>
                    <StackPanel Grid.Column=""2"">
                      <TextBlock Text=""Claim-Timeout (Sek.)"" Style=""{StaticResource FieldLabelStyle}""/>
                      <TextBox x:Name=""TxtTplClaimTimeout"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                    </StackPanel>
                  </Grid>

                  <Grid Margin=""0,0,0,9"">
                    <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/> <ColumnDefinition Width=""10""/> <ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                    <CheckBox x:Name=""ChkTplAutoDraw"" Grid.Column=""0"" Content=""Nach Timer automatisch ziehen"" Style=""{StaticResource DarkCheckBox}""/>
                    <CheckBox x:Name=""ChkTplAutoReroll"" Grid.Column=""2"" Content=""Auto-Reroll bei Claim-Timeout"" Style=""{StaticResource DarkCheckBox}""/>
                  </Grid>

                  <TextBlock Text=""Gewinner-Action für diese Vorlage (leer = keine Action)"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtTplWinnerAction"" Style=""{StaticResource DarkTextBox}"" Height=""30"" Margin=""0,0,0,12""/>

                  <Button x:Name=""BtnTplApply"" Content=""✅ Vorlage übernehmen"" Tag=""i18n:t1_tpl_btn_apply"" Style=""{StaticResource GreenButton}"" HorizontalAlignment=""Right"" Padding=""16,7""/>
                </StackPanel>
              </StackPanel>
            </Border>
          </ScrollViewer>
        </Grid>

        <!-- TAB 1 SUBMENÜ 2: ERWEITERT (LIVE-VARIABLEN-EDITOR) -->
        <Grid x:Name=""Tab1SubPanel2"" Grid.Row=""2"" Visibility=""Collapsed"">
          <Grid.RowDefinitions>
            <RowDefinition Height=""Auto""/>
            <RowDefinition Height=""10""/>
            <RowDefinition Height=""*""/>
          </Grid.RowDefinitions>

          <Border Grid.Row=""0"" Style=""{StaticResource CardStyle}"" Padding=""12,8"">
            <Grid>
              <Grid.ColumnDefinitions>
                <ColumnDefinition Width=""185""/>
                <ColumnDefinition Width=""8""/>
                <ColumnDefinition Width=""*""/>
                <ColumnDefinition Width=""8""/>
                <ColumnDefinition Width=""Auto""/>
              </Grid.ColumnDefinitions>
              <ComboBox x:Name=""CmbVarCat"" Grid.Column=""0"" Style=""{StaticResource DarkComboBox}""/>
              <TextBox x:Name=""TxtVarSearch"" Grid.Column=""2"" Style=""{StaticResource DarkTextBox}"" Tag=""i18n:|tip:var_search_tip"" ToolTip=""Nach Variablenname oder Beschreibung filtern""/>
              <Button x:Name=""BtnVarReload"" Grid.Column=""4"" Content=""🔄 Live laden"" Tag=""i18n:var_btn_reload"" Style=""{StaticResource PrimaryButton}"" Padding=""12,5""/>
            </Grid>
          </Border>

          <Grid Grid.Row=""2"">
            <Grid.ColumnDefinitions>
              <ColumnDefinition Width=""*""/>
              <ColumnDefinition Width=""14""/>
              <ColumnDefinition Width=""380""/>
            </Grid.ColumnDefinitions>

            <Border Grid.Column=""0"" Style=""{StaticResource CardStyle}"" Padding=""12,10"">
              <DockPanel LastChildFill=""True"">
                <TextBlock DockPanel.Dock=""Top"" Text=""📋 STREAMER.BOT GLOBAL VARIABLES (LIVE)"" Tag=""i18n:var_list_title"" Style=""{StaticResource CardTitleStyle}""/>
                <ListBox x:Name=""ListPluginVars"" Background=""#16161D"" BorderBrush=""#323242"" Foreground=""#ECECF4"" FontFamily=""Consolas"" FontSize=""12""/>
              </DockPanel>
            </Border>

            <Border Grid.Column=""2"" Style=""{StaticResource CardStyle}"" Padding=""12,10"">
              <DockPanel LastChildFill=""False"">
                <StackPanel DockPanel.Dock=""Top"">
                  <TextBlock Text=""✏️ WERT KORRIGIEREN / LIVE SETZEN"" Tag=""i18n:var_edit_title"" Style=""{StaticResource CardTitleStyle}""/>
                  <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,10""/>

                  <TextBlock x:Name=""TxtVarSelKey"" Text=""—"" FontFamily=""Consolas"" FontSize=""13.5"" FontWeight=""Bold"" Foreground=""#C49BFF""/>
                  <TextBlock x:Name=""TxtVarSelDesc"" Text=""Wähle links eine Variable aus."" Tag=""i18n:var_select_hint"" Style=""{StaticResource HintStyle}"" Margin=""0,2,0,10""/>

                  <!-- INT / LONG EDITOR -->
                  <StackPanel x:Name=""PnlVarEditInt"" Visibility=""Collapsed"" Margin=""0,0,0,10"">
                    <TextBlock Text=""Ganzzahl-Wert:"" Tag=""i18n:var_int_lbl"" Style=""{StaticResource HintStyle}"" Margin=""0,0,0,4""/>
                    <TextBox x:Name=""TxtVarIntVal"" Style=""{StaticResource DarkTextBox}"" FontFamily=""Consolas"" FontSize=""13""/>
                    <WrapPanel Margin=""0,6,0,0"">
                      <Button x:Name=""BtnVarMinus10"" Content=""-10"" Style=""{StaticResource DarkButton}"" Padding=""8,3"" Margin=""0,0,5,0""/>
                      <Button x:Name=""BtnVarMinus1"" Content=""-1"" Style=""{StaticResource DarkButton}"" Padding=""8,3"" Margin=""0,0,5,0""/>
                      <Button x:Name=""BtnVarPlus1"" Content=""+1"" Style=""{StaticResource DarkButton}"" Padding=""8,3"" Margin=""0,0,5,0""/>
                      <Button x:Name=""BtnVarPlus10"" Content=""+10"" Style=""{StaticResource DarkButton}"" Padding=""8,3"" Margin=""0,0,5,0""/>
                      <Button x:Name=""BtnVarZero"" Content=""= 0"" Style=""{StaticResource DarkButton}"" Padding=""8,3""/>
                    </WrapPanel>
                  </StackPanel>

                  <!-- BOOL EDITOR -->
                  <StackPanel x:Name=""PnlVarEditBool"" Visibility=""Collapsed"" Margin=""0,0,0,10"">
                    <TextBlock Text=""Status (Boolean):"" Tag=""i18n:var_bool_lbl"" Style=""{StaticResource HintStyle}"" Margin=""0,0,0,6""/>
                    <Grid>
                      <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""8""/><ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                      <Button x:Name=""BtnVarBoolTrue"" Grid.Column=""0"" Content=""🟢 true"" Style=""{StaticResource GreenButton}"" Padding=""8,6""/>
                      <Button x:Name=""BtnVarBoolFalse"" Grid.Column=""2"" Content=""🔴 false"" Style=""{StaticResource DangerButton}"" Padding=""8,6""/>
                    </Grid>
                  </StackPanel>

                  <!-- STRING EDITOR -->
                  <StackPanel x:Name=""PnlVarEditStr"" Visibility=""Visible"" Margin=""0,0,0,10"">
                    <TextBlock Text=""Text-Wert:"" Tag=""i18n:var_str_lbl"" Style=""{StaticResource HintStyle}"" Margin=""0,0,0,4""/>
                    <TextBox x:Name=""TxtVarStrVal"" Style=""{StaticResource DarkTextBox}"" FontFamily=""Consolas"" AcceptsReturn=""True"" TextWrapping=""Wrap"" Height=""66"" VerticalContentAlignment=""Top""/>
                  </StackPanel>

                  <Grid Margin=""0,2,0,0"">
                    <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""6""/><ColumnDefinition Width=""Auto""/><ColumnDefinition Width=""6""/><ColumnDefinition Width=""Auto""/></Grid.ColumnDefinitions>
                    <Button x:Name=""BtnVarApply"" Grid.Column=""0"" Content=""✅ Live setzen"" Tag=""i18n:var_btn_apply"" Style=""{StaticResource GreenButton}"" Padding=""10,6""/>
                    <Button x:Name=""BtnVarReset"" Grid.Column=""2"" Content=""↺ Standard"" Tag=""i18n:var_btn_reset"" Style=""{StaticResource DarkButton}"" Padding=""10,6""/>
                    <Button x:Name=""BtnVarUnset"" Grid.Column=""4"" Content=""🗑️"" Tag=""i18n:|tip:var_unset_tip"" Style=""{StaticResource DangerButton}"" Padding=""10,6"" ToolTip=""Variable in Streamer.bot löschen (Unset)""/>
                  </Grid>
                </StackPanel>

                <!-- FREIE VARIABLE -->
                <Border DockPanel.Dock=""Bottom"" Background=""#17171E"" BorderBrush=""#323242"" BorderThickness=""1"" CornerRadius=""6"" Padding=""10,8"">
                  <StackPanel>
                    <TextBlock Text=""➕ Freie Global-Variable setzen"" Tag=""i18n:var_custom_title"" FontWeight=""Bold"" FontSize=""11.5"" Foreground=""#C4C4DC"" Margin=""0,0,0,6""/>
                    <Grid Margin=""0,0,0,6"">
                      <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""6""/><ColumnDefinition Width=""82""/></Grid.ColumnDefinitions>
                      <TextBox x:Name=""TxtCustomVarKey"" Grid.Column=""0"" Style=""{StaticResource DarkTextBox}"" FontFamily=""Consolas"" ToolTip=""Variablenname (z. B. sbot_giveaway_custom)""/>
                      <ComboBox x:Name=""CmbCustomVarType"" Grid.Column=""2"" Style=""{StaticResource DarkComboBox}""/>
                    </Grid>
                    <Grid>
                      <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""6""/><ColumnDefinition Width=""Auto""/></Grid.ColumnDefinitions>
                      <TextBox x:Name=""TxtCustomVarVal"" Grid.Column=""0"" Style=""{StaticResource DarkTextBox}"" FontFamily=""Consolas""/>
                      <Button x:Name=""BtnCustomVarApply"" Grid.Column=""2"" Content=""Setzen"" Tag=""i18n:var_custom_apply"" Style=""{StaticResource PrimaryButton}"" Padding=""10,4""/>
                    </Grid>
                  </StackPanel>
                </Border>
              </DockPanel>
            </Border>
          </Grid>
        </Grid>

        <!-- TAB 1 SUBMENÜ 3: DECK SYNC (STREAM DECK & ONLINE DECK) -->
        <Grid x:Name=""Tab1SubPanel3"" Grid.Row=""2"" Visibility=""Collapsed"">
          <Grid.RowDefinitions>
            <RowDefinition Height=""*""/>
            <RowDefinition Height=""12""/>
            <RowDefinition Height=""Auto""/>
          </Grid.RowDefinitions>

          <Grid Grid.Row=""0"">
            <Grid.ColumnDefinitions>
              <ColumnDefinition Width=""*""/>
              <ColumnDefinition Width=""16""/>
              <ColumnDefinition Width=""*""/>
            </Grid.ColumnDefinitions>

            <!-- LINKE SPALTE: ELGATO STREAM DECK -->
            <ScrollViewer Grid.Column=""0"" VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Disabled"">
              <Border Style=""{StaticResource CardStyle}"" Margin=""0,0,4,0"">
                <StackPanel>
                  <TextBlock Text=""🎛️ ELGATO STREAM DECK (streamdeck.streamer.bot)"" Style=""{StaticResource CardTitleStyle}""/>
                  <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,10""/>

                  <CheckBox x:Name=""ChkStreamDeckEnabled"" Content=""Elgato Stream Deck Sync aktivieren"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,10""/>

                  <TextBlock Text=""Overlay-Toggle Button-ID (Action Switch)"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtStreamDeckButtonId"" Style=""{StaticResource DarkTextBox}"" Height=""30"" FontFamily=""Consolas"" Margin=""0,0,0,9""/>

                  <TextBlock Text=""Optional: Indicator Button-ID (Status &amp; Teilnehmer)"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtStreamDeckIndicatorButtonId"" Style=""{StaticResource DarkTextBox}"" Height=""30"" FontFamily=""Consolas"" Margin=""0,0,0,9""/>

                  <CheckBox x:Name=""ChkStreamDeckInvertState"" Content=""Button-Status invertieren (An = 0, Aus = 1)"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,12""/>

                  <TextBlock Text=""Live-Test (nutzt aktuelle Felder)"" Style=""{StaticResource FieldLabelStyle}""/>
                  <Grid>
                    <Grid.ColumnDefinitions>
                      <ColumnDefinition Width=""*""/> <ColumnDefinition Width=""6""/>
                      <ColumnDefinition Width=""*""/> <ColumnDefinition Width=""6""/>
                      <ColumnDefinition Width=""*""/>
                    </Grid.ColumnDefinitions>
                    <Button x:Name=""BtnTestStreamDeckOn"" Grid.Column=""0"" Content=""🧪 An"" Style=""{StaticResource GreenButton}"" Padding=""8,6""/>
                    <Button x:Name=""BtnTestStreamDeckOff"" Grid.Column=""2"" Content=""🧪 Aus"" Style=""{StaticResource DarkButton}"" Padding=""8,6""/>
                    <Button x:Name=""BtnTestStreamDeckIndicator"" Grid.Column=""4"" Content=""🧪 Indicator"" Style=""{StaticResource PrimaryButton}"" Padding=""8,6""/>
                  </Grid>
                </StackPanel>
              </Border>
            </ScrollViewer>

            <!-- RECHTE SPALTE: STREAMER.BOT ONLINE DECK -->
            <ScrollViewer Grid.Column=""2"" VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Disabled"">
              <Border Style=""{StaticResource CardStyle}"" Margin=""0,0,4,0"">
                <StackPanel>
                  <TextBlock Text=""🌐 ONLINE DECK (decks.streamer.bot)"" Style=""{StaticResource CardTitleStyle}""/>
                  <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,10""/>

                  <CheckBox x:Name=""ChkOnlineDeckEnabled"" Content=""Online Deck Sync aktivieren"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,10""/>

                  <TextBlock Text=""Online Deck ID"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtOnlineDeckId"" Style=""{StaticResource DarkTextBox}"" Height=""30"" FontFamily=""Consolas"" Margin=""0,0,0,9""/>

                  <TextBlock Text=""Overlay-Toggle Item-ID"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtOnlineDeckItemId"" Style=""{StaticResource DarkTextBox}"" Height=""30"" FontFamily=""Consolas"" Margin=""0,0,0,9""/>

                  <TextBlock Text=""Optional: Indicator Item-ID (Status &amp; Teilnehmer)"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtOnlineDeckIndicatorItemId"" Style=""{StaticResource DarkTextBox}"" Height=""30"" FontFamily=""Consolas"" Margin=""0,0,0,9""/>

                  <CheckBox x:Name=""ChkOnlineDeckInvertState"" Content=""Button-Status invertieren (An = 0, Aus = 1)"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,12""/>

                  <TextBlock Text=""Live-Test (nutzt aktuelle Felder)"" Style=""{StaticResource FieldLabelStyle}""/>
                  <Grid>
                    <Grid.ColumnDefinitions>
                      <ColumnDefinition Width=""*""/> <ColumnDefinition Width=""6""/>
                      <ColumnDefinition Width=""*""/> <ColumnDefinition Width=""6""/>
                      <ColumnDefinition Width=""*""/>
                    </Grid.ColumnDefinitions>
                    <Button x:Name=""BtnTestOnlineDeckOn"" Grid.Column=""0"" Content=""🧪 An"" Style=""{StaticResource GreenButton}"" Padding=""8,6""/>
                    <Button x:Name=""BtnTestOnlineDeckOff"" Grid.Column=""2"" Content=""🧪 Aus"" Style=""{StaticResource DarkButton}"" Padding=""8,6""/>
                    <Button x:Name=""BtnTestOnlineDeckIndicator"" Grid.Column=""4"" Content=""🧪 Indicator"" Style=""{StaticResource PrimaryButton}"" Padding=""8,6""/>
                  </Grid>
                </StackPanel>
              </Border>
            </ScrollViewer>
          </Grid>

          <!-- GEMEINSAME INDICATOR-FORMATIERUNG -->
          <Border Grid.Row=""2"" Style=""{StaticResource CardStyle}"" Padding=""14,10"">
            <StackPanel>
              <TextBlock Text=""📊 INDICATOR-BUTTON FORMAT (OPTIONAL)"" Style=""{StaticResource CardTitleStyle}""/>
              <Grid Margin=""0,4,0,4"">
                <Grid.ColumnDefinitions>
                  <ColumnDefinition Width=""*""/> <ColumnDefinition Width=""14""/> <ColumnDefinition Width=""*""/>
                </Grid.ColumnDefinitions>
                <StackPanel Grid.Column=""0"">
                  <TextBlock Text=""Titel-Vorlage bei aktivem Giveaway"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtDeckIndicatorTitleFormat"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                </StackPanel>
                <StackPanel Grid.Column=""2"">
                  <TextBlock Text=""Titel bei IDLE (kein Giveaway aktiv)"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtDeckIndicatorIdleTitle"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                </StackPanel>
              </Grid>
              <TextBlock Text=""Platzhalter: %participants%, %tickets%, %status%, %prize%, %winner%, \n (Zeilenumbruch)"" Style=""{StaticResource HintStyle}""/>
            </StackPanel>
          </Border>
        </Grid>
      </Grid>

      <!-- TAB 2: WÄHRUNG & KRITERIEN -->
      <Grid x:Name=""TabPanel1"" Visibility=""Collapsed"">
        <Grid.ColumnDefinitions>
          <ColumnDefinition Width=""*""/>
          <ColumnDefinition Width=""16""/>
          <ColumnDefinition Width=""*""/>
        </Grid.ColumnDefinitions>

        <ScrollViewer Grid.Column=""0"" VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Disabled"">
          <Border Style=""{StaticResource CardStyle}"" Margin=""0,0,4,0"">
            <StackPanel>
              <TextBlock Text=""💰 WÄHRUNGSSYSTEM &amp; STREAMELEMENTS"" Tag=""i18n:t2_curr_title"" Style=""{StaticResource CardTitleStyle}""/>
              <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,10""/>

              <Border x:Name=""BdCurrUserVar"" Background=""#17171E"" BorderBrush=""#9146FF"" BorderThickness=""1.5"" CornerRadius=""6"" Padding=""10,8"" Margin=""0,0,0,7"">
                <StackPanel>
                  <RadioButton x:Name=""RbCurrUserVar"" GroupName=""CurrSys"" Content=""📦 Streamer.bot User-Variable (uservar)"" Tag=""i18n:t2_curr_uservar"" Style=""{StaticResource DarkRadio}""/>
                  <TextBlock Text=""Nutzt lokale Twitch/YouTube User-Variablen (z. B. points)."" Style=""{StaticResource HintStyle}"" Margin=""24,3,0,0""/>
                </StackPanel>
              </Border>

              <Border x:Name=""BdCurrSe"" Background=""#17171E"" BorderBrush=""#323242"" BorderThickness=""1.5"" CornerRadius=""6"" Padding=""10,8"" Margin=""0,0,0,7"">
                <StackPanel>
                  <RadioButton x:Name=""RbCurrSe"" GroupName=""CurrSys"" Content=""☁️ StreamElements API v2 (streamelements)"" Tag=""i18n:t2_curr_se"" Style=""{StaticResource DarkRadio}""/>
                  <TextBlock Text=""Nutzt StreamElements-Punkte über Channel-ID + lokalen JWT."" Style=""{StaticResource HintStyle}"" Margin=""24,3,0,0""/>
                </StackPanel>
              </Border>

              <Border x:Name=""BdCurrNone"" Background=""#17171E"" BorderBrush=""#323242"" BorderThickness=""1.5"" CornerRadius=""6"" Padding=""10,8"" Margin=""0,0,0,10"">
                <StackPanel>
                  <RadioButton x:Name=""RbCurrNone"" GroupName=""CurrSys"" Content=""🎁 Kostenlos / Ohne Währung (none)"" Tag=""i18n:t2_curr_none"" Style=""{StaticResource DarkRadio}""/>
                  <TextBlock Text=""Kostenlose Giveaways ohne Punkteabzug."" Style=""{StaticResource HintStyle}"" Margin=""24,3,0,0""/>
                </StackPanel>
              </Border>

              <Grid Margin=""0,0,0,9"">
                <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/> <ColumnDefinition Width=""10""/> <ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                <StackPanel Grid.Column=""0"">
                  <TextBlock Text=""UserVar Name (bei uservar)"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtCurrencyVarName"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                </StackPanel>
                <StackPanel Grid.Column=""2"">
                  <TextBlock Text=""Währungs-Label (z. B. Rubine)"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtCurrencyLabel"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                </StackPanel>
              </Grid>

              <CheckBox x:Name=""ChkRefundOnCancel"" Content=""Einsätze bei !giveaway cancel automatisch erstatten"" Tag=""i18n:t2_chk_refund"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,10""/>

              <TextBlock Text=""StreamElements Channel-ID"" Style=""{StaticResource FieldLabelStyle}""/>
              <TextBox x:Name=""TxtSeChannelId"" Style=""{StaticResource DarkTextBox}"" Height=""30"" Margin=""0,0,0,9""/>

              <TextBlock Text=""StreamElements JWT-Token (export-sicher!)"" Style=""{StaticResource FieldLabelStyle}""/>
              <Grid Margin=""0,0,0,4"">
                <Grid.ColumnDefinitions>
                  <ColumnDefinition Width=""*""/>
                  <ColumnDefinition Width=""6""/>
                  <ColumnDefinition Width=""Auto""/>
                  <ColumnDefinition Width=""6""/>
                  <ColumnDefinition Width=""Auto""/>
                </Grid.ColumnDefinitions>
                <PasswordBox x:Name=""PwdSeJwt"" Grid.Column=""0"" Style=""{StaticResource DarkPasswordBox}"" Height=""30""/>
                <TextBox x:Name=""TxtSeJwtPlain"" Grid.Column=""0"" Style=""{StaticResource DarkTextBox}"" Height=""30"" Visibility=""Collapsed""/>
                <Button x:Name=""BtnToggleSeJwt"" Grid.Column=""2"" Content=""👁"" Style=""{StaticResource DarkButton}"" Padding=""10,4"" Height=""30""/>
                <Button x:Name=""BtnClearSeJwt"" Grid.Column=""4"" Content=""🗑"" Style=""{StaticResource DangerButton}"" Padding=""10,4"" Height=""30""/>
              </Grid>
              <TextBlock x:Name=""TxtSeJwtStatus"" Text=""Speicherort: plugins\sbot_giveaway\data\streamelements_jwt.txt (niemals in settings.json)."" Style=""{StaticResource HintStyle}""/>
            </StackPanel>
          </Border>
        </ScrollViewer>

        <ScrollViewer Grid.Column=""2"" VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Disabled"">
          <Border Style=""{StaticResource CardStyle}"" Margin=""0,0,4,0"">
            <StackPanel>
              <TextBlock Text=""🛡️ TEILNAHMEKRITERIEN &amp; AUSSCHLÜSSE"" Tag=""i18n:t2_elig_title"" Style=""{StaticResource CardTitleStyle}""/>
              <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,10""/>

              <TextBlock Text=""Ausgeschlossene Gruppen (Komma-getrennt)"" Tag=""i18n:t2_excl_groups"" Style=""{StaticResource FieldLabelStyle}""/>
              <TextBox x:Name=""TxtExcludedGroups"" Style=""{StaticResource DarkTextBox}"" Height=""30"" Margin=""0,0,0,9""/>

              <TextBlock Text=""Ausgeschlossene Accounts (Komma-getrennt)"" Tag=""i18n:t2_excl_users"" Style=""{StaticResource FieldLabelStyle}""/>
              <TextBox x:Name=""TxtExcludedUsers"" Style=""{StaticResource DarkTextBox}"" Height=""30"" Margin=""0,0,0,9""/>

              <CheckBox x:Name=""ChkExcludeBroadcaster"" Content=""Broadcaster von der Teilnahme ausschließen"" Tag=""i18n:t2_chk_excl_bc"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,8""/>
              <CheckBox x:Name=""ChkRequireFollower"" Content=""Nur für Kanal-Follower erlauben"" Tag=""i18n:t2_chk_req_fol"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,8""/>

              <Grid Margin=""0,0,0,8"">
                <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/> <ColumnDefinition Width=""10""/> <ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                <StackPanel Grid.Column=""0"">
                  <TextBlock Text=""Min. Follow-Tage"" Tag=""i18n:t2_min_fol_days"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtMinFollowDays"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                </StackPanel>
                <StackPanel Grid.Column=""2"">
                  <TextBlock Text=""Zusätzl. Follow-Minuten"" Tag=""i18n:t2_min_fol_min"" Style=""{StaticResource FieldLabelStyle}""/>
                  <TextBox x:Name=""TxtMinFollowMinutes"" Style=""{StaticResource DarkTextBox}"" Height=""30""/>
                </StackPanel>
              </Grid>

              <Border Background=""#17171E"" BorderBrush=""#2E2E3E"" BorderThickness=""1"" CornerRadius=""6"" Padding=""9,6"" Margin=""0,0,0,10"">
                <TextBlock Text=""✅ Follower-Check aktivierbar: Die Sub-Action 'Twitch → Followers → Get Follow Age Info for Target (User)' ist automatisch in '[Giveaway] Join / Buy Tickets' enthalten."" Style=""{StaticResource HintStyle}""/>
              </Border>

              <Grid Margin=""0,0,0,10"">
                <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/> <ColumnDefinition Width=""10""/> <ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                <CheckBox x:Name=""ChkRequireSub"" Grid.Column=""0"" Content=""Subscriber-Only"" Style=""{StaticResource DarkCheckBox}""/>
                <CheckBox x:Name=""ChkRequireVip"" Grid.Column=""2"" Content=""VIP-Only"" Style=""{StaticResource DarkCheckBox}""/>
              </Grid>

              <TextBlock Text=""MultiRank Standard-System (für !giveawayrank)"" Tag=""i18n:t2_rank_sys"" Style=""{StaticResource FieldLabelStyle}""/>
              <ComboBox x:Name=""CmbRankSystemName"" Style=""{StaticResource DarkComboBox}"" Height=""32"" Margin=""0,0,0,9""/>

              <TextBlock Text=""MultiRank Standard-Mindestrang"" Tag=""i18n:t2_rank_min"" Style=""{StaticResource FieldLabelStyle}""/>
              <ComboBox x:Name=""CmbRequiredRank"" Style=""{StaticResource DarkComboBox}"" Height=""32""/>
            </StackPanel>
          </Border>
        </ScrollViewer>
      </Grid>

      <!-- TAB 3: SPRACHE & TEXTE -->
      <DockPanel x:Name=""TabPanel2"" Visibility=""Collapsed"">
        <Border DockPanel.Dock=""Top"" Style=""{StaticResource CardStyle}"" Padding=""14,10"" Margin=""0,0,0,14"">
          <DockPanel>
            <StackPanel Orientation=""Horizontal"" VerticalAlignment=""Center"">
              <TextBlock Text=""Sprache (giveawayLanguage):"" Tag=""i18n:lang_lbl"" FontWeight=""SemiBold"" VerticalAlignment=""Center"" Margin=""0,0,12,0""/>
              <ComboBox x:Name=""CmbLang"" Style=""{StaticResource DarkComboBox}"" Width=""200"" Height=""32""/>
            </StackPanel>
            <StackPanel Orientation=""Horizontal"" HorizontalAlignment=""Right"">
              <Button x:Name=""BtnLoadTemplate"" Content=""📋 Vorlage übernehmen"" Tag=""i18n:lang_btn_tpl"" Style=""{StaticResource DarkButton}"" Margin=""0,0,8,0""/>
              <Button x:Name=""BtnResetTexts"" Content=""↺ Custom-Texte leeren"" Tag=""i18n:lang_btn_reset"" Style=""{StaticResource DarkButton}""/>
            </StackPanel>
          </DockPanel>
        </Border>

        <Grid>
          <Grid.ColumnDefinitions>
            <ColumnDefinition Width=""290""/>
            <ColumnDefinition Width=""14""/>
            <ColumnDefinition Width=""*""/>
          </Grid.ColumnDefinitions>

          <Border Grid.Column=""0"" Style=""{StaticResource CardStyle}"">
            <DockPanel>
              <TextBlock DockPanel.Dock=""Top"" Text=""📂 NACHRICHTEN-KEYS"" Tag=""i18n:lang_keys_title"" Style=""{StaticResource CardTitleStyle}""/>
              <ListBox x:Name=""ListMsgs"" Background=""#17171E"" Foreground=""#E8E8F4"" BorderBrush=""#3A3A4C"" BorderThickness=""1"" Padding=""4""/>
            </DockPanel>
          </Border>

          <Border Grid.Column=""2"" Style=""{StaticResource CardStyle}"">
            <DockPanel LastChildFill=""False"">
              <TextBlock x:Name=""LblEditKey"" DockPanel.Dock=""Top"" Text=""✏️ EDITOR"" Style=""{StaticResource CardTitleStyle}""/>
              <TextBox x:Name=""TxtMsgEditor"" DockPanel.Dock=""Top"" Style=""{StaticResource DarkTextBox}"" Height=""105"" TextWrapping=""Wrap"" AcceptsReturn=""True"" VerticalContentAlignment=""Top"" VerticalScrollBarVisibility=""Auto"" Margin=""0,0,0,10""/>
              <TextBlock DockPanel.Dock=""Top"" Text=""Klickbare Platzhalter (fügt an Cursor-Position ein):"" Tag=""i18n:lang_placeholders_hint"" Style=""{StaticResource HintStyle}"" Margin=""0,0,0,6""/>
              <ScrollViewer DockPanel.Dock=""Top"" MaxHeight=""82"" VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Disabled"" Margin=""0,0,0,10"">
                <WrapPanel x:Name=""WrapChips""/>
              </ScrollViewer>
              <Border DockPanel.Dock=""Bottom"" Background=""#17171E"" BorderBrush=""#3E3E54"" BorderThickness=""1"" CornerRadius=""6"" Padding=""12,10"">
                <TextBlock x:Name=""TxtMsgPreview"" Foreground=""#C4C4DC"" FontSize=""12.5"" TextWrapping=""Wrap"" LineHeight=""19""/>
              </Border>
            </DockPanel>
          </Border>
        </Grid>
      </DockPanel>

      <!-- TAB 4: UPDATE & KANAL (VERBINDLICHES 2-SPALTEN-EINHEITSLAYOUT) -->
      <Grid x:Name=""TabPanel3"" Visibility=""Collapsed"">
        <Grid.ColumnDefinitions>
          <ColumnDefinition Width=""*""/>
          <ColumnDefinition Width=""16""/>
          <ColumnDefinition Width=""*""/>
        </Grid.ColumnDefinitions>

        <Border Grid.Column=""0"" Style=""{StaticResource CardStyle}"">
          <StackPanel>
            <TextBlock Text=""📡 UPDATE-KANAL &amp; AUTOMATIK"" Tag=""i18n:upd_chan_title"" Style=""{StaticResource CardTitleStyle}""/>
            <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,12""/>

            <Border x:Name=""BdChanStable"" Background=""#17171E"" BorderBrush=""#323242"" BorderThickness=""1.5"" CornerRadius=""6"" Padding=""12,10"" Margin=""0,0,0,10"">
              <StackPanel>
                <RadioButton x:Name=""RbChanStable"" GroupName=""UpdChan"" Content=""📦 Stable (GitHub-Releases)"" Tag=""i18n:upd_stable_radio"" Style=""{StaticResource DarkRadio}""/>
                <TextBlock Text=""Stabile Releases von main."" Tag=""i18n:upd_stable_hint"" Style=""{StaticResource HintStyle}"" Margin=""24,4,0,0""/>
              </StackPanel>
            </Border>

            <Border x:Name=""BdChanDev"" Background=""#17171E"" BorderBrush=""#9146FF"" BorderThickness=""1.5"" CornerRadius=""6"" Padding=""12,10"" Margin=""0,0,0,14"">
              <StackPanel>
                <RadioButton x:Name=""RbChanDev"" GroupName=""UpdChan"" Content=""🧪 Dev / Beta (dev-Branch)"" Tag=""i18n:upd_dev_radio"" Style=""{StaticResource DarkRadio}""/>
                <TextBlock Text=""Neueste Builds direkt vom dev-Branch."" Tag=""i18n:upd_dev_hint"" Style=""{StaticResource HintStyle}"" Margin=""24,4,0,0""/>
              </StackPanel>
            </Border>

            <CheckBox x:Name=""ChkAutoUpd"" Content=""Automatisch auf Updates prüfen (alle 24h)"" Tag=""i18n:upd_auto_chk"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,10""/>
            <CheckBox x:Name=""ChkNotifyChat"" Content=""Bei neuem Update im Twitch-Chat benachrichtigen"" Tag=""i18n:upd_notify_chk"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,14""/>

            <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,12""/>
            <TextBlock Text=""🔑 GITHUB-TOKEN (OPTIONAL, DPAPI-VERSCHLÜSSELT)"" Tag=""i18n:upd_tok_title"" Style=""{StaticResource CardTitleStyle}""/>
            <TextBlock x:Name=""TxtTokenStatus"" Text=""Status: wird geprüft..."" Style=""{StaticResource HintStyle}"" Margin=""0,0,0,6""/>
            <PasswordBox x:Name=""PwdGitHubToken"" Background=""#17171E"" Foreground=""#F0F0F8"" BorderBrush=""#3A3A4C"" BorderThickness=""1"" Padding=""8,5"" CaretBrush=""#F0F0F8"" Margin=""0,0,0,8""/>
            <Grid>
              <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""8""/><ColumnDefinition Width=""Auto""/></Grid.ColumnDefinitions>
              <Button x:Name=""BtnSaveToken"" Grid.Column=""0"" Content=""🔒 Token verschlüsselt speichern"" Tag=""i18n:upd_tok_save"" Style=""{StaticResource DarkButton}""/>
              <Button x:Name=""BtnClearToken"" Grid.Column=""2"" Content=""🗑️ Entfernen"" Tag=""i18n:upd_tok_clear"" Style=""{StaticResource DangerButton}""/>
            </Grid>
          </StackPanel>
        </Border>

        <Border Grid.Column=""2"" Style=""{StaticResource CardStyle}"">
          <DockPanel LastChildFill=""False"">
            <StackPanel DockPanel.Dock=""Top"">
              <TextBlock Text=""🚀 UPDATE-STEUERUNG"" Tag=""i18n:upd_ctrl_title"" Style=""{StaticResource CardTitleStyle}""/>
              <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,12""/>

              <Border x:Name=""BdUpdBanner"" Background=""#2E2414"" BorderBrush=""#F59E0B"" BorderThickness=""1.5"" CornerRadius=""6"" Padding=""12,10"" Margin=""0,0,0,12"">
                <StackPanel>
                  <TextBlock Text=""Installierte Version:"" Tag=""i18n:upd_installed_lbl"" Style=""{StaticResource HintStyle}""/>
                  <TextBlock x:Name=""TxtUpdBannerVer"" Text=""v2.0.0-dev (DEV)"" FontSize=""15"" FontWeight=""Bold"" Foreground=""#FCD34D"" Margin=""0,2,0,2""/>
                  <TextBlock x:Name=""TxtUpdBannerRemote"" Text=""Remote-Version: wird geprüft..."" Foreground=""#FCD34D"" FontSize=""12"" Margin=""0,0,0,2""/>
                  <TextBlock x:Name=""TxtUpdBannerStatus"" Text=""Automatischer Abgleich mit GitHub läuft..."" Foreground=""#FDE68A"" FontSize=""12"" TextWrapping=""Wrap""/>
                </StackPanel>
              </Border>

              <Button x:Name=""BtnCheckNow"" Content=""🔍 Jetzt auf Updates prüfen"" Tag=""i18n:upd_btn_check"" Style=""{StaticResource DarkButton}"" Margin=""0,0,0,8""/>
              <Button x:Name=""BtnDlUpdate"" Content=""⬇️ Update herunterladen (update.sb)"" Tag=""i18n:upd_btn_dl"" Style=""{StaticResource PrimaryButton}"" Margin=""0,0,0,8""/>
              <Button x:Name=""BtnRollback"" Content=""⏪ Rollback auf letztes Stable-Release"" Tag=""i18n:upd_btn_rb"" Style=""{StaticResource AmberButton}"" Margin=""0,0,0,8""/>
              <Button x:Name=""BtnOpenUpdDir"" Content=""📂 Update-Ordner öffnen"" Tag=""i18n:upd_btn_open"" Style=""{StaticResource DarkButton}""/>
            </StackPanel>

            <TextBlock DockPanel.Dock=""Bottom"" Text=""Ablage: plugins\sbot_giveaway\updates\&lt;ver|dev-sha&gt;\update.sb"" Style=""{StaticResource HintStyle}""/>
          </DockPanel>
        </Border>
      </Grid>

      <!-- TAB 5: SYSTEM & STATUS -->
      <Grid x:Name=""TabPanel4"" Visibility=""Collapsed"">
        <Grid.ColumnDefinitions>
          <ColumnDefinition Width=""*""/>
          <ColumnDefinition Width=""16""/>
          <ColumnDefinition Width=""*""/>
        </Grid.ColumnDefinitions>

        <Border Grid.Column=""0"" Style=""{StaticResource CardStyle}"">
          <DockPanel LastChildFill=""False"">
            <StackPanel DockPanel.Dock=""Top"">
              <DockPanel Margin=""0,0,0,8"">
                <TextBlock Text=""📡 LIVE-STATUS &amp; WARTUNG (1s AUTO-REFRESH)"" Tag=""i18n:sys_live_title"" Foreground=""#D7C2FF"" FontWeight=""Bold"" FontSize=""12.5"" VerticalAlignment=""Center""/>
                <StackPanel DockPanel.Dock=""Right"" Orientation=""Horizontal"" HorizontalAlignment=""Right"" VerticalAlignment=""Center"">
                  <Ellipse x:Name=""EllLiveDot"" Width=""8"" Height=""8"" Fill=""#22C55E"" Margin=""0,0,6,0""/>
                  <TextBlock x:Name=""TxtLiveBadge"" Text=""BEREIT"" Foreground=""#4ADE80"" FontSize=""11.5"" FontWeight=""Bold""/>
                </StackPanel>
              </DockPanel>
              <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,12""/>

              <Border Background=""#17171E"" BorderBrush=""#3E3E54"" BorderThickness=""1"" CornerRadius=""6"" Padding=""12,10"" Margin=""0,0,0,14"">
                <TextBlock x:Name=""TxtLiveBox"" Foreground=""#E8E8F4"" FontSize=""12.5"" TextWrapping=""Wrap"" LineHeight=""20""/>
              </Border>

              <Button x:Name=""BtnReloadSettings"" Content=""🔄 settings.json von Disk neu laden"" Tag=""i18n:sys_btn_reload"" Style=""{StaticResource DarkButton}"" Margin=""0,0,0,9""/>
              <Button x:Name=""BtnOpenGitHub"" Content=""🌐 GitHub-Repository öffnen"" Tag=""i18n:sys_btn_github"" Style=""{StaticResource DarkButton}""/>
            </StackPanel>

            <TextBlock DockPanel.Dock=""Bottom"" Text=""Hinweis: Änderungen werden nach Klick auf „Speichern“ sofort von allen laufenden Actions übernommen."" Tag=""i18n:sys_save_hint"" Style=""{StaticResource HintStyle}""/>
          </DockPanel>
        </Border>

        <Border Grid.Column=""2"" Style=""{StaticResource CardStyle}"">
          <DockPanel LastChildFill=""False"">
            <StackPanel DockPanel.Dock=""Top"">
              <TextBlock Text=""🛠️ DIAGNOSE, DEBUG &amp; ABLAGE"" Tag=""i18n:sys_diag_title"" Style=""{StaticResource CardTitleStyle}""/>
              <Border Height=""1"" Background=""#30303E"" Margin=""0,0,0,12""/>

              <CheckBox x:Name=""ChkDebug"" Content=""Erweitertes Debug-Logging im Streamer.bot-Log aktivieren"" Tag=""i18n:sys_debug_chk"" Style=""{StaticResource DarkCheckBox}"" Margin=""0,0,0,14""/>

              <Border Background=""#17171E"" BorderBrush=""#3E3E54"" BorderThickness=""1"" CornerRadius=""6"" Padding=""12,10"" Margin=""0,0,0,14"">
                <TextBlock Text=""💾 Einheitliche Plugin-Ablagestruktur:&#10;• settings.json: plugins\sbot_giveaway\data\settings.json&#10;• Auto-Backups: plugins\sbot_giveaway\data\backups\ (letzte 10)&#10;• StreamElements JWT: plugins\sbot_giveaway\data\streamelements_jwt.txt&#10;• GitHub Token: plugins\sbot_giveaway\data\github_token.txt&#10;• Updates: plugins\sbot_giveaway\updates\&lt;ver|dev-sha&gt;\"" Style=""{StaticResource HintStyle}"" LineHeight=""18""/>
              </Border>
            </StackPanel>

            <StackPanel DockPanel.Dock=""Bottom"">
              <Grid Margin=""0,0,0,8"">
                <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/> <ColumnDefinition Width=""10""/> <ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                <Button x:Name=""BtnOpenPluginDir"" Grid.Column=""0"" Content=""📂 Plugin-Ordner"" Tag=""i18n:sys_btn_plugin_dir"" Style=""{StaticResource DarkButton}""/>
                <Button x:Name=""BtnOpenDataDir"" Grid.Column=""2"" Content=""📁 Data-Ordner"" Tag=""i18n:sys_btn_data_dir"" Style=""{StaticResource DarkButton}""/>
              </Grid>
              <Grid>
                <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/> <ColumnDefinition Width=""10""/> <ColumnDefinition Width=""*""/></Grid.ColumnDefinitions>
                <Button x:Name=""BtnOpenBackupsDir"" Grid.Column=""0"" Content=""🗂️ Backups-Ordner"" Tag=""i18n:sys_btn_backups_dir"" Style=""{StaticResource DarkButton}""/>
                <Button x:Name=""BtnMigrate"" Grid.Column=""2"" Content=""📋 Legacy-Migration"" Tag=""i18n:sys_btn_migrate"" Style=""{StaticResource AmberButton}""/>
              </Grid>
            </StackPanel>
          </DockPanel>
        </Border>
      </Grid>

      <!-- TAB 6: CHANGELOG -->
      <Grid x:Name=""TabPanel5"" Visibility=""Collapsed"">
        <Border Style=""{StaticResource CardStyle}"">
          <DockPanel LastChildFill=""True"">
            <DockPanel DockPanel.Dock=""Top"" Margin=""0,0,0,8"">
              <TextBlock Text=""📜 LETZTE FIXES &amp; ÄNDERUNGEN (GITHUB)"" Tag=""i18n:chg_title"" Foreground=""#D7C2FF"" FontWeight=""Bold"" FontSize=""12.5"" VerticalAlignment=""Center""/>
              <StackPanel DockPanel.Dock=""Right"" Orientation=""Horizontal"" HorizontalAlignment=""Right"">
                <Button x:Name=""BtnLogDev"" Content=""🧪 Dev-Commits"" Tag=""i18n:chg_btn_dev"" Style=""{StaticResource DarkButton}"" Padding=""10,5"" Margin=""0,0,6,0""/>
                <Button x:Name=""BtnLogStable"" Content=""📦 Releases"" Tag=""i18n:chg_btn_stable"" Style=""{StaticResource DarkButton}"" Padding=""10,5"" Margin=""0,0,10,0""/>
                <Button x:Name=""BtnLogRefresh"" Content=""🔄 Aktualisieren"" Tag=""i18n:chg_btn_refresh"" Style=""{StaticResource DarkButton}"" Padding=""10,5"" Margin=""0,0,6,0""/>
                <Button x:Name=""BtnLogOpenGitHub"" Content=""🌐 Auf GitHub öffnen"" Tag=""i18n:chg_btn_github"" Style=""{StaticResource DarkButton}"" Padding=""10,5""/>
              </StackPanel>
            </DockPanel>
            <Border DockPanel.Dock=""Top"" Height=""1"" Background=""#30303E"" Margin=""0,0,0,10""/>
            <TextBlock x:Name=""TxtChangelogMeta"" DockPanel.Dock=""Top"" Text=""Klicke auf „Aktualisieren“ oder wechsle die Ansicht, um die letzten Fixes aus GitHub zu laden."" Tag=""i18n:chg_meta_init"" Style=""{StaticResource HintStyle}"" Margin=""0,0,0,10""/>
            <ScrollViewer VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Disabled"">
              <StackPanel x:Name=""PnlChangelogList"" Margin=""0,0,4,0""/>
            </ScrollViewer>
          </DockPanel>
        </Border>
      </Grid>
    </Grid>
  </DockPanel>
</Window>";
    }

    private static readonly string[] GiveawayInternalExcludedCommands = new string[]
    {
        "!giveaway",
        "!giveawayupdate",
        "!giveawaygetupdate",
        "!tickets",
        "!mychance",
        "!giveawayrank"
    };

    protected virtual List<string> LoadMultirankSystems(string currentSystem)
    {
        var list = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            string raw = CPH.GetGlobalVar<string>("sbot_multirank_knownSystems", true);
            if (string.IsNullOrWhiteSpace(raw))
                raw = CPH.GetGlobalVar<string>("MULTIRANK_knownSystems", true);
            if (!string.IsNullOrWhiteSpace(raw))
            {
                List<string> parsed = JsonConvert.DeserializeObject<List<string>>(raw);
                if (parsed != null)
                {
                    for (int i = 0; i < parsed.Count; i++)
                    {
                        string s = StripControlChars(parsed[i] ?? "").Trim();
                        if (!string.IsNullOrEmpty(s) && seen.Add(s))
                            list.Add(s);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            DebugLog($"LoadMultirankSystems failed: {SanitizeLogText(ex.Message)}");
        }

        string cur = StripControlChars(currentSystem ?? "").Trim();
        if (!string.IsNullOrEmpty(cur) && seen.Add(cur))
            list.Add(cur);

        list.Sort(StringComparer.OrdinalIgnoreCase);
        return list;
    }

    protected virtual List<MultirankEntry> LoadMultirankRanks(string systemName, string currentRank)
    {
        var result = new List<MultirankEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string sys = StripControlChars(systemName ?? "").Trim();

        if (!string.IsNullOrEmpty(sys))
        {
            try
            {
                string raw = CPH.GetGlobalVar<string>(sys, true);
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    List<MultirankEntry> parsed = JsonConvert.DeserializeObject<List<MultirankEntry>>(raw);
                    if (parsed != null)
                    {
                        for (int i = 0; i < parsed.Count; i++)
                        {
                            MultirankEntry e = parsed[i];
                            if (e == null) continue;
                            string rName = StripControlChars(e.Rank ?? "").Trim();
                            if (!string.IsNullOrEmpty(rName) && seen.Add(rName))
                                result.Add(new MultirankEntry { Rank = rName, Points = e.Points });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                DebugLog($"LoadMultirankRanks('{SanitizeLogText(sys)}') failed: {SanitizeLogText(ex.Message)}");
            }
        }

        result.Sort(delegate (MultirankEntry a, MultirankEntry b)
        {
            int cmp = a.Points.CompareTo(b.Points);
            return cmp != 0 ? cmp : StringComparer.OrdinalIgnoreCase.Compare(a.Rank, b.Rank);
        });

        string cur = StripControlChars(currentRank ?? "").Trim();
        if (!string.IsNullOrEmpty(cur) && seen.Add(cur))
            result.Add(new MultirankEntry { Rank = cur, Points = -1 });

        return result;
    }

    protected virtual List<string> LoadStreamerBotCommands(
        string currentCmd,
        string defaultCmd,
        string[] fallbackDefaults,
        string[] extraExcludedTokens)
    {
        var giveawayCmds = new List<string>();
        var otherCmds = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var excluded = new HashSet<string>(GiveawayInternalExcludedCommands, StringComparer.OrdinalIgnoreCase);

        if (extraExcludedTokens != null)
        {
            for (int i = 0; i < extraExcludedTokens.Length; i++)
            {
                string exTok = NormalizeCommandToken(extraExcludedTokens[i], "");
                if (!string.IsNullOrEmpty(exTok))
                    excluded.Add(exTok);
            }
        }

        string cur = NormalizeCommandToken(currentCmd, defaultCmd);

        Action<string, bool, bool> addToken = delegate (string raw, bool isGiveawayGroup, bool bypassExclusion)
        {
            string tok = NormalizeCommandToken(raw, "");
            if (string.IsNullOrEmpty(tok)) return;
            if (!bypassExclusion && excluded.Contains(tok) && !string.Equals(tok, cur, StringComparison.OrdinalIgnoreCase))
                return;
            if (!seen.Add(tok)) return;
            if (isGiveawayGroup) giveawayCmds.Add(tok);
            else otherCmds.Add(tok);
        };

        try
        {
            var rawCommands = CPH.GetCommands();
            if (rawCommands != null)
            {
                foreach (var cmd in rawCommands)
                {
                    if (cmd == null || !cmd.Enabled) continue;
                    if (cmd.Commands == null || cmd.Commands.Count == 0) continue;

                    string grp = cmd.Group ?? "";
                    bool isGiveaway = grp.IndexOf("Giveaway", StringComparison.OrdinalIgnoreCase) >= 0;

                    for (int i = 0; i < cmd.Commands.Count; i++)
                        addToken(cmd.Commands[i], isGiveaway, false);
                }
            }
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} Could not query Streamer.bot commands via CPH.GetCommands(): {SanitizeLogText(ex.Message)}");
        }

        if (giveawayCmds.Count == 0 && fallbackDefaults != null)
        {
            for (int i = 0; i < fallbackDefaults.Length; i++)
                addToken(fallbackDefaults[i], true, true);
        }

        addToken(cur, true, true);

        giveawayCmds.Sort(StringComparer.OrdinalIgnoreCase);
        otherCmds.Sort(StringComparer.OrdinalIgnoreCase);
        giveawayCmds.AddRange(otherCmds);
        return giveawayCmds;
    }

    private static void SelectComboByTag(ComboBox cmb, string tagValue)
    {
        if (cmb == null) return;
        for (int i = 0; i < cmb.Items.Count; i++)
        {
            var item = cmb.Items[i] as ComboBoxItem;
            if (item != null && item.Tag != null && string.Equals(item.Tag.ToString(), tagValue, StringComparison.OrdinalIgnoreCase))
            {
                cmb.SelectedItem = item;
                return;
            }
        }
        if (cmb.Items.Count > 0) cmb.SelectedIndex = 0;
    }

    private static string GetSelectedComboTag(ComboBox cmb, string fallback)
    {
        if (cmb == null) return fallback;
        var item = cmb.SelectedItem as ComboBoxItem;
        if (item != null && item.Tag != null)
            return item.Tag.ToString();
        return fallback;
    }

    private Window BuildSettingsWindow()
    {
        Window win = (Window)XamlReader.Parse(BuildSettingsXaml());
        PluginSettings working = LoadSettings().Clone();
        string currentUiLang = ResolveGuiLanguage(working.Language);
        Action<string> applyGuiLanguage = null;

        win.Title = UiText("hdr_title", currentUiLang) + $" — v{ScriptVersion} ({working.UpdateChannel.ToUpperInvariant()})";
        ImageSource iconImg = CreatePluginWindowIcon();
        if (iconImg != null)
            win.Icon = iconImg;
        win.SourceInitialized += delegate
        {
            TryEnableDarkTitleBar(new WindowInteropHelper(win).Handle);
        };

        Func<byte, byte, byte, SolidColorBrush> brush = delegate (byte r, byte g, byte b)
        {
            return new SolidColorBrush(Color.FromRgb(r, g, b));
        };

        // Header & Footer controls
        var txtVerBadge = (TextBlock)win.FindName("TxtVerBadge");
        var bdChanBadge = (Border)win.FindName("BdChanBadge");
        var txtChanBadge = (TextBlock)win.FindName("TxtChanBadge");
        var ellStatusDot = (System.Windows.Shapes.Ellipse)win.FindName("EllStatusDot");
        var txtStatus = (TextBlock)win.FindName("TxtStatus");
        var btnDefaults = (Button)win.FindName("BtnDefaults");
        var btnCancel = (Button)win.FindName("BtnCancel");
        var btnSave = (Button)win.FindName("BtnSave");

        // Navigation
        var navBtns = new Button[]
        {
            (Button)win.FindName("NavBtn0"),
            (Button)win.FindName("NavBtn1"),
            (Button)win.FindName("NavBtn2"),
            (Button)win.FindName("NavBtn3"),
            (Button)win.FindName("NavBtn4"),
            (Button)win.FindName("NavBtn5")
        };
        var tabPanels = new UIElement[]
        {
            (UIElement)win.FindName("TabPanel0"),
            (UIElement)win.FindName("TabPanel1"),
            (UIElement)win.FindName("TabPanel2"),
            (UIElement)win.FindName("TabPanel3"),
            (UIElement)win.FindName("TabPanel4"),
            (UIElement)win.FindName("TabPanel5")
        };

        // Tab 1 controls (Giveaway & Tickets)
        var cmbDefaultTemplate = (ComboBox)win.FindName("CmbDefaultTemplate");
        var txtDefaultPrize = (TextBox)win.FindName("TxtDefaultPrize");
        var txtDefaultDurationMin = (TextBox)win.FindName("TxtDefaultDurationMin");
        var txtDrawDurationMs = (TextBox)win.FindName("TxtDrawDurationMs");
        var cmbJoinCommand = (ComboBox)win.FindName("CmbJoinCommand");
        var txtOverlayAutoHideSec = (TextBox)win.FindName("TxtOverlayAutoHideSec");
        var txtReminderSeconds = (TextBox)win.FindName("TxtReminderSeconds");
        var txtWinnerActionName = (TextBox)win.FindName("TxtWinnerActionName");
        var txtTickTimerId = (TextBox)win.FindName("TxtTickTimerId");
        var chkAutoDrawOnClose = (CheckBox)win.FindName("ChkAutoDrawOnClose");
        var chkOverlayAutoShow = (CheckBox)win.FindName("ChkOverlayAutoShow");
        var chkAnnounceEntries = (CheckBox)win.FindName("ChkAnnounceEntries");

        var txtTicketCost = (TextBox)win.FindName("TxtTicketCost");
        var txtMinTickets = (TextBox)win.FindName("TxtMinTickets");
        var txtMaxTickets = (TextBox)win.FindName("TxtMaxTickets");
        var chkAllowTopUp = (CheckBox)win.FindName("ChkAllowTopUp");
        var txtSubMult = (TextBox)win.FindName("TxtSubMult");
        var txtVipMult = (TextBox)win.FindName("TxtVipMult");
        var txtFolMult = (TextBox)win.FindName("TxtFolMult");
        var cmbMultMode = (ComboBox)win.FindName("CmbMultMode");
        var chkRequireClaim = (CheckBox)win.FindName("ChkRequireClaim");
        var cmbClaimCommand = (ComboBox)win.FindName("CmbClaimCommand");
        var txtClaimTimeoutSec = (TextBox)win.FindName("TxtClaimTimeoutSec");
        var chkAutoReroll = (CheckBox)win.FindName("ChkAutoReroll");

        cmbMultMode.Items.Add(new ComboBoxItem { Content = "highest — Höchster Rollen-Bonus", Tag = "highest" });
        cmbMultMode.Items.Add(new ComboBoxItem { Content = "stack — Multiplikativ kombinieren", Tag = "stack" });

        // Tab 2 controls (Währung & Kriterien)
        var bdCurrUserVar = (Border)win.FindName("BdCurrUserVar");
        var rbCurrUserVar = (RadioButton)win.FindName("RbCurrUserVar");
        var bdCurrSe = (Border)win.FindName("BdCurrSe");
        var rbCurrSe = (RadioButton)win.FindName("RbCurrSe");
        var bdCurrNone = (Border)win.FindName("BdCurrNone");
        var rbCurrNone = (RadioButton)win.FindName("RbCurrNone");
        var txtCurrencyVarName = (TextBox)win.FindName("TxtCurrencyVarName");
        var txtCurrencyLabel = (TextBox)win.FindName("TxtCurrencyLabel");
        var chkRefundOnCancel = (CheckBox)win.FindName("ChkRefundOnCancel");
        var txtSeChannelId = (TextBox)win.FindName("TxtSeChannelId");
        var pwdSeJwt = (PasswordBox)win.FindName("PwdSeJwt");
        var txtSeJwtPlain = (TextBox)win.FindName("TxtSeJwtPlain");
        var btnToggleSeJwt = (Button)win.FindName("BtnToggleSeJwt");
        var btnClearSeJwt = (Button)win.FindName("BtnClearSeJwt");
        var txtSeJwtStatus = (TextBlock)win.FindName("TxtSeJwtStatus");

        var txtExcludedGroups = (TextBox)win.FindName("TxtExcludedGroups");
        var txtExcludedUsers = (TextBox)win.FindName("TxtExcludedUsers");
        var chkExcludeBroadcaster = (CheckBox)win.FindName("ChkExcludeBroadcaster");
        var chkRequireFollower = (CheckBox)win.FindName("ChkRequireFollower");
        var txtMinFollowDays = (TextBox)win.FindName("TxtMinFollowDays");
        var txtMinFollowMinutes = (TextBox)win.FindName("TxtMinFollowMinutes");
        var chkRequireSub = (CheckBox)win.FindName("ChkRequireSub");
        var chkRequireVip = (CheckBox)win.FindName("ChkRequireVip");
        var cmbRankSystemName = (ComboBox)win.FindName("CmbRankSystemName");
        var cmbRequiredRank = (ComboBox)win.FindName("CmbRequiredRank");

        Action<ComboBox, string, string> bindMultirankRanksCombo = delegate (ComboBox cmbRank, string sysName, string curRank)
        {
            cmbRank.Items.Clear();
            cmbRank.Items.Add(new ComboBoxItem { Content = "(Kein Mindestrang)", Tag = "" });
            string trimmedSys = (sysName ?? "").Trim();
            string trimmedRank = (curRank ?? "").Trim();
            bool hasSys = !string.IsNullOrEmpty(trimmedSys);
            cmbRank.IsEnabled = hasSys;
            cmbRank.Opacity = hasSys ? 1.0 : 0.45;
            int matchIdx = 0;
            if (hasSys)
            {
                List<MultirankEntry> ranks = LoadMultirankRanks(trimmedSys, trimmedRank);
                for (int ri = 0; ri < ranks.Count; ri++)
                {
                    MultirankEntry r = ranks[ri];
                    string label = r.Points >= 0
                        ? (r.Rank + " (" + r.Points.ToString(CultureInfo.InvariantCulture) + " Pkt.)")
                        : (r.Rank + " (manuell)");
                    cmbRank.Items.Add(new ComboBoxItem { Content = label, Tag = r.Rank });
                    if (!string.IsNullOrEmpty(trimmedRank) && string.Equals(r.Rank, trimmedRank, StringComparison.OrdinalIgnoreCase))
                        matchIdx = cmbRank.Items.Count - 1;
                }
            }
            cmbRank.SelectedIndex = matchIdx;
        };

        Action<ComboBox, ComboBox, string, string> bindMultirankPair = delegate (ComboBox cmbSys, ComboBox cmbRank, string curSys, string curRank)
        {
            cmbSys.Items.Clear();
            cmbSys.Items.Add(new ComboBoxItem { Content = "(Kein MultiRank-System)", Tag = "" });
            string trimmedSys = (curSys ?? "").Trim();
            List<string> systems = LoadMultirankSystems(trimmedSys);
            int sysMatchIdx = 0;
            for (int si = 0; si < systems.Count; si++)
            {
                cmbSys.Items.Add(new ComboBoxItem { Content = systems[si], Tag = systems[si] });
                if (!string.IsNullOrEmpty(trimmedSys) && string.Equals(systems[si], trimmedSys, StringComparison.OrdinalIgnoreCase))
                    sysMatchIdx = si + 1;
            }
            cmbSys.SelectedIndex = sysMatchIdx;
            string activeSys = GetSelectedComboTag(cmbSys, "");
            bindMultirankRanksCombo(cmbRank, activeSys, curRank);
        };

        bool suppressGlobalRankSysChange = false;
        cmbRankSystemName.SelectionChanged += delegate
        {
            if (suppressGlobalRankSysChange) return;
            string sys = GetSelectedComboTag(cmbRankSystemName, "");
            bindMultirankRanksCombo(cmbRequiredRank, sys, "");
        };

        // Tab 3 controls (Sprache & Texte)
        var cmbLang = (ComboBox)win.FindName("CmbLang");
        var btnLoadTemplate = (Button)win.FindName("BtnLoadTemplate");
        var btnResetTexts = (Button)win.FindName("BtnResetTexts");
        var listMsgs = (ListBox)win.FindName("ListMsgs");
        var lblEditKey = (TextBlock)win.FindName("LblEditKey");
        var txtMsgEditor = (TextBox)win.FindName("TxtMsgEditor");
        var wrapChips = (WrapPanel)win.FindName("WrapChips");
        var txtMsgPreview = (TextBlock)win.FindName("TxtMsgPreview");

        // Tab 4 controls (Update & Kanal)
        var bdChanStable = (Border)win.FindName("BdChanStable");
        var rbChanStable = (RadioButton)win.FindName("RbChanStable");
        var bdChanDev = (Border)win.FindName("BdChanDev");
        var rbChanDev = (RadioButton)win.FindName("RbChanDev");
        var chkAutoUpd = (CheckBox)win.FindName("ChkAutoUpd");
        var chkNotifyChat = (CheckBox)win.FindName("ChkNotifyChat");
        var txtTokenStatus = (TextBlock)win.FindName("TxtTokenStatus");
        var pwdGitHubToken = (PasswordBox)win.FindName("PwdGitHubToken");
        var btnSaveToken = (Button)win.FindName("BtnSaveToken");
        var btnClearToken = (Button)win.FindName("BtnClearToken");
        var bdUpdBanner = (Border)win.FindName("BdUpdBanner");
        var txtUpdBannerVer = (TextBlock)win.FindName("TxtUpdBannerVer");
        var txtUpdBannerRemote = (TextBlock)win.FindName("TxtUpdBannerRemote");
        var txtUpdBannerStatus = (TextBlock)win.FindName("TxtUpdBannerStatus");
        var btnCheckNow = (Button)win.FindName("BtnCheckNow");
        var btnDlUpdate = (Button)win.FindName("BtnDlUpdate");
        var btnRollback = (Button)win.FindName("BtnRollback");
        var btnOpenUpdDir = (Button)win.FindName("BtnOpenUpdDir");

        // Tab 5 controls (System & Status)
        var chkDebug = (CheckBox)win.FindName("ChkDebug");
        var btnOpenPluginDir = (Button)win.FindName("BtnOpenPluginDir");
        var btnOpenDataDir = (Button)win.FindName("BtnOpenDataDir");
        var btnOpenBackupsDir = (Button)win.FindName("BtnOpenBackupsDir");
        var btnMigrate = (Button)win.FindName("BtnMigrate");
        var ellLiveDot = (System.Windows.Shapes.Ellipse)win.FindName("EllLiveDot");
        var txtLiveBadge = (TextBlock)win.FindName("TxtLiveBadge");
        var txtLiveBox = (TextBlock)win.FindName("TxtLiveBox");
        var btnReloadSettings = (Button)win.FindName("BtnReloadSettings");
        var btnOpenGitHub = (Button)win.FindName("BtnOpenGitHub");

        // Tab 6 controls (Changelog)
        var btnLogDev = (Button)win.FindName("BtnLogDev");
        var btnLogStable = (Button)win.FindName("BtnLogStable");
        var btnLogRefresh = (Button)win.FindName("BtnLogRefresh");
        var btnLogOpenGitHub = (Button)win.FindName("BtnLogOpenGitHub");
        var txtChangelogMeta = (TextBlock)win.FindName("TxtChangelogMeta");
        var pnlChangelogList = (StackPanel)win.FindName("PnlChangelogList");

        bool isWindowClosed = false;
        Action onChangelogTabSelected = null;

        Action<string, SolidColorBrush> setStatus = delegate (string msg, SolidColorBrush dotColor)
        {
            txtStatus.Text = msg;
            if (ellStatusDot != null && dotColor != null)
                ellStatusDot.Fill = dotColor;
        };

        Action<int> selectTab = delegate (int idx)
        {
            for (int i = 0; i < tabPanels.Length; i++)
            {
                bool active = (i == idx);
                tabPanels[i].Visibility = active ? Visibility.Visible : Visibility.Collapsed;
                navBtns[i].Foreground = active ? brush(255, 255, 255) : brush(154, 154, 176);
                navBtns[i].Background = active ? brush(34, 29, 49) : Brushes.Transparent;
                navBtns[i].BorderBrush = active ? brush(145, 70, 255) : Brushes.Transparent;
                navBtns[i].FontWeight = active ? FontWeights.Bold : FontWeights.Medium;
            }
            if (idx == 5 && onChangelogTabSelected != null)
                onChangelogTabSelected();
        };
        for (int i = 0; i < navBtns.Length; i++)
        {
            int target = i;
            navBtns[i].Click += delegate { selectTab(target); };
        }
        selectTab(0);

        // Tab 1 Sub-Navigation (Allgemein / Vorlagen / Erweitert - Live-Variablen-Editor)
        var tab1SubBtns = new Button[]
        {
            (Button)win.FindName("Tab1SubBtn0"),
            (Button)win.FindName("Tab1SubBtn1"),
            (Button)win.FindName("Tab1SubBtn2"),
            (Button)win.FindName("Tab1SubBtn3")
        };
        var tab1SubPanels = new UIElement[]
        {
            (UIElement)win.FindName("Tab1SubPanel0"),
            (UIElement)win.FindName("Tab1SubPanel1"),
            (UIElement)win.FindName("Tab1SubPanel2"),
            (UIElement)win.FindName("Tab1SubPanel3")
        };
        ConvertContainerToMasonry(tab1SubPanels[0] as FrameworkElement, 340.0, 3, 14.0);
        ConvertContainerToMasonry(tab1SubPanels[1] as FrameworkElement, 340.0, 3, 14.0);
        ConvertContainerToMasonry(tab1SubPanels[2] as FrameworkElement, 340.0, 3, 14.0);

        var chkStreamDeckEnabled = (CheckBox)win.FindName("ChkStreamDeckEnabled");
        var txtStreamDeckButtonId = (TextBox)win.FindName("TxtStreamDeckButtonId");
        var txtStreamDeckIndicatorButtonId = (TextBox)win.FindName("TxtStreamDeckIndicatorButtonId");
        var chkStreamDeckInvertState = (CheckBox)win.FindName("ChkStreamDeckInvertState");
        var btnTestStreamDeckOn = (Button)win.FindName("BtnTestStreamDeckOn");
        var btnTestStreamDeckOff = (Button)win.FindName("BtnTestStreamDeckOff");
        var btnTestStreamDeckIndicator = (Button)win.FindName("BtnTestStreamDeckIndicator");

        var chkOnlineDeckEnabled = (CheckBox)win.FindName("ChkOnlineDeckEnabled");
        var txtOnlineDeckId = (TextBox)win.FindName("TxtOnlineDeckId");
        var txtOnlineDeckItemId = (TextBox)win.FindName("TxtOnlineDeckItemId");
        var txtOnlineDeckIndicatorItemId = (TextBox)win.FindName("TxtOnlineDeckIndicatorItemId");
        var chkOnlineDeckInvertState = (CheckBox)win.FindName("ChkOnlineDeckInvertState");
        var btnTestOnlineDeckOn = (Button)win.FindName("BtnTestOnlineDeckOn");
        var btnTestOnlineDeckOff = (Button)win.FindName("BtnTestOnlineDeckOff");
        var btnTestOnlineDeckIndicator = (Button)win.FindName("BtnTestOnlineDeckIndicator");

        var txtDeckIndicatorTitleFormat = (TextBox)win.FindName("TxtDeckIndicatorTitleFormat");
        var txtDeckIndicatorIdleTitle = (TextBox)win.FindName("TxtDeckIndicatorIdleTitle");

        var cmbVarCat = (ComboBox)win.FindName("CmbVarCat");
        var txtVarSearch = (TextBox)win.FindName("TxtVarSearch");
        var btnVarReload = (Button)win.FindName("BtnVarReload");
        var listPluginVars = (ListBox)win.FindName("ListPluginVars");
        var txtVarSelKey = (TextBlock)win.FindName("TxtVarSelKey");
        var txtVarSelDesc = (TextBlock)win.FindName("TxtVarSelDesc");
        var pnlVarEditInt = (StackPanel)win.FindName("PnlVarEditInt");
        var txtVarIntVal = (TextBox)win.FindName("TxtVarIntVal");
        var btnVarMinus10 = (Button)win.FindName("BtnVarMinus10");
        var btnVarMinus1 = (Button)win.FindName("BtnVarMinus1");
        var btnVarPlus1 = (Button)win.FindName("BtnVarPlus1");
        var btnVarPlus10 = (Button)win.FindName("BtnVarPlus10");
        var btnVarZero = (Button)win.FindName("BtnVarZero");
        var pnlVarEditBool = (StackPanel)win.FindName("PnlVarEditBool");
        var btnVarBoolTrue = (Button)win.FindName("BtnVarBoolTrue");
        var btnVarBoolFalse = (Button)win.FindName("BtnVarBoolFalse");
        var pnlVarEditStr = (StackPanel)win.FindName("PnlVarEditStr");
        var txtVarStrVal = (TextBox)win.FindName("TxtVarStrVal");
        var btnVarApply = (Button)win.FindName("BtnVarApply");
        var btnVarReset = (Button)win.FindName("BtnVarReset");
        var btnVarUnset = (Button)win.FindName("BtnVarUnset");
        var txtCustomVarKey = (TextBox)win.FindName("TxtCustomVarKey");
        var cmbCustomVarType = (ComboBox)win.FindName("CmbCustomVarType");
        var txtCustomVarVal = (TextBox)win.FindName("TxtCustomVarVal");
        var btnCustomVarApply = (Button)win.FindName("BtnCustomVarApply");

        cmbCustomVarType.Items.Add("string");
        cmbCustomVarType.Items.Add("int");
        cmbCustomVarType.Items.Add("long");
        cmbCustomVarType.Items.Add("bool");
        cmbCustomVarType.SelectedIndex = 0;

        PluginVarDescriptor[] allPluginVars = GetKnownPluginVariables();
        List<PluginVarDescriptor> filteredPluginVars = new List<PluginVarDescriptor>();
        bool pluginVarBoolDraft = false;
        bool suppressPluginVarCatChange = false;

        Func<byte, byte, byte, SolidColorBrush> tab1Brush = delegate (byte r, byte g, byte b)
        {
            return new SolidColorBrush(Color.FromRgb(r, g, b));
        };

        Action rebuildPluginVarCategories = delegate
        {
            suppressPluginVarCatChange = true;
            string prevCat = cmbVarCat.SelectedItem != null ? cmbVarCat.SelectedItem.ToString() : null;
            cmbVarCat.Items.Clear();
            cmbVarCat.Items.Add("Alle Kategorien");
            var seenCats = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < allPluginVars.Length; i++)
            {
                string c = allPluginVars[i].Category;
                if (!string.IsNullOrEmpty(c) && !seenCats.ContainsKey(c)) { seenCats[c] = true; cmbVarCat.Items.Add(c); }
            }
            int catIdx = 0;
            for (int i = 1; i < cmbVarCat.Items.Count; i++)
            {
                if (string.Equals(cmbVarCat.Items[i].ToString(), prevCat, StringComparison.OrdinalIgnoreCase))
                {
                    catIdx = i;
                    break;
                }
            }
            cmbVarCat.SelectedIndex = catIdx;
            suppressPluginVarCatChange = false;
        };
        rebuildPluginVarCategories();

        Action<bool> updatePluginVarBoolDraftUi = delegate (bool val)
        {
            pluginVarBoolDraft = val;
            btnVarBoolTrue.Opacity = val ? 1.0 : 0.45;
            btnVarBoolFalse.Opacity = val ? 0.45 : 1.0;
        };

        Action loadSelectedPluginVarIntoEditor = delegate
        {
            int idx = listPluginVars.SelectedIndex;
            if (idx < 0 || idx >= filteredPluginVars.Count) return;
            PluginVarDescriptor d = filteredPluginVars[idx];
            string curVal = ReadLivePluginVariable(d.Key, d.Type, d.Persisted);
            string persistTag = d.Persisted ? "" : "  [TEMP]";
            txtVarSelKey.Text = d.Key + "  [" + d.Type.ToUpperInvariant() + "]" + persistTag;
            txtVarSelDesc.Text = d.Description;
            bool isNum = d.Type == "int" || d.Type == "long";
            pnlVarEditInt.Visibility = isNum ? Visibility.Visible : Visibility.Collapsed;
            pnlVarEditBool.Visibility = d.Type == "bool" ? Visibility.Visible : Visibility.Collapsed;
            pnlVarEditStr.Visibility = (!isNum && d.Type != "bool") ? Visibility.Visible : Visibility.Collapsed;
            if (isNum) txtVarIntVal.Text = string.IsNullOrEmpty(curVal) ? "0" : curVal;
            else if (d.Type == "bool") updatePluginVarBoolDraftUi(string.Equals(curVal, "true", StringComparison.OrdinalIgnoreCase));
            else txtVarStrVal.Text = curVal;
        };

        Action<bool> refreshPluginVarsList = delegate (bool reloadDescriptors)
        {
            if (reloadDescriptors)
            {
                allPluginVars = GetKnownPluginVariables();
                rebuildPluginVarCategories();
            }
            string prevKey = (listPluginVars.SelectedIndex >= 0 && listPluginVars.SelectedIndex < filteredPluginVars.Count)
                ? filteredPluginVars[listPluginVars.SelectedIndex].Key : null;
            string allCatsLbl = UiText("var_all_cats", currentUiLang);
            string cat = cmbVarCat.SelectedItem != null ? cmbVarCat.SelectedItem.ToString() : allCatsLbl;
            string q = (txtVarSearch.Text ?? "").Trim().ToLowerInvariant();
            filteredPluginVars.Clear();
            listPluginVars.Items.Clear();
            int selIdx = -1;
            for (int i = 0; i < allPluginVars.Length; i++)
            {
                PluginVarDescriptor d = allPluginVars[i];
                if (cmbVarCat.SelectedIndex > 0 && cat != allCatsLbl && !string.Equals(d.Category, cat, StringComparison.OrdinalIgnoreCase)) continue;
                if (!string.IsNullOrEmpty(q) &&
                    d.Key.ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0 &&
                    d.Description.ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0) continue;
                filteredPluginVars.Add(d);
                string liveVal = ReadLivePluginVariable(d.Key, d.Type, d.Persisted);
                string shortVal = liveVal.Length > 28 ? (liveVal.Substring(0, 25) + "...") : liveVal;
                string tag = d.Type == "int" ? "[INT] " : (d.Type == "long" ? "[LONG]" : (d.Type == "bool" ? "[BOOL]" : "[STR] "));
                string tempTag = d.Persisted ? "" : "[TEMP] ";
                listPluginVars.Items.Add(tag + " " + tempTag + d.Key + "  =  " + (string.IsNullOrEmpty(shortVal) ? "\"\"" : shortVal));
                if (prevKey != null && string.Equals(prevKey, d.Key, StringComparison.OrdinalIgnoreCase))
                    selIdx = filteredPluginVars.Count - 1;
            }
            if (selIdx >= 0) listPluginVars.SelectedIndex = selIdx;
            else if (listPluginVars.Items.Count > 0) listPluginVars.SelectedIndex = 0;
            loadSelectedPluginVarIntoEditor();
        };

        // --- Tab 1 Submenü 1: Giveaway-Vorlagen (Templates) ---
        var listTemplates = (ListBox)win.FindName("ListTemplates");
        var btnTplAdd = (Button)win.FindName("BtnTplAdd");
        var btnTplDup = (Button)win.FindName("BtnTplDup");
        var btnTplDelete = (Button)win.FindName("BtnTplDelete");
        var btnTplSetDefault = (Button)win.FindName("BtnTplSetDefault");
        var btnTplStartNow = (Button)win.FindName("BtnTplStartNow");
        var txtTplEmptyHint = (TextBlock)win.FindName("TxtTplEmptyHint");
        var pnlTplEditor = (StackPanel)win.FindName("PnlTplEditor");
        var txtTplCmdPreview = (TextBlock)win.FindName("TxtTplCmdPreview");

        var txtTplKey = (TextBox)win.FindName("TxtTplKey");
        var txtTplPrize = (TextBox)win.FindName("TxtTplPrize");
        var txtTplDuration = (TextBox)win.FindName("TxtTplDuration");
        var cmbTplCurrency = (ComboBox)win.FindName("CmbTplCurrency");
        var cmbTplJoinCmd = (ComboBox)win.FindName("CmbTplJoinCmd");
        var cmbTplClaimCmd = (ComboBox)win.FindName("CmbTplClaimCmd");
        var txtTplCost = (TextBox)win.FindName("TxtTplCost");
        var txtTplMinTickets = (TextBox)win.FindName("TxtTplMinTickets");
        var txtTplMaxTickets = (TextBox)win.FindName("TxtTplMaxTickets");
        var chkTplAllowTopUp = (CheckBox)win.FindName("ChkTplAllowTopUp");
        var txtTplSubMult = (TextBox)win.FindName("TxtTplSubMult");
        var txtTplVipMult = (TextBox)win.FindName("TxtTplVipMult");
        var txtTplFolMult = (TextBox)win.FindName("TxtTplFolMult");
        var cmbTplMultMode = (ComboBox)win.FindName("CmbTplMultMode");
        var chkTplReqFollower = (CheckBox)win.FindName("ChkTplReqFollower");
        var txtTplMinFollowDays = (TextBox)win.FindName("TxtTplMinFollowDays");
        var txtTplMinFollowMin = (TextBox)win.FindName("TxtTplMinFollowMin");
        var chkTplReqSub = (CheckBox)win.FindName("ChkTplReqSub");
        var chkTplReqVip = (CheckBox)win.FindName("ChkTplReqVip");
        var cmbTplRankSystem = (ComboBox)win.FindName("CmbTplRankSystem");
        var cmbTplReqRank = (ComboBox)win.FindName("CmbTplReqRank");
        bool suppressTplRankSysChange = false;
        cmbTplRankSystem.SelectionChanged += delegate
        {
            if (suppressTplRankSysChange) return;
            string sys = GetSelectedComboTag(cmbTplRankSystem, "");
            bindMultirankRanksCombo(cmbTplReqRank, sys, "");
        };
        var chkTplReqClaim = (CheckBox)win.FindName("ChkTplReqClaim");
        var txtTplClaimTimeout = (TextBox)win.FindName("TxtTplClaimTimeout");
        var chkTplAutoDraw = (CheckBox)win.FindName("ChkTplAutoDraw");
        var chkTplAutoReroll = (CheckBox)win.FindName("ChkTplAutoReroll");
        var txtTplWinnerAction = (TextBox)win.FindName("TxtTplWinnerAction");
        var btnTplApply = (Button)win.FindName("BtnTplApply");

        cmbTplCurrency.Items.Add(new ComboBoxItem { Content = "(Globaler Standard)", Tag = "" });
        cmbTplCurrency.Items.Add(new ComboBoxItem { Content = "📦 User-Variable (uservar)", Tag = "uservar" });
        cmbTplCurrency.Items.Add(new ComboBoxItem { Content = "☁️ StreamElements (streamelements)", Tag = "streamelements" });
        cmbTplCurrency.Items.Add(new ComboBoxItem { Content = "🎁 Kostenlos / Ohne Währung (none)", Tag = "none" });

        cmbTplMultMode.Items.Add(new ComboBoxItem { Content = "highest — Höchster", Tag = "highest" });
        cmbTplMultMode.Items.Add(new ComboBoxItem { Content = "stack — Kombinieren", Tag = "stack" });

        bool suppressTplListEvent = false;
        bool suppressDefaultTplComboEvent = false;
        int selectedTplIndex = -1;

        Action<ComboBox, string, string, string[], string[]> bindTemplateCmdCombo = delegate (ComboBox cmb, string currentVal, string defaultVal, string[] fallbacks, string[] extraExcluded)
        {
            cmb.Items.Clear();
            cmb.Items.Add(new ComboBoxItem { Content = "(Globaler Standard)", Tag = "" });
            string normVal = string.IsNullOrWhiteSpace(currentVal) ? "" : NormalizeCommandToken(currentVal, defaultVal);
            List<string> available = LoadStreamerBotCommands(string.IsNullOrEmpty(normVal) ? defaultVal : normVal, defaultVal, fallbacks, extraExcluded);
            int matchIdx = 0;
            for (int ci = 0; ci < available.Count; ci++)
            {
                cmb.Items.Add(new ComboBoxItem { Content = available[ci], Tag = available[ci] });
                if (!string.IsNullOrEmpty(normVal) && string.Equals(available[ci], normVal, StringComparison.OrdinalIgnoreCase))
                    matchIdx = ci + 1;
            }
            cmb.SelectedIndex = matchIdx;
        };

        Action updateTplCmdPreview = delegate
        {
            string k = NormalizeTemplateKey(txtTplKey.Text);
            if (string.IsNullOrEmpty(k)) k = "<key>";
            bool isDef = !string.IsNullOrEmpty(working.DefaultTemplateKey)
                && string.Equals(working.DefaultTemplateKey, k, StringComparison.OrdinalIgnoreCase);
            txtTplCmdPreview.Text = isDef
                ? ("💬 Chat-Befehl: !giveaway start " + k + "   oder   !giveaway start  (⭐ Default-Giveaway)")
                : ("💬 Chat-Befehl: !giveaway start " + k);
        };

        Action updateTplFollowerFields = delegate
        {
            bool enabled = chkTplReqFollower.IsChecked == true;
            txtTplMinFollowDays.IsEnabled = enabled;
            txtTplMinFollowMin.IsEnabled = enabled;
            txtTplMinFollowDays.Opacity = enabled ? 1.0 : 0.45;
            txtTplMinFollowMin.Opacity = enabled ? 1.0 : 0.45;
        };

        Action refreshDefaultTemplateCombo = delegate
        {
            suppressDefaultTplComboEvent = true;
            cmbDefaultTemplate.Items.Clear();
            cmbDefaultTemplate.Items.Add(new ComboBoxItem { Content = "(Globale Standardwerte — kein Default-Template)", Tag = "" });
            int selIdx = 0;
            if (working.Templates != null)
            {
                for (int i = 0; i < working.Templates.Count; i++)
                {
                    GiveawayTemplate t = working.Templates[i];
                    if (t == null || string.IsNullOrEmpty(t.Key)) continue;
                    cmbDefaultTemplate.Items.Add(new ComboBoxItem
                    {
                        Content = "⭐ " + t.Key + " — " + (t.Prize ?? "Mystery Prize"),
                        Tag = t.Key
                    });
                    if (!string.IsNullOrEmpty(working.DefaultTemplateKey) &&
                        string.Equals(working.DefaultTemplateKey, t.Key, StringComparison.OrdinalIgnoreCase))
                    {
                        selIdx = cmbDefaultTemplate.Items.Count - 1;
                    }
                }
            }
            cmbDefaultTemplate.SelectedIndex = selIdx;
            suppressDefaultTplComboEvent = false;
        };

        Action<int> loadTemplateIntoEditor = delegate (int idx)
        {
            selectedTplIndex = idx;
            bool hasSelection = (working.Templates != null && idx >= 0 && idx < working.Templates.Count);
            txtTplEmptyHint.Visibility = hasSelection ? Visibility.Collapsed : Visibility.Visible;
            pnlTplEditor.Visibility = hasSelection ? Visibility.Visible : Visibility.Collapsed;
            btnTplDup.IsEnabled = hasSelection;
            btnTplDelete.IsEnabled = hasSelection;
            btnTplSetDefault.IsEnabled = hasSelection;
            btnTplStartNow.IsEnabled = hasSelection;

            if (!hasSelection) return;

            GiveawayTemplate t = working.Templates[idx];
            txtTplKey.Text = t.Key ?? "";
            txtTplPrize.Text = t.Prize ?? "Mystery Prize";
            txtTplDuration.Text = t.DurationMin.ToString(CultureInfo.InvariantCulture);
            SelectComboByTag(cmbTplCurrency, t.CurrencySystem ?? "");
            bindTemplateCmdCombo(cmbTplJoinCmd, t.JoinCommand, "!join", new string[] { "!join", "!enter" }, new string[] { "!claim" });
            bindTemplateCmdCombo(cmbTplClaimCmd, t.ClaimCommand, "!claim", new string[] { "!claim" }, new string[] { "!join", "!enter" });
            txtTplCost.Text = t.TicketCost.ToString(CultureInfo.InvariantCulture);
            txtTplMinTickets.Text = t.MinTicketsPerUser.ToString(CultureInfo.InvariantCulture);
            txtTplMaxTickets.Text = t.MaxTicketsPerUser.ToString(CultureInfo.InvariantCulture);
            chkTplAllowTopUp.IsChecked = t.AllowTopUp;
            txtTplSubMult.Text = t.SubMultiplier.ToString("0.##", CultureInfo.InvariantCulture);
            txtTplVipMult.Text = t.VipMultiplier.ToString("0.##", CultureInfo.InvariantCulture);
            txtTplFolMult.Text = t.FollowerMultiplier.ToString("0.##", CultureInfo.InvariantCulture);
            SelectComboByTag(cmbTplMultMode, NormalizeMultiplierMode(t.MultiplierMode));
            chkTplReqFollower.IsChecked = t.RequireFollower;
            txtTplMinFollowDays.Text = t.MinFollowDays.ToString(CultureInfo.InvariantCulture);
            txtTplMinFollowMin.Text = t.MinFollowMinutes.ToString(CultureInfo.InvariantCulture);
            updateTplFollowerFields();
            chkTplReqSub.IsChecked = t.RequireSubscriber;
            chkTplReqVip.IsChecked = t.RequireVip;
            suppressTplRankSysChange = true;
            bindMultirankPair(cmbTplRankSystem, cmbTplReqRank, t.RankSystemName ?? "", t.RequiredRank ?? "");
            suppressTplRankSysChange = false;
            chkTplReqClaim.IsChecked = t.RequireClaim;
            txtTplClaimTimeout.Text = t.ClaimTimeoutSec.ToString(CultureInfo.InvariantCulture);
            chkTplAutoDraw.IsChecked = t.AutoDrawOnClose;
            chkTplAutoReroll.IsChecked = t.AutoRerollOnClaimTimeout;
            txtTplWinnerAction.Text = t.WinnerActionName ?? "";

            bool isDef = !string.IsNullOrEmpty(working.DefaultTemplateKey)
                && string.Equals(working.DefaultTemplateKey, t.Key, StringComparison.OrdinalIgnoreCase);
            btnTplSetDefault.Content = isDef ? "✖ Default entfernen" : "⭐ Als Default";
            updateTplCmdPreview();
        };

        Action<int> refreshTemplatesList = delegate (int selectIndex)
        {
            suppressTplListEvent = true;
            listTemplates.Items.Clear();
            if (working.Templates == null)
                working.Templates = new List<GiveawayTemplate>();

            for (int i = 0; i < working.Templates.Count; i++)
            {
                GiveawayTemplate t = working.Templates[i];
                if (t == null) continue;
                bool isDef = !string.IsNullOrEmpty(working.DefaultTemplateKey)
                    && string.Equals(working.DefaultTemplateKey, t.Key, StringComparison.OrdinalIgnoreCase);
                string star = isDef ? "⭐ " : "   ";
                string costStr = (t.CurrencySystem == "none" || t.TicketCost <= 0) ? "Free" : t.TicketCost.ToString(CultureInfo.InvariantCulture);
                string durStr = t.DurationMin > 0 ? (t.DurationMin.ToString(CultureInfo.InvariantCulture) + "m") : "∞";
                listTemplates.Items.Add(star + t.Key + "  —  " + (t.Prize ?? "") + " (" + costStr + " / " + durStr + ")");
            }

            int clampedIdx = (working.Templates.Count == 0)
                ? -1
                : Math.Max(0, Math.Min(selectIndex < 0 ? 0 : selectIndex, working.Templates.Count - 1));
            listTemplates.SelectedIndex = clampedIdx;
            suppressTplListEvent = false;
            refreshDefaultTemplateCombo();
            loadTemplateIntoEditor(clampedIdx);
        };

        Func<bool, bool> applyEditorToSelectedTemplate = delegate (bool showErrors)
        {
            if (working.Templates == null || selectedTplIndex < 0 || selectedTplIndex >= working.Templates.Count)
                return true;

            string newKey = NormalizeTemplateKey(txtTplKey.Text);
            if (string.IsNullOrEmpty(newKey))
            {
                if (showErrors) MessageBox.Show(win, "Ungültiger Vorlagen-Key. Erlaubt sind Buchstaben, Ziffern, '-' und '_' (1–32 Zeichen, z. B. steamkey).", "Eingabefehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            for (int i = 0; i < working.Templates.Count; i++)
            {
                if (i != selectedTplIndex && string.Equals(working.Templates[i].Key, newKey, StringComparison.OrdinalIgnoreCase))
                {
                    if (showErrors) MessageBox.Show(win, "Eine Vorlage mit dem Key '" + newKey + "' existiert bereits.", "Doppelter Key", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
            }
            if (!int.TryParse(txtTplDuration.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int tDur) || tDur < 0 || tDur > 1440)
            {
                if (showErrors) MessageBox.Show(win, "Ungültige Vorlagen-Dauer (0 bis 1440 Minuten).", "Eingabefehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (!int.TryParse(txtTplCost.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int tCost) || tCost < 0 || tCost > 10000000)
            {
                if (showErrors) MessageBox.Show(win, "Ungültiger Vorlagen-Ticket-Preis (0 bis 10000000).", "Eingabefehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (!int.TryParse(txtTplMinTickets.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int tMin) || tMin < 1 || tMin > 1000 ||
                !int.TryParse(txtTplMaxTickets.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int tMax) || tMax < tMin || tMax > 10000)
            {
                if (showErrors) MessageBox.Show(win, "Ungültige Min./Max. Tickets in der Vorlage.", "Eingabefehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (!TryParseInvariantDouble(txtTplSubMult.Text, out double tSub) || tSub < 1.0 || tSub > 100.0 ||
                !TryParseInvariantDouble(txtTplVipMult.Text, out double tVip) || tVip < 1.0 || tVip > 100.0 ||
                !TryParseInvariantDouble(txtTplFolMult.Text, out double tFol) || tFol < 1.0 || tFol > 100.0)
            {
                if (showErrors) MessageBox.Show(win, "Ungültiger Multiplikator in der Vorlage (1.0 bis 100.0).", "Eingabefehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (!int.TryParse(txtTplMinFollowDays.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int tFolDays) || tFolDays < 0 || tFolDays > 10000 ||
                !int.TryParse(txtTplMinFollowMin.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int tFolMin) || tFolMin < 0 || tFolMin > 10000000)
            {
                if (showErrors) MessageBox.Show(win, "Ungültige Follow-Mindestdauer in der Vorlage.", "Eingabefehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (!int.TryParse(txtTplClaimTimeout.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int tClaimSec) || tClaimSec < 10 || tClaimSec > 600)
            {
                if (showErrors) MessageBox.Show(win, "Ungültiges Claim-Timeout in der Vorlage (10 bis 600 Sekunden).", "Eingabefehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            GiveawayTemplate target = working.Templates[selectedTplIndex];
            string oldKey = target.Key ?? "";
            bool wasDefault = !string.IsNullOrEmpty(working.DefaultTemplateKey) &&
                string.Equals(working.DefaultTemplateKey, oldKey, StringComparison.OrdinalIgnoreCase);

            target.Key = newKey;
            target.Prize = SanitizePrize(txtTplPrize.Text);
            target.DurationMin = tDur;
            target.CurrencySystem = GetSelectedComboTag(cmbTplCurrency, "");
            target.JoinCommand = GetSelectedComboTag(cmbTplJoinCmd, "");
            target.ClaimCommand = GetSelectedComboTag(cmbTplClaimCmd, "");
            target.TicketCost = target.CurrencySystem == "none" ? 0 : tCost;
            target.MinTicketsPerUser = tMin;
            target.MaxTicketsPerUser = tMax;
            target.AllowTopUp = chkTplAllowTopUp.IsChecked == true;
            target.SubMultiplier = tSub;
            target.VipMultiplier = tVip;
            target.FollowerMultiplier = tFol;
            target.MultiplierMode = GetSelectedComboTag(cmbTplMultMode, "highest");
            target.RequireFollower = chkTplReqFollower.IsChecked == true;
            target.MinFollowDays = tFolDays;
            target.MinFollowMinutes = tFolMin;
            target.RequireSubscriber = chkTplReqSub.IsChecked == true;
            target.RequireVip = chkTplReqVip.IsChecked == true;
            target.RankSystemName = GetSelectedComboTag(cmbTplRankSystem, "");
            target.RequiredRank = string.IsNullOrEmpty(target.RankSystemName) ? "" : GetSelectedComboTag(cmbTplReqRank, "");
            target.RequireClaim = chkTplReqClaim.IsChecked == true;
            target.ClaimTimeoutSec = tClaimSec;
            target.AutoDrawOnClose = chkTplAutoDraw.IsChecked == true;
            target.AutoRerollOnClaimTimeout = chkTplAutoReroll.IsChecked == true;
            target.WinnerActionName = StripControlChars(txtTplWinnerAction.Text ?? "").Trim();

            if (wasDefault)
                working.DefaultTemplateKey = newKey;

            return true;
        };

        chkTplReqFollower.Checked += delegate { updateTplFollowerFields(); };
        chkTplReqFollower.Unchecked += delegate { updateTplFollowerFields(); };
        txtTplKey.TextChanged += delegate { updateTplCmdPreview(); };

        cmbDefaultTemplate.SelectionChanged += delegate
        {
            if (suppressDefaultTplComboEvent) return;
            working.DefaultTemplateKey = GetSelectedComboTag(cmbDefaultTemplate, "");
            refreshTemplatesList(selectedTplIndex);
            setStatus(string.IsNullOrEmpty(working.DefaultTemplateKey)
                ? "Default-Giveaway auf globale Standardwerte gesetzt (zum Übernehmen speichern)."
                : ("⭐ Default-Giveaway gesetzt: " + working.DefaultTemplateKey + " (zum Übernehmen speichern)."), brush(245, 158, 11));
        };

        listTemplates.SelectionChanged += delegate
        {
            if (suppressTplListEvent) return;
            int nextIdx = listTemplates.SelectedIndex;
            if (nextIdx == selectedTplIndex) return;
            if (selectedTplIndex >= 0 && selectedTplIndex < working.Templates.Count)
            {
                applyEditorToSelectedTemplate(false);
            }
            loadTemplateIntoEditor(nextIdx);
        };

        btnTplAdd.Click += delegate
        {
            if (selectedTplIndex >= 0 && selectedTplIndex < working.Templates.Count)
                applyEditorToSelectedTemplate(false);

            int num = 1;
            string candidate = "vorlage1";
            while (FindTemplateByKey(working, candidate) != null)
            {
                num++;
                candidate = "vorlage" + num.ToString(CultureInfo.InvariantCulture);
            }
            GiveawayTemplate created = GiveawayTemplate.FromSettings(working, candidate);
            working.Templates.Add(created);
            refreshTemplatesList(working.Templates.Count - 1);
            txtTplKey.Focus();
            txtTplKey.SelectAll();
            setStatus("➕ Neue Vorlage '" + candidate + "' angelegt — bearbeiten und 'Speichern' klicken.", brush(34, 197, 94));
        };

        btnTplDup.Click += delegate
        {
            if (selectedTplIndex < 0 || selectedTplIndex >= working.Templates.Count) return;
            if (!applyEditorToSelectedTemplate(true)) return;
            GiveawayTemplate src = working.Templates[selectedTplIndex];
            string baseKey = src.Key;
            int num = 2;
            string candidate = NormalizeTemplateKey(baseKey + "-" + num.ToString(CultureInfo.InvariantCulture));
            while (string.IsNullOrEmpty(candidate) || FindTemplateByKey(working, candidate) != null)
            {
                num++;
                candidate = NormalizeTemplateKey("vorlage" + num.ToString(CultureInfo.InvariantCulture));
            }
            GiveawayTemplate copy = src.Clone();
            copy.Key = candidate;
            working.Templates.Add(copy);
            refreshTemplatesList(working.Templates.Count - 1);
            setStatus("📋 Vorlage dupliziert als '" + candidate + "'.", brush(34, 197, 94));
        };

        btnTplDelete.Click += delegate
        {
            if (selectedTplIndex < 0 || selectedTplIndex >= working.Templates.Count) return;
            GiveawayTemplate t = working.Templates[selectedTplIndex];
            if (MessageBox.Show(win, "Vorlage '" + t.Key + "' wirklich löschen?", "Vorlage löschen", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            bool wasDef = !string.IsNullOrEmpty(working.DefaultTemplateKey) &&
                string.Equals(working.DefaultTemplateKey, t.Key, StringComparison.OrdinalIgnoreCase);
            working.Templates.RemoveAt(selectedTplIndex);
            if (wasDef) working.DefaultTemplateKey = "";
            refreshTemplatesList(Math.Min(selectedTplIndex, working.Templates.Count - 1));
            setStatus("🗑️ Vorlage '" + t.Key + "' entfernt (zum Übernehmen speichern).", brush(245, 158, 11));
        };

        btnTplSetDefault.Click += delegate
        {
            if (selectedTplIndex < 0 || selectedTplIndex >= working.Templates.Count) return;
            if (!applyEditorToSelectedTemplate(true)) return;
            GiveawayTemplate t = working.Templates[selectedTplIndex];
            bool isDef = !string.IsNullOrEmpty(working.DefaultTemplateKey) &&
                string.Equals(working.DefaultTemplateKey, t.Key, StringComparison.OrdinalIgnoreCase);
            working.DefaultTemplateKey = isDef ? "" : t.Key;
            refreshTemplatesList(selectedTplIndex);
            setStatus(string.IsNullOrEmpty(working.DefaultTemplateKey)
                ? "Default-Giveaway entfernt (!giveaway start nutzt globale Standardwerte)."
                : ("⭐ '" + t.Key + "' als Default-Giveaway gesetzt (!giveaway start)."), brush(34, 197, 94));
        };

        btnTplApply.Click += delegate
        {
            if (!applyEditorToSelectedTemplate(true)) return;
            int keepIdx = selectedTplIndex;
            refreshTemplatesList(keepIdx);
            setStatus("✅ Vorlage '" + working.Templates[keepIdx].Key + "' übernommen — zum dauerhaften Speichern unten '💾 Speichern' klicken.", brush(34, 197, 94));
        };

        btnTplStartNow.Click += delegate
        {
            if (selectedTplIndex < 0 || selectedTplIndex >= working.Templates.Count) return;
            if (!applyEditorToSelectedTemplate(true)) return;
            GiveawayTemplate tplToStart = working.Templates[selectedTplIndex].Clone();
            PluginSettings snapSettings = working.Clone();
            string runLang = NormalizeLanguage(snapSettings.Language);
            btnTplStartNow.IsEnabled = false;
            setStatus("▶ Starte Vorlage '" + tplToStart.Key + "'...", brush(245, 158, 11));
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    OpenGiveawayFromTemplate(runLang, snapSettings, tplToStart, null, null, null);
                }
                catch (Exception ex)
                {
                    CPH.LogError($"{LogTag} Error starting template '{SanitizeLogText(tplToStart.Key)}' from GUI: {SanitizeLogText(ex.Message)}");
                }
                if (isWindowClosed) return;
                try
                {
                    win.Dispatcher.Invoke(new Action(delegate
                    {
                        btnTplStartNow.IsEnabled = (selectedTplIndex >= 0 && selectedTplIndex < working.Templates.Count);
                        setStatus("▶ Vorlage '" + tplToStart.Key + "' gestartet!", brush(34, 197, 94));
                    }));
                }
                catch { }
            });
        };

        Action<int> selectTab1Sub = delegate (int idx)
        {
            for (int i = 0; i < tab1SubPanels.Length; i++)
            {
                bool active = (i == idx);
                tab1SubPanels[i].Visibility = active ? Visibility.Visible : Visibility.Collapsed;
                tab1SubBtns[i].Background = active ? tab1Brush(46, 34, 72) : tab1Brush(42, 42, 56);
                tab1SubBtns[i].BorderBrush = active ? tab1Brush(145, 70, 255) : tab1Brush(66, 66, 86);
                tab1SubBtns[i].Foreground = active ? tab1Brush(215, 194, 255) : tab1Brush(220, 220, 235);
            }
            if (idx == 1) refreshTemplatesList(selectedTplIndex);
            if (idx == 2) refreshPluginVarsList(true);
        };
        tab1SubBtns[0].Click += delegate { selectTab1Sub(0); };
        tab1SubBtns[1].Click += delegate { selectTab1Sub(1); };
        tab1SubBtns[2].Click += delegate { selectTab1Sub(2); };
        tab1SubBtns[3].Click += delegate { selectTab1Sub(3); };

        btnTestStreamDeckOn.Click += delegate
        {
            string btnId = (txtStreamDeckButtonId.Text ?? "").Trim();
            if (string.IsNullOrEmpty(btnId)) { txtStatus.Text = "Bitte zuerst eine Stream Deck Button-ID eingeben."; return; }
            bool inv = chkStreamDeckInvertState.IsChecked == true;
            SyncDeckOverlayButtonsWithConfig(true, true, btnId, inv, false, "", "", false);
            txtStatus.Text = "Stream Deck Test gesendet: Overlay AN (State " + (inv ? "0" : "1") + ").";
        };
        btnTestStreamDeckOff.Click += delegate
        {
            string btnId = (txtStreamDeckButtonId.Text ?? "").Trim();
            if (string.IsNullOrEmpty(btnId)) { txtStatus.Text = "Bitte zuerst eine Stream Deck Button-ID eingeben."; return; }
            bool inv = chkStreamDeckInvertState.IsChecked == true;
            SyncDeckOverlayButtonsWithConfig(false, true, btnId, inv, false, "", "", false);
            txtStatus.Text = "Stream Deck Test gesendet: Overlay AUS (State " + (inv ? "1" : "0") + ").";
        };
        btnTestStreamDeckIndicator.Click += delegate
        {
            string btnId = (txtStreamDeckIndicatorButtonId.Text ?? "").Trim();
            if (string.IsNullOrEmpty(btnId)) { txtStatus.Text = "Bitte zuerst eine Stream Deck Indicator Button-ID eingeben."; return; }
            bool inv = chkStreamDeckInvertState.IsChecked == true;
            var demoState = new GiveawayState { Status = "OPEN", Prize = "Test-Giveaway", Participants = new List<GiveawayParticipant> { new GiveawayParticipant { DisplayName = "Link", Tickets = 3 }, new GiveawayParticipant { DisplayName = "Zelda", Tickets = 5 } } };
            SyncDeckIndicatorButtonsWithConfig(demoState, true, btnId, inv, false, "", "", false, txtDeckIndicatorTitleFormat.Text, txtDeckIndicatorIdleTitle.Text);
            txtStatus.Text = "Stream Deck Indicator Test gesendet (2 Teilnehmer, 8 Tickets).";
        };

        btnTestOnlineDeckOn.Click += delegate
        {
            string dId = (txtOnlineDeckId.Text ?? "").Trim();
            string iId = (txtOnlineDeckItemId.Text ?? "").Trim();
            if (string.IsNullOrEmpty(dId) || string.IsNullOrEmpty(iId)) { txtStatus.Text = "Bitte Online Deck ID und Overlay Item-ID eingeben."; return; }
            bool inv = chkOnlineDeckInvertState.IsChecked == true;
            SyncDeckOverlayButtonsWithConfig(true, false, "", false, true, dId, iId, inv);
            txtStatus.Text = "Online Deck Test gesendet: Overlay AN (State " + (inv ? "0" : "1") + ").";
        };
        btnTestOnlineDeckOff.Click += delegate
        {
            string dId = (txtOnlineDeckId.Text ?? "").Trim();
            string iId = (txtOnlineDeckItemId.Text ?? "").Trim();
            if (string.IsNullOrEmpty(dId) || string.IsNullOrEmpty(iId)) { txtStatus.Text = "Bitte Online Deck ID und Overlay Item-ID eingeben."; return; }
            bool inv = chkOnlineDeckInvertState.IsChecked == true;
            SyncDeckOverlayButtonsWithConfig(false, false, "", false, true, dId, iId, inv);
            txtStatus.Text = "Online Deck Test gesendet: Overlay AUS (State " + (inv ? "1" : "0") + ").";
        };
        btnTestOnlineDeckIndicator.Click += delegate
        {
            string dId = (txtOnlineDeckId.Text ?? "").Trim();
            string iId = (txtOnlineDeckIndicatorItemId.Text ?? "").Trim();
            if (string.IsNullOrEmpty(dId) || string.IsNullOrEmpty(iId)) { txtStatus.Text = "Bitte Online Deck ID und Indicator Item-ID eingeben."; return; }
            bool inv = chkOnlineDeckInvertState.IsChecked == true;
            var demoState = new GiveawayState { Status = "OPEN", Prize = "Test-Giveaway", Participants = new List<GiveawayParticipant> { new GiveawayParticipant { DisplayName = "Link", Tickets = 3 }, new GiveawayParticipant { DisplayName = "Zelda", Tickets = 5 } } };
            SyncDeckIndicatorButtonsWithConfig(demoState, false, "", false, true, dId, iId, inv, txtDeckIndicatorTitleFormat.Text, txtDeckIndicatorIdleTitle.Text);
            txtStatus.Text = "Online Deck Indicator Test gesendet (2 Teilnehmer, 8 Tickets).";
        };
        selectTab1Sub(0);

        cmbVarCat.SelectionChanged += delegate { if (!suppressPluginVarCatChange) refreshPluginVarsList(false); };
        txtVarSearch.TextChanged += delegate { refreshPluginVarsList(false); };
        btnVarReload.Click += delegate { refreshPluginVarsList(true); setStatus("🔄 Alle Live-Variablen frisch aus Streamer.bot geladen.", brush(34, 197, 94)); };
        listPluginVars.SelectionChanged += delegate { loadSelectedPluginVarIntoEditor(); };

        Action<long> stepPluginVarNum = delegate (long delta)
        {
            long cur;
            long.TryParse((txtVarIntVal.Text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out cur);
            txtVarIntVal.Text = (cur + delta).ToString(CultureInfo.InvariantCulture);
        };
        btnVarMinus10.Click += delegate { stepPluginVarNum(-10); };
        btnVarMinus1.Click += delegate { stepPluginVarNum(-1); };
        btnVarPlus1.Click += delegate { stepPluginVarNum(1); };
        btnVarPlus10.Click += delegate { stepPluginVarNum(10); };
        btnVarZero.Click += delegate { txtVarIntVal.Text = "0"; };
        btnVarBoolTrue.Click += delegate { updatePluginVarBoolDraftUi(true); };
        btnVarBoolFalse.Click += delegate { updatePluginVarBoolDraftUi(false); };

        btnVarApply.Click += delegate
        {
            int idx = listPluginVars.SelectedIndex;
            if (idx < 0 || idx >= filteredPluginVars.Count) return;
            PluginVarDescriptor d = filteredPluginVars[idx];
            bool isNum = d.Type == "int" || d.Type == "long";
            string raw = isNum ? txtVarIntVal.Text : (d.Type == "bool" ? (pluginVarBoolDraft ? "true" : "false") : txtVarStrVal.Text);
            string err;
            if (WriteLivePluginVariable(d.Key, d.Type, raw, d.Persisted, out err))
            {
                refreshPluginVarsList(false);
                setStatus("✅ Live gesetzt: " + d.Key + " = " + raw, brush(34, 197, 94));
            }
            else
            {
                setStatus("⚠️ Fehler: " + err, brush(245, 158, 11));
            }
        };
        btnVarReset.Click += delegate
        {
            int idx = listPluginVars.SelectedIndex;
            if (idx < 0 || idx >= filteredPluginVars.Count) return;
            PluginVarDescriptor d = filteredPluginVars[idx];
            string err;
            if (WriteLivePluginVariable(d.Key, d.Type, d.DefaultValue, d.Persisted, out err))
            {
                refreshPluginVarsList(false);
                setStatus("↺ Auf Standard zurückgesetzt: " + d.Key + " = " + d.DefaultValue, brush(34, 197, 94));
            }
        };
        btnVarUnset.Click += delegate
        {
            int idx = listPluginVars.SelectedIndex;
            if (idx < 0 || idx >= filteredPluginVars.Count) return;
            PluginVarDescriptor d = filteredPluginVars[idx];
            try
            {
                CPH.UnsetGlobalVar(d.Key, d.Persisted);
                refreshPluginVarsList(false);
                setStatus("🗑️ Variable gelöscht (Unset): " + d.Key, brush(245, 158, 11));
            }
            catch (Exception ex) { setStatus("⚠️ Unset fehlgeschlagen: " + SanitizeLogText(ex.Message), brush(239, 68, 68)); }
        };
        btnCustomVarApply.Click += delegate
        {
            string k = (txtCustomVarKey.Text ?? "").Trim();
            string t = cmbCustomVarType.SelectedItem != null ? cmbCustomVarType.SelectedItem.ToString() : "string";
            string v = txtCustomVarVal.Text ?? "";
            string err;
            if (WriteLivePluginVariable(k, t, v, true, out err))
            {
                refreshPluginVarsList(true);
                setStatus("✅ Freie Variable live gesetzt: " + k + " (" + t + ") = " + v, brush(34, 197, 94));
            }
            else
            {
                setStatus("⚠️ " + err, brush(245, 158, 11));
            }
        };

        Action<string> applyChanBadge = delegate (string ch)
        {
            bool isDev = string.Equals(ch, "dev", StringComparison.OrdinalIgnoreCase);
            txtVerBadge.Text = "v" + ScriptVersion;
            txtChanBadge.Text = UiText(isDev ? "hdr_chan_dev" : "hdr_chan_stable", currentUiLang);
            win.Title = UiText("hdr_title", currentUiLang) + $" — v{ScriptVersion} ({(isDev ? "DEV" : "STABLE")})";
            txtChanBadge.Foreground = isDev ? brush(251, 191, 36) : brush(74, 222, 128);
            bdChanBadge.Background = isDev ? brush(58, 43, 18) : brush(20, 50, 34);
            bdChanBadge.BorderBrush = isDev ? brush(180, 116, 9) : brush(34, 197, 94);
        };
        applyChanBadge(working.UpdateChannel);
        setStatus(UiTextFmt("status_ready", currentUiLang, FormatChatSafePath(GetSettingsFilePath(), false)), brush(34, 197, 94));

        Action<Border, bool> styleRadioCard = delegate (Border bd, bool selected)
        {
            if (bd == null) return;
            bd.BorderBrush = selected ? brush(145, 70, 255) : brush(56, 56, 74);
            bd.Background = selected ? brush(36, 30, 52) : brush(27, 27, 35);
        };

        Action updateCurrencyCards = delegate
        {
            bool isSe = rbCurrSe.IsChecked == true;
            bool isNone = rbCurrNone.IsChecked == true;
            bool isUserVar = !isSe && !isNone;
            styleRadioCard(bdCurrUserVar, isUserVar);
            styleRadioCard(bdCurrSe, isSe);
            styleRadioCard(bdCurrNone, isNone);

            txtCurrencyVarName.IsEnabled = isUserVar;
            txtCurrencyLabel.IsEnabled = !isNone;
            chkRefundOnCancel.IsEnabled = !isNone;
            txtSeChannelId.IsEnabled = isSe;
            pwdSeJwt.IsEnabled = isSe;
            txtSeJwtPlain.IsEnabled = isSe;
            btnToggleSeJwt.IsEnabled = isSe;
            btnClearSeJwt.IsEnabled = isSe;
        };

        Action updateFollowerFields = delegate
        {
            bool reqFol = chkRequireFollower.IsChecked == true;
            txtMinFollowDays.IsEnabled = reqFol;
            txtMinFollowMinutes.IsEnabled = reqFol;
        };

        Action updateChannelCards = delegate
        {
            bool isDev = rbChanDev.IsChecked == true;
            styleRadioCard(bdChanStable, !isDev);
            styleRadioCard(bdChanDev, isDev);
        };

        Action<string> styleUpdateBanner = delegate (string state)
        {
            if (state == "ok")
            {
                bdUpdBanner.Background = brush(20, 43, 32);
                bdUpdBanner.BorderBrush = brush(34, 197, 94);
                txtUpdBannerVer.Foreground = brush(74, 222, 128);
                txtUpdBannerRemote.Foreground = brush(134, 239, 172);
                txtUpdBannerStatus.Foreground = brush(208, 245, 224);
            }
            else if (state == "outdated")
            {
                bdUpdBanner.Background = brush(46, 22, 27);
                bdUpdBanner.BorderBrush = brush(239, 68, 68);
                txtUpdBannerVer.Foreground = brush(248, 113, 113);
                txtUpdBannerRemote.Foreground = brush(252, 165, 165);
                txtUpdBannerStatus.Foreground = brush(254, 202, 202);
            }
            else
            {
                bdUpdBanner.Background = brush(46, 36, 20);
                bdUpdBanner.BorderBrush = brush(245, 158, 11);
                txtUpdBannerVer.Foreground = brush(252, 211, 77);
                txtUpdBannerRemote.Foreground = brush(252, 211, 77);
                txtUpdBannerStatus.Foreground = brush(253, 230, 138);
            }
        };

        int updateCheckSeq = 0;
        bool suppressChannelCheck = false;

        Action<string, bool> runAsyncUpdateCheck = delegate (string selChan, bool showFooterStatus)
        {
            string normChan = string.Equals(selChan, "dev", StringComparison.OrdinalIgnoreCase) ? "dev" : "stable";
            int mySeq = ++updateCheckSeq;

            styleUpdateBanner("unknown");
            txtUpdBannerVer.Text = "v" + ScriptVersion + " (" + normChan.ToUpperInvariant() + ")";
            txtUpdBannerRemote.Text = "Remote-Version: wird geprüft...";
            txtUpdBannerStatus.Text = "Automatischer Abgleich mit GitHub läuft...";
            btnCheckNow.IsEnabled = false;
            if (showFooterStatus)
                setStatus("Prüfe GitHub auf Updates...", brush(56, 189, 248));

            ThreadPool.QueueUserWorkItem(delegate
            {
                UpdateCheckResult res;
                try
                {
                    res = QueryUpdateInfo(normChan);
                }
                catch (Exception ex)
                {
                    res = new UpdateCheckResult
                    {
                        Success = false,
                        Channel = normChan,
                        ErrorMessage = SanitizeLogText(ex.Message)
                    };
                }

                if (isWindowClosed) return;
                try
                {
                    win.Dispatcher.Invoke(new Action(delegate
                    {
                        if (isWindowClosed || mySeq != updateCheckSeq) return;
                        btnCheckNow.IsEnabled = true;
                        txtUpdBannerVer.Text = "v" + ScriptVersion + " (" + normChan.ToUpperInvariant() + ")";

                        if (res == null || !res.Success)
                        {
                            string errMsg = SanitizeLogText(res != null && !string.IsNullOrWhiteSpace(res.ErrorMessage) ? res.ErrorMessage : "Netzwerk-/GitHub-Fehler");
                            styleUpdateBanner("unknown");
                            txtUpdBannerRemote.Text = "Remote-Version: unbekannt";
                            txtUpdBannerStatus.Text = "Status unbekannt (" + errMsg + ")";
                            if (showFooterStatus)
                                setStatus("Update-Prüfung fehlgeschlagen.", brush(245, 158, 11));
                            return;
                        }

                        string remoteRaw = (res.DisplayVersion ?? res.LatestVersion ?? "").Trim();
                        string remoteFmt = string.IsNullOrEmpty(remoteRaw)
                            ? "unbekannt"
                            : (remoteRaw.StartsWith("v", StringComparison.OrdinalIgnoreCase) || remoteRaw.StartsWith("dev-", StringComparison.OrdinalIgnoreCase)
                                ? remoteRaw
                                : "v" + remoteRaw);
                        string _uRemClean = (remoteFmt ?? "").Trim();
                        if (_uRemClean.StartsWith("vdev-", StringComparison.OrdinalIgnoreCase)) _uRemClean = _uRemClean.Substring(1);
                        bool _uIsDev = (rbChanDev != null && rbChanDev.IsChecked == true) || _uRemClean.StartsWith("dev-", StringComparison.OrdinalIgnoreCase);
                        if (_uIsDev)
                        {
                            string _uRemSha = _uRemClean.StartsWith("dev-", StringComparison.OrdinalIgnoreCase) ? _uRemClean.Substring(4).Trim() : ((_uRemClean.LastIndexOf('(') >= 0 && _uRemClean.LastIndexOf(')') > _uRemClean.LastIndexOf('(') + 1) ? _uRemClean.Substring(_uRemClean.LastIndexOf('(') + 1, _uRemClean.LastIndexOf(')') - _uRemClean.LastIndexOf('(') - 1).Trim() : _uRemClean); if (_uRemSha.Length > 7) _uRemSha = _uRemSha.Substring(0, 7);
                            string _uLocSha = "";
                            try { _uLocSha = (CPH.GetGlobalVar<string>(VarInstalledDevSha, true) ?? "").Trim(); } catch { }
                            _uLocSha = ResolveInstalledDevShaWithFolderFallback(_uLocSha); string _uLocShort = _uLocSha.Length >= 7 ? _uLocSha.Substring(0, 7).ToLowerInvariant() : (_uLocSha.Length > 0 ? _uLocSha.ToLowerInvariant() : "unbekannt");
                            txtUpdBannerVer.Text = "v" + ScriptVersion + " • Commit " + _uLocShort + " (DEV)";
                            txtUpdBannerRemote.Text = "Remote-Version: v" + ScriptVersion + " • Commit " + _uRemSha + " (DEV)";
                        }
                        else
                        {
                            txtUpdBannerVer.Text = "v" + ScriptVersion + " (STABLE)";
                            txtUpdBannerRemote.Text = "Remote-Version: " + (_uRemClean == "unbekannt" || _uRemClean.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? _uRemClean : ("v" + _uRemClean));
                        }

                        if (res.UpdateAvailable)
                        {
                            styleUpdateBanner("outdated");
                            txtUpdBannerStatus.Text = "Update erforderlich! Neue Version auf GitHub verfügbar.";
                            if (showFooterStatus)
                                setStatus("Update verfügbar: " + remoteFmt, brush(245, 158, 11));
                        }
                        else
                        {
                            styleUpdateBanner("ok");
                            txtUpdBannerStatus.Text = "Aktuell — du nutzt die neueste Version.";
                            if (showFooterStatus)
                                setStatus("Aktuell (" + remoteFmt + ").", brush(34, 197, 94));
                        }
                    }));
                }
                catch { }
            });
        };

        // StreamElements JWT secret file state (never saved in settings.json)
        bool jwtDirty = false;
        bool suppressJwtSync = false;
        bool jwtRevealed = false;

        Action<string> setJwtStatusHint = delegate (string existingJwt)
        {
            bool hasFile = !string.IsNullOrEmpty(ReadSecretFile(StreamElementsJwtFileName));
            if (!string.IsNullOrEmpty(existingJwt))
                txtSeJwtStatus.Text = "JWT geladen (" + (hasFile ? "streamelements_jwt.txt vorhanden" : "ungespeichert") + ") — niemals in settings.json.";
            else
                txtSeJwtStatus.Text = "Kein JWT gesetzt. Ablage: plugins\\sbot_giveaway\\data\\streamelements_jwt.txt.";
        };

        Action refreshJwtUi = delegate
        {
            suppressJwtSync = true;
            string currentFileJwt = ReadSecretFile(StreamElementsJwtFileName);
            pwdSeJwt.Password = currentFileJwt;
            txtSeJwtPlain.Text = currentFileJwt;
            jwtDirty = false;
            suppressJwtSync = false;
            setJwtStatusHint(currentFileJwt);
        };

        pwdSeJwt.PasswordChanged += delegate
        {
            if (suppressJwtSync) return;
            suppressJwtSync = true;
            txtSeJwtPlain.Text = pwdSeJwt.Password;
            jwtDirty = true;
            suppressJwtSync = false;
        };

        txtSeJwtPlain.TextChanged += delegate
        {
            if (suppressJwtSync) return;
            suppressJwtSync = true;
            pwdSeJwt.Password = txtSeJwtPlain.Text;
            jwtDirty = true;
            suppressJwtSync = false;
        };

        btnToggleSeJwt.Click += delegate
        {
            jwtRevealed = !jwtRevealed;
            if (jwtRevealed)
            {
                txtSeJwtPlain.Visibility = Visibility.Visible;
                pwdSeJwt.Visibility = Visibility.Collapsed;
                btnToggleSeJwt.Content = "🙈";
            }
            else
            {
                pwdSeJwt.Visibility = Visibility.Visible;
                txtSeJwtPlain.Visibility = Visibility.Collapsed;
                btnToggleSeJwt.Content = "👁";
            }
        };

        btnClearSeJwt.Click += delegate
        {
            suppressJwtSync = true;
            pwdSeJwt.Password = "";
            txtSeJwtPlain.Text = "";
            suppressJwtSync = false;
            jwtDirty = true;
            txtSeJwtStatus.Text = "JWT geleert — wird bei 'Speichern' aus streamelements_jwt.txt entfernt.";
        };

        Action refreshLiveStatus = delegate
        {
            string lastCheckIso = GetGlobalStringRaw(VarLastUpdateCheckIso);
            string lastCheckDisp = string.IsNullOrEmpty(lastCheckIso) ? "Noch nicht geprüft" : FormatIsoLocalShort(lastCheckIso);
            string latestVer = GetGlobalStringRaw(VarLatestVersion);
            string updAvail = GetGlobalStringRaw(VarUpdateAvailable);
            string updState = string.Equals(updAvail, "true", StringComparison.OrdinalIgnoreCase)
                ? ("Update verfügbar (" + latestVer + ")")
                : (!string.IsNullOrEmpty(latestVer) ? ("Aktuell (" + latestVer + ")") : "Unbekannt");

            GiveawayState st;
            int totalTickets;
            double totalWeight;
            lock (StateLock)
            {
                st = LoadStateUnsafe();
                ComputePoolTotals(st, out totalTickets, out totalWeight);
            }

            string gwLine = "Giveaway-Status: " + st.Status;
            if (st.Status != "IDLE")
            {
                gwLine += $"  •  '{st.Prize}' ({st.Participants.Count} Teilnehmer, {totalTickets} Tickets)";
                if (st.CurrentWinner != null)
                    gwLine += $"  •  Gewinner: {st.CurrentWinner.DisplayName}";
            }

            bool hasSeJwt = !string.IsNullOrEmpty(ReadSecretFile(StreamElementsJwtFileName));

            txtLiveBox.Text =
                $"Plugin: Giveaway System (v{ScriptVersion})\n" +
                $"{gwLine}\n" +
                $"Währung: {working.CurrencySystem} ({working.CurrencyLabel})  •  SE-JWT: {(hasSeJwt ? "Vorhanden" : "Nicht gesetzt")}\n" +
                $"Aktive Sprache: {NormalizeLanguage(working.Language)}  •  Debug-Log: {(working.DebugMode ? "AN" : "AUS")}\n" +
                $"Update-Kanal: {working.UpdateChannel.ToUpperInvariant()}  •  Status: {updState}\n" +
                $"Letzter Update-Check: {lastCheckDisp}\n" +
                $"settings.json: {(HasSettingsFile() ? "Vorhanden" : "Noch nicht gespeichert (Defaults aktiv)")}";

            if (st.Status == "OPEN")
            {
                txtLiveBadge.Text = UiText("sys_badge_running", currentUiLang);
                ellLiveDot.Fill = brush(169, 112, 255);
                txtLiveBadge.Foreground = brush(196, 155, 255);
            }
            else if (working.DebugMode)
            {
                txtLiveBadge.Text = UiText("sys_badge_debug", currentUiLang);
                ellLiveDot.Fill = brush(56, 189, 248);
                txtLiveBadge.Foreground = brush(125, 211, 252);
            }
            else
            {
                txtLiveBadge.Text = UiText("sys_badge_ready", currentUiLang);
                ellLiveDot.Fill = brush(34, 197, 94);
                txtLiveBadge.Foreground = brush(74, 222, 128);
            }
        };

        string[] langCodes = new string[] { "de", "en", "es", "fr", "pt-br", "tr", "nl", "pl", "custom" };
        foreach (string lc in langCodes) cmbLang.Items.Add(lc);
        foreach (string k in CustomMessageKeys) listMsgs.Items.Add(k);

        bool suppressMsgEdit = false;

        Action<PluginSettings> bindToUi = delegate (PluginSettings s)
        {
            // Tab 1
            txtDefaultPrize.Text = s.DefaultPrize ?? "Mystery Prize";
            txtDefaultDurationMin.Text = s.DefaultDurationMin.ToString(CultureInfo.InvariantCulture);
            txtDrawDurationMs.Text = s.DrawDurationMs.ToString(CultureInfo.InvariantCulture);
            Action<ComboBox, string, string, string[], string[]> bindCommandCombo = delegate (ComboBox cmb, string currentVal, string defaultVal, string[] fallbacks, string[] extraExcluded)
            {
                string normVal = NormalizeCommandToken(currentVal, defaultVal);
                cmb.Items.Clear();
                List<string> available = LoadStreamerBotCommands(normVal, defaultVal, fallbacks, extraExcluded);
                int matchIdx = -1;
                for (int ci = 0; ci < available.Count; ci++)
                {
                    cmb.Items.Add(available[ci]);
                    if (matchIdx < 0 && string.Equals(available[ci], normVal, StringComparison.OrdinalIgnoreCase))
                        matchIdx = ci;
                }
                if (matchIdx >= 0) cmb.SelectedIndex = matchIdx;
                else if (cmb.Items.Count > 0) cmb.SelectedIndex = 0;
            };

            bindCommandCombo(cmbJoinCommand, s.JoinCommand, "!join", new string[] { "!join", "!enter" }, new string[] { "!claim" });
            txtOverlayAutoHideSec.Text = s.OverlayAutoHideSec.ToString(CultureInfo.InvariantCulture);
            txtReminderSeconds.Text = s.ReminderSeconds ?? "60,10";
            txtWinnerActionName.Text = s.WinnerActionName ?? "";
            txtTickTimerId.Text = s.TickTimerId ?? DefaultTickTimerId;
            chkAutoDrawOnClose.IsChecked = s.AutoDrawOnClose;
            chkOverlayAutoShow.IsChecked = s.OverlayAutoShow;
            chkAnnounceEntries.IsChecked = s.AnnounceEntries;

            chkStreamDeckEnabled.IsChecked = s.StreamDeckEnabled;
            txtStreamDeckButtonId.Text = s.StreamDeckButtonId ?? "";
            txtStreamDeckIndicatorButtonId.Text = s.StreamDeckIndicatorButtonId ?? "";
            chkStreamDeckInvertState.IsChecked = s.StreamDeckInvertState;
            chkOnlineDeckEnabled.IsChecked = s.OnlineDeckEnabled;
            txtOnlineDeckId.Text = s.OnlineDeckId ?? "";
            txtOnlineDeckItemId.Text = s.OnlineDeckItemId ?? "";
            txtOnlineDeckIndicatorItemId.Text = s.OnlineDeckIndicatorItemId ?? "";
            chkOnlineDeckInvertState.IsChecked = s.OnlineDeckInvertState;
            txtDeckIndicatorTitleFormat.Text = string.IsNullOrEmpty(s.DeckIndicatorTitleFormat) ? "👥 %participants%" : s.DeckIndicatorTitleFormat;
            txtDeckIndicatorIdleTitle.Text = string.IsNullOrEmpty(s.DeckIndicatorIdleTitle) ? "—" : s.DeckIndicatorIdleTitle;

            txtTicketCost.Text = s.TicketCost.ToString(CultureInfo.InvariantCulture);
            txtMinTickets.Text = s.MinTicketsPerUser.ToString(CultureInfo.InvariantCulture);
            txtMaxTickets.Text = s.MaxTicketsPerUser.ToString(CultureInfo.InvariantCulture);
            chkAllowTopUp.IsChecked = s.AllowTopUp;
            txtSubMult.Text = s.SubMultiplier.ToString("0.##", CultureInfo.InvariantCulture);
            txtVipMult.Text = s.VipMultiplier.ToString("0.##", CultureInfo.InvariantCulture);
            txtFolMult.Text = s.FollowerMultiplier.ToString("0.##", CultureInfo.InvariantCulture);
            SelectComboByTag(cmbMultMode, NormalizeMultiplierMode(s.MultiplierMode));
            chkRequireClaim.IsChecked = s.RequireClaim;
            bindCommandCombo(cmbClaimCommand, s.ClaimCommand, "!claim", new string[] { "!claim" }, new string[] { "!join", "!enter" });
            txtClaimTimeoutSec.Text = s.ClaimTimeoutSec.ToString(CultureInfo.InvariantCulture);
            chkAutoReroll.IsChecked = s.AutoRerollOnClaimTimeout;

            // Tab 2
            string curr = NormalizeCurrencySystem(s.CurrencySystem);
            rbCurrSe.IsChecked = (curr == "streamelements");
            rbCurrNone.IsChecked = (curr == "none");
            rbCurrUserVar.IsChecked = (curr == "uservar");
            updateCurrencyCards();

            txtCurrencyVarName.Text = s.CurrencyVarName ?? "points";
            txtCurrencyLabel.Text = s.CurrencyLabel ?? "Rubine";
            chkRefundOnCancel.IsChecked = s.RefundOnCancel;
            txtSeChannelId.Text = s.StreamElementsChannelId ?? "";

            txtExcludedGroups.Text = s.ExcludedGroups ?? "Bots";
            txtExcludedUsers.Text = s.ExcludedUsers ?? "";
            chkExcludeBroadcaster.IsChecked = s.ExcludeBroadcaster;
            chkRequireFollower.IsChecked = s.RequireFollower;
            txtMinFollowDays.Text = s.MinFollowDays.ToString(CultureInfo.InvariantCulture);
            txtMinFollowMinutes.Text = s.MinFollowMinutes.ToString(CultureInfo.InvariantCulture);
            updateFollowerFields();
            chkRequireSub.IsChecked = s.RequireSubscriber;
            chkRequireVip.IsChecked = s.RequireVip;
            suppressGlobalRankSysChange = true;
            bindMultirankPair(cmbRankSystemName, cmbRequiredRank, s.RankSystemName ?? "", s.RequiredRank ?? "");
            suppressGlobalRankSysChange = false;

            // Tab 3, 4, 5
            cmbLang.SelectedItem = NormalizeLanguage(s.Language);
            bool isDevChan = string.Equals(s.UpdateChannel, "dev", StringComparison.OrdinalIgnoreCase);
            suppressChannelCheck = true;
            rbChanDev.IsChecked = isDevChan;
            rbChanStable.IsChecked = !isDevChan;
            suppressChannelCheck = false;
            updateChannelCards();
            chkAutoUpd.IsChecked = s.CheckForUpdates;
            chkNotifyChat.IsChecked = s.UpdateNotifyChat;
            txtUpdBannerVer.Text = $"v{ScriptVersion} ({s.UpdateChannel.ToUpperInvariant()})";
            chkDebug.IsChecked = s.DebugMode;
            refreshTemplatesList(s.Templates != null && s.Templates.Count > 0 ? 0 : -1);
            refreshLiveStatus();
        };

        rbCurrUserVar.Checked += delegate { updateCurrencyCards(); };
        rbCurrSe.Checked += delegate { updateCurrencyCards(); };
        rbCurrNone.Checked += delegate { updateCurrencyCards(); };
        chkRequireFollower.Checked += delegate { updateFollowerFields(); };
        chkRequireFollower.Unchecked += delegate { updateFollowerFields(); };

        bindToUi(working);
        refreshJwtUi();

        // Automatically check GitHub remote version on GUI startup (async, non-blocking)
        runAsyncUpdateCheck(working.UpdateChannel, false);

        // --- Tab 3 Events (Sprache & Texte) ---
        string[] placeholders = new string[]
        {
            "%user%", "%prize%", "%command%", "%cost%", "%currency%", "%tickets%",
            "%added%", "%maxTickets%", "%duration%", "%multiplier%", "%chance%",
            "%balance%", "%participants%", "%time%", "%claimCommand%", "%seconds%",
            "%rank%", "%system%", "%needed%", "%points%", "%target%", "%refunded%",
            "%template%", "%templates%",
            "%currentVersion%", "%latestVersion%", "%filePath%", "%url%"
        };
        foreach (string ph in placeholders)
        {
            string token = ph;
            var chip = new Button
            {
                Content = token,
                Background = brush(46, 34, 72),
                Foreground = brush(212, 181, 255),
                BorderBrush = brush(107, 63, 160),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(0, 0, 5, 5),
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            chip.Click += delegate
            {
                int pos = txtMsgEditor.CaretIndex;
                txtMsgEditor.Text = (txtMsgEditor.Text ?? "").Insert(pos, token);
                txtMsgEditor.CaretIndex = pos + token.Length;
                txtMsgEditor.Focus();
            };
            wrapChips.Children.Add(chip);
        }

        Action refreshMsgPreview = delegate
        {
            string txt = txtMsgEditor.Text ?? "";
            string samplePrize = string.IsNullOrWhiteSpace(txtDefaultPrize.Text) ? "Mystery Prize" : txtDefaultPrize.Text.Trim();
            string sampleCmd = cmbJoinCommand.SelectedItem != null ? cmbJoinCommand.SelectedItem.ToString().Trim() : "!join";
            if (string.IsNullOrWhiteSpace(sampleCmd)) sampleCmd = "!join";
            string sampleClaim = cmbClaimCommand.SelectedItem != null ? cmbClaimCommand.SelectedItem.ToString().Trim() : "!claim";
            if (string.IsNullOrWhiteSpace(sampleClaim)) sampleClaim = "!claim";
            string sampleCurr = string.IsNullOrWhiteSpace(txtCurrencyLabel.Text) ? "Rubine" : txtCurrencyLabel.Text.Trim();
            string preview = txt
                .Replace("%user%", "Link")
                .Replace("%target%", "ShadowBot")
                .Replace("%prize%", samplePrize)
                .Replace("%command%", sampleCmd)
                .Replace("%claimCommand%", sampleClaim)
                .Replace("%currency%", sampleCurr)
                .Replace("%cost%", "100")
                .Replace("%balance%", "500")
                .Replace("%tickets%", "3")
                .Replace("%added%", "2")
                .Replace("%min%", "1")
                .Replace("%max%", "10")
                .Replace("%maxTickets%", "10")
                .Replace("%duration%", "5m")
                .Replace("%time%", "2m 30s")
                .Replace("%seconds%", "60")
                .Replace("%multiplier%", "2x")
                .Replace("%chance%", "42.5")
                .Replace("%participants%", "12")
                .Replace("%totalParticipants%", "12")
                .Replace("%refunded%", "12")
                .Replace("%system%", "Giveaway")
                .Replace("%rank%", "Gold")
                .Replace("%required%", "Platin")
                .Replace("%points%", "420")
                .Replace("%requiredPoints%", "500")
                .Replace("%needed%", "80")
                .Replace("%template%", "steamkey")
                .Replace("%templates%", "steamkey [Default], sub-special")
                .Replace("%currentVersion%", ScriptVersion)
                .Replace("%latestVersion%", "2.1.0")
                .Replace("%filePath%", @".\Streamer.bot\plugins\sbot_giveaway\updates\2.1.0\update.sb")
                .Replace("%url%", GitHubReleasesFallbackUrl);
            txtMsgPreview.Text = UiText("lang_preview_hdr", currentUiLang) + preview;
        };

        Action loadSelectedMsgKey = delegate
        {
            if (listMsgs.SelectedItem == null) return;
            string key = listMsgs.SelectedItem.ToString();
            lblEditKey.Text = UiText("lang_editor_title", currentUiLang) + ": " + key;
            suppressMsgEdit = true;
            string selectedLang = cmbLang.SelectedItem != null ? cmbLang.SelectedItem.ToString() : "en";
            if (selectedLang == "custom" && working.CustomMessages.TryGetValue(key, out string customVal) && !string.IsNullOrEmpty(customVal))
                txtMsgEditor.Text = customVal;
            else
                txtMsgEditor.Text = GetBuiltInMessage(key, selectedLang == "custom" ? "en" : selectedLang);
            suppressMsgEdit = false;
            refreshMsgPreview();
        };

        listMsgs.SelectionChanged += delegate { loadSelectedMsgKey(); };
        cmbJoinCommand.SelectionChanged += delegate { refreshMsgPreview(); };
        cmbClaimCommand.SelectionChanged += delegate { refreshMsgPreview(); };
        cmbLang.SelectionChanged += delegate
        {
            if (cmbLang.SelectedItem != null)
            {
                working.Language = NormalizeLanguage(cmbLang.SelectedItem.ToString());
                if (applyGuiLanguage != null) applyGuiLanguage(working.Language);
            }
            loadSelectedMsgKey();
        };

        txtMsgEditor.TextChanged += delegate
        {
            if (suppressMsgEdit || listMsgs.SelectedItem == null) return;
            string key = listMsgs.SelectedItem.ToString();
            working.CustomMessages[key] = txtMsgEditor.Text;
            if (cmbLang.SelectedItem == null || !string.Equals(cmbLang.SelectedItem.ToString(), "custom", StringComparison.OrdinalIgnoreCase))
            {
                working.Language = "custom";
                cmbLang.SelectedItem = "custom";
            }
            refreshMsgPreview();
        };

        btnLoadTemplate.Click += delegate
        {
            string srcLang = cmbLang.SelectedItem != null ? cmbLang.SelectedItem.ToString() : "en";
            if (srcLang == "custom") srcLang = "en";
            foreach (string k in CustomMessageKeys)
                working.CustomMessages[k] = GetBuiltInMessage(k, srcLang);
            working.Language = "custom";
            cmbLang.SelectedItem = "custom";
            loadSelectedMsgKey();
            setStatus(UiTextFmt("lang_tpl_loaded", currentUiLang, srcLang), brush(34, 197, 94));
        };

        btnResetTexts.Click += delegate
        {
            working.CustomMessages.Clear();
            loadSelectedMsgKey();
            setStatus(UiText("lang_custom_cleared", currentUiLang), brush(154, 154, 176));
        };
        if (listMsgs.Items.Count > 0) listMsgs.SelectedIndex = 0;

        // --- Tab 4 Events (Update & Kanal - Async HTTP via ThreadPool) ---
        rbChanStable.Checked += delegate
        {
            updateChannelCards();
            if (!suppressChannelCheck) runAsyncUpdateCheck("stable", false);
        };
        rbChanDev.Checked += delegate
        {
            updateChannelCards();
            if (!suppressChannelCheck) runAsyncUpdateCheck("dev", false);
        };

        btnCheckNow.Click += delegate
        {
            string selChan = rbChanDev.IsChecked == true ? "dev" : "stable";
            runAsyncUpdateCheck(selChan, true);
        };

        Action saveCurrentSettings = null;

        btnDlUpdate.Click += delegate
        {
            string selChan = rbChanDev.IsChecked == true ? "dev" : "stable";
            btnDlUpdate.IsEnabled = false;
            setStatus($"Lade Update ({selChan}) von GitHub...", brush(56, 189, 248));

            ThreadPool.QueueUserWorkItem(delegate
            {
                UpdateDownloadResult dl = ExecuteUpdateDownload(forceDownload: true, fullImport: false, channelOverride: selChan, allowDowngrade: false);
                if (isWindowClosed) return;
                try
                {
                    win.Dispatcher.Invoke(new Action(delegate
                    {
                        btnDlUpdate.IsEnabled = true;
                        if (dl.Success)
                        {
                            styleUpdateBanner("ok");
                            txtUpdBannerStatus.Text = $"Heruntergeladen: v{dl.DisplayVersion}";
                            setStatus($"Update v{dl.DisplayVersion} bereit.", brush(34, 197, 94));
                            if (saveCurrentSettings != null) saveCurrentSettings();
                            MessageBox.Show(
                                win,
                                "Update " + dl.DisplayVersion + " gespeichert (" + FormatChatSafePath(dl.FilePath, false) + ") & in Zwischenablage kopiert!\n\nIn Streamer.bot: Import → Strg+V → Overwrite Existing → Import.\n\nAlle Einstellungen wurden gespeichert und dieses Fenster wird jetzt automatisch geschlossen, damit der Import in Streamer.bot nicht hängt.",
                                "Update heruntergeladen",
                                MessageBoxButton.OK,
                                MessageBoxImage.Information);
                            win.Close();
                        }
                        else
                        {
                            styleUpdateBanner("outdated");
                            txtUpdBannerStatus.Text = "Download fehlgeschlagen: " + dl.ErrorMessage;
                            setStatus("Download fehlgeschlagen: " + dl.ErrorMessage, brush(239, 68, 68));
                            MessageBox.Show(win, "Update-Download fehlgeschlagen:\n" + dl.ErrorMessage, "Update fehlgeschlagen", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                    }));
                }
                catch { }
            });
        };

        // GitHub Token (DPAPI)
        Action refreshTokenStatus = delegate
        {
            try
            {
                string tokenPath = Path.Combine(GetDataDirectory(), GitHubTokenFileName);
                if (File.Exists(tokenPath))
                {
                    string raw = File.ReadAllText(tokenPath, Encoding.UTF8).Trim();
                    if (raw.StartsWith(DpapiSecretPrefix, StringComparison.Ordinal))
                    {
                        txtTokenStatus.Text = "🔒 Gespeichert in data\\github_token.txt (Windows DPAPI verschlüsselt)";
                        txtTokenStatus.Foreground = brush(74, 222, 128);
                        return;
                    }
                    if (!string.IsNullOrEmpty(raw))
                    {
                        txtTokenStatus.Text = "⚠️ Klartext in data\\github_token.txt gefunden (wird beim Prüfen migriert)";
                        txtTokenStatus.Foreground = brush(252, 211, 77);
                        return;
                    }
                }
                string envTok = Environment.GetEnvironmentVariable(GitHubTokenEnvVar);
                if (!string.IsNullOrWhiteSpace(envTok))
                {
                    txtTokenStatus.Text = "🌐 Aktiv über Umgebungsvariable " + GitHubTokenEnvVar;
                    txtTokenStatus.Foreground = brush(134, 239, 172);
                    return;
                }
                txtTokenStatus.Text = "Kein Token hinterlegt (nur für private Repos oder höhere API-Limits nötig)";
                txtTokenStatus.Foreground = brush(154, 154, 176);
            }
            catch { }
        };
        try { GetOptionalGitHubToken(); } catch { }
        refreshTokenStatus();

        btnSaveToken.Click += delegate
        {
            string entered = StripControlChars(pwdGitHubToken.Password ?? "").Trim();
            if (string.IsNullOrEmpty(entered))
            {
                MessageBox.Show(win, "Bitte einen gültigen GitHub-Token eingeben (oder 'Entfernen' klicken).", "GitHub-Token", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (SaveSecretFile(GitHubTokenFileName, entered))
            {
                pwdGitHubToken.Password = "";
                refreshTokenStatus();
                setStatus("🔒 GitHub-Token DPAPI-verschlüsselt gespeichert.", brush(34, 197, 94));
            }
            else
            {
                MessageBox.Show(win, "Token konnte nicht gespeichert werden. Details siehe Streamer.bot-Log.", "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };

        btnClearToken.Click += delegate
        {
            if (SaveSecretFile(GitHubTokenFileName, ""))
            {
                pwdGitHubToken.Password = "";
                refreshTokenStatus();
                setStatus("🗑️ GitHub-Token entfernt.", brush(245, 158, 11));
            }
        };

        btnRollback.Click += delegate
        {
            MessageBoxResult confirm = MessageBox.Show(
                win,
                "Möchtest du den Update-Kanal auf 'Stable' umstellen und das neueste Stable-Release (update.sb) für den Rollback herunterladen?\n\nNach dem Download in Streamer.bot: Import → Strg+V → Overwrite Existing.",
                "Rollback auf Stable",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            rbChanStable.IsChecked = true;
            working.UpdateChannel = "stable";
            SaveSettings(working);
            applyChanBadge("stable");
            btnRollback.IsEnabled = false;
            setStatus("Lade letztes Stable-Release (Rollback)...", brush(245, 158, 11));

            ThreadPool.QueueUserWorkItem(delegate
            {
                UpdateDownloadResult dl = ExecuteUpdateDownload(forceDownload: true, fullImport: false, channelOverride: "stable", allowDowngrade: true);
                if (isWindowClosed) return;
                try
                {
                    win.Dispatcher.Invoke(new Action(delegate
                    {
                        btnRollback.IsEnabled = true;
                        txtUpdBannerVer.Text = $"v{ScriptVersion} (STABLE)";
                        if (dl.Success)
                        {
                            styleUpdateBanner("ok");
                            txtUpdBannerStatus.Text = $"Stable-Rollback v{dl.DisplayVersion} bereit.";
                            setStatus($"Stable-Rollback v{dl.DisplayVersion} gespeichert.", brush(34, 197, 94));
                            if (saveCurrentSettings != null) saveCurrentSettings();
                            MessageBox.Show(
                                win,
                                "Rollback auf " + dl.DisplayVersion + " gespeichert (" + FormatChatSafePath(dl.FilePath, false) + ") & in Zwischenablage kopiert!\n\nIn Streamer.bot: Import → Strg+V → Overwrite Existing → Import.\n\nAlle Einstellungen wurden gespeichert und dieses Fenster wird jetzt automatisch geschlossen, damit der Import in Streamer.bot nicht hängt.",
                                "Stable Rollback bereit",
                                MessageBoxButton.OK,
                                MessageBoxImage.Information);
                            win.Close();
                        }
                        else
                        {
                            styleUpdateBanner("outdated");
                            txtUpdBannerStatus.Text = "Rollback fehlgeschlagen: " + dl.ErrorMessage;
                            setStatus("Rollback fehlgeschlagen: " + dl.ErrorMessage, brush(239, 68, 68));
                            MessageBox.Show(win, "Rollback fehlgeschlagen:\n" + dl.ErrorMessage, "Rollback fehlgeschlagen", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                    }));
                }
                catch { }
            });
        };

        btnOpenUpdDir.Click += delegate { OpenDirectoryInExplorer(GetUpdateOutputDirectory()); };

        // --- Tab 5 Events (System & Status) ---
        btnOpenPluginDir.Click += delegate { OpenDirectoryInExplorer(GetPluginRootDirectory()); };
        btnOpenDataDir.Click += delegate { OpenDirectoryInExplorer(GetDataDirectory()); };
        btnOpenBackupsDir.Click += delegate { OpenDirectoryInExplorer(GetSettingsBackupsDirectory()); };
        btnOpenGitHub.Click += delegate
        {
            try { Process.Start(new ProcessStartInfo(GitHubRepoUrl) { UseShellExecute = true }); }
            catch { }
        };

        btnMigrate.Click += delegate
        {
            if (!HasLegacySettings())
            {
                setStatus("Keine alten Legacy-Einstellungen vorhanden.", brush(245, 158, 11));
                MessageBox.Show(win, "Es wurden keine alten Legacy-Einstellungen in Streamer.bot GlobalVars gefunden.\nDeine aktuelle settings.json wurde nicht verändert.", "Legacy-Migration", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            PluginSettings mig = working.Clone();
            ApplyLegacySettingsTo(mig);
            SaveSettings(mig);
            working = mig.Clone();
            bindToUi(working);
            applyChanBadge(working.UpdateChannel);
            setStatus("Legacy-Migration abgeschlossen.", brush(34, 197, 94));
            MessageBox.Show(win, "Vorhandene Legacy-Werte wurden erfolgreich in settings.json übernommen.", "Migration abgeschlossen", MessageBoxButton.OK, MessageBoxImage.Information);
        };

        btnReloadSettings.Click += delegate
        {
            working = LoadSettings(forceReload: true).Clone();
            bindToUi(working);
            refreshJwtUi();
            applyChanBadge(working.UpdateChannel);
            setStatus("settings.json von Disk neu geladen.", brush(34, 197, 94));
        };

        var liveTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        liveTimer.Tick += delegate
        {
            try
            {
                if (tabPanels[4].Visibility == Visibility.Visible)
                    refreshLiveStatus();
            }
            catch { }
        };
        win.Closed += delegate
        {
            isWindowClosed = true;
            liveTimer.Stop();
        };
        liveTimer.Start();

        // --- Tab 6 Events (Changelog) ---
        string currentLogMode = string.Equals(working.UpdateChannel, "stable", StringComparison.OrdinalIgnoreCase) ? "stable" : "dev";
        bool changelogLoading = false;

        Action<string> styleLogModeButtons = delegate (string mode)
        {
            bool isDevMode = string.Equals(mode, "dev", StringComparison.OrdinalIgnoreCase);
            btnLogDev.Background = isDevMode ? brush(46, 34, 72) : brush(42, 42, 56);
            btnLogDev.BorderBrush = isDevMode ? brush(145, 70, 255) : brush(66, 66, 86);
            btnLogDev.Foreground = isDevMode ? brush(215, 194, 255) : brush(236, 236, 245);

            btnLogStable.Background = !isDevMode ? brush(20, 50, 34) : brush(42, 42, 56);
            btnLogStable.BorderBrush = !isDevMode ? brush(34, 197, 94) : brush(66, 66, 86);
            btnLogStable.Foreground = !isDevMode ? brush(74, 222, 128) : brush(236, 236, 245);
        };

        Action<string, List<ChangelogEntry>, string> renderChangelogEntries = delegate (string mode, List<ChangelogEntry> entries, string err)
        {
            pnlChangelogList.Children.Clear();
            bool isDevMode = string.Equals(mode, "dev", StringComparison.OrdinalIgnoreCase);
            string sourceLabel = isDevMode
                ? (GitHubRepoOwner + "/" + GitHubRepoName + " (Branch: dev)")
                : (GitHubRepoOwner + "/" + GitHubRepoName + " (Releases)");

            if (!string.IsNullOrEmpty(err))
            {
                txtChangelogMeta.Text = "Quelle: " + sourceLabel + "  •  Fehler beim Laden";
                pnlChangelogList.Children.Add(new Border
                {
                    Background = brush(54, 25, 31),
                    BorderBrush = brush(142, 42, 54),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(12, 10, 12, 10),
                    Child = new TextBlock
                    {
                        Text = "Changelog konnte nicht von GitHub geladen werden: " + err + "\nNutze „Auf GitHub öffnen“, um den Verlauf direkt im Browser anzusehen.",
                        Foreground = brush(255, 180, 180),
                        TextWrapping = TextWrapping.Wrap,
                        FontSize = 12.5
                    }
                });
                return;
            }

            if (entries == null || entries.Count == 0)
            {
                txtChangelogMeta.Text = "Quelle: " + sourceLabel + "  •  Keine Einträge gefunden";
                pnlChangelogList.Children.Add(new TextBlock
                {
                    Text = "Keine Einträge in diesem Kanal gefunden.",
                    Foreground = brush(154, 154, 176),
                    Margin = new Thickness(4, 8, 4, 8)
                });
                return;
            }

            txtChangelogMeta.Text = "Quelle: " + sourceLabel + "  •  " + entries.Count + " Einträge  •  Stand: " + DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);

            for (int i = 0; i < entries.Count; i++)
            {
                ChangelogEntry entry = entries[i];
                string entryUrl = entry.Url;

                SolidColorBrush bBg = brush(42, 42, 56);
                SolidColorBrush bBd = brush(78, 78, 102);
                SolidColorBrush bFg = brush(200, 200, 218);

                if (entry.Badge == "FIX") { bBg = brush(20, 50, 34); bBd = brush(34, 197, 94); bFg = brush(74, 222, 128); }
                else if (entry.Badge == "FEAT") { bBg = brush(46, 34, 72); bBd = brush(145, 70, 255); bFg = brush(196, 155, 255); }
                else if (entry.Badge == "RELEASE") { bBg = brush(58, 43, 18); bBd = brush(180, 116, 9); bFg = brush(251, 191, 36); }
                else if (entry.Badge == "IMPROVE") { bBg = brush(18, 46, 56); bBd = brush(56, 189, 248); bFg = brush(125, 211, 252); }

                var headerDock = new DockPanel { LastChildFill = true };
                var openBtn = new Button
                {
                    Content = "↗ GitHub",
                    Background = brush(34, 34, 46),
                    Foreground = brush(185, 185, 210),
                    BorderBrush = brush(62, 62, 84),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(8, 2, 8, 2),
                    FontSize = 11,
                    VerticalAlignment = VerticalAlignment.Center,
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                DockPanel.SetDock(openBtn, Dock.Right);
                openBtn.Click += delegate
                {
                    try { Process.Start(new ProcessStartInfo(entryUrl) { UseShellExecute = true }); }
                    catch { }
                };
                headerDock.Children.Add(openBtn);

                var leftMeta = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                leftMeta.Children.Add(new Border
                {
                    Background = bBg,
                    BorderBrush = bBd,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(6, 1, 6, 1),
                    Margin = new Thickness(0, 0, 8, 0),
                    Child = new TextBlock { Text = entry.Badge, Foreground = bFg, FontSize = 10.5, FontWeight = FontWeights.Bold }
                });

                if (!string.IsNullOrEmpty(entry.RefCode))
                {
                    leftMeta.Children.Add(new TextBlock
                    {
                        Text = entry.RefCode,
                        Foreground = brush(169, 112, 255),
                        FontFamily = new FontFamily("Consolas"),
                        FontSize = 11.5,
                        FontWeight = FontWeights.Bold,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, 0, 10, 0)
                    });
                }

                if (!string.IsNullOrEmpty(entry.DateText))
                {
                    leftMeta.Children.Add(new TextBlock
                    {
                        Text = entry.DateText,
                        Foreground = brush(140, 140, 165),
                        FontSize = 11,
                        VerticalAlignment = VerticalAlignment.Center
                    });
                }
                headerDock.Children.Add(leftMeta);

                var cardStack = new StackPanel();
                cardStack.Children.Add(headerDock);
                cardStack.Children.Add(new TextBlock
                {
                    Text = entry.Title,
                    Foreground = brush(240, 240, 248),
                    FontSize = 13,
                    FontWeight = FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 6, 0, 0)
                });

                if (!string.IsNullOrEmpty(entry.Details))
                {
                    cardStack.Children.Add(new TextBlock
                    {
                        Text = entry.Details,
                        Foreground = brush(165, 165, 188),
                        FontSize = 11.8,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 4, 0, 0)
                    });
                }

                pnlChangelogList.Children.Add(new Border
                {
                    Background = brush(23, 23, 30),
                    BorderBrush = brush(52, 52, 68),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(12, 9, 12, 9),
                    Margin = new Thickness(0, 0, 0, 8),
                    Child = cardStack
                });
            }
        };

        Action<string, bool> loadChangelog = delegate (string mode, bool forceReload)
        {
            currentLogMode = string.Equals(mode, "stable", StringComparison.OrdinalIgnoreCase) ? "stable" : "dev";
            styleLogModeButtons(currentLogMode);

            if (!forceReload)
            {
                lock (StateLock)
                {
                    if (ChangelogCache.TryGetValue(currentLogMode, out List<ChangelogEntry> cached) && cached != null)
                    {
                        renderChangelogEntries(currentLogMode, cached, "");
                        return;
                    }
                }
            }

            if (changelogLoading) return;

            changelogLoading = true;
            btnLogRefresh.IsEnabled = false;
            txtChangelogMeta.Text = "Lade Änderungen von GitHub (" + currentLogMode + ")...";
            pnlChangelogList.Children.Clear();
            pnlChangelogList.Children.Add(new TextBlock
            {
                Text = "⏳ Lade aktuelle Fixes & Commits aus " + GitHubRepoOwner + "/" + GitHubRepoName + "...",
                Foreground = brush(154, 154, 176),
                Margin = new Thickness(4, 10, 4, 10)
            });

            string reqMode = currentLogMode;
            ThreadPool.QueueUserWorkItem(delegate
            {
                string fetchErr;
                List<ChangelogEntry> fetched = FetchRepositoryChangelog(reqMode, forceReload, out fetchErr);
                if (isWindowClosed) return;
                try
                {
                    win.Dispatcher.Invoke(new Action(delegate
                    {
                        changelogLoading = false;
                        btnLogRefresh.IsEnabled = true;
                        if (string.Equals(currentLogMode, reqMode, StringComparison.OrdinalIgnoreCase))
                            renderChangelogEntries(reqMode, fetched, fetchErr);
                    }));
                }
                catch { }
            });
        };

        styleLogModeButtons(currentLogMode);
        onChangelogTabSelected = delegate { loadChangelog(currentLogMode, false); };
        btnLogDev.Click += delegate { loadChangelog("dev", false); };
        btnLogStable.Click += delegate { loadChangelog("stable", false); };
        btnLogRefresh.Click += delegate { loadChangelog(currentLogMode, true); };
        btnLogOpenGitHub.Click += delegate
        {
            string url = string.Equals(currentLogMode, "dev", StringComparison.OrdinalIgnoreCase) ? GitHubDevCommitsWebUrl : GitHubReleasesWebUrl;
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch { }
        };

        // --- Footer Events ---
        btnCancel.Click += delegate { win.Close(); };

        btnDefaults.Click += delegate
        {
            if (MessageBox.Show(win, UiText("msg_defaults_confirm", currentUiLang), UiText("msg_defaults_title", currentUiLang), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            working = NormalizeSettings(PluginSettings.CreateDefaults());
            bindToUi(working);
            if (applyGuiLanguage != null) applyGuiLanguage(working.Language);
            setStatus(UiText("status_defaults_loaded", currentUiLang), brush(245, 158, 11));
        };

        saveCurrentSettings = delegate
        {
            if (!int.TryParse(txtDefaultDurationMin.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int durMin) || durMin < 0 || durMin > 1440)
            {
                MessageBox.Show(win, "Ungültige Standard-Dauer (0 bis 1440 Minuten).", "Eingabefehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!int.TryParse(txtDrawDurationMs.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int drawMs) || drawMs < 0 || drawMs > 20000)
            {
                MessageBox.Show(win, "Ungültige Ziehungsdauer (0 bis 20000 ms).", "Eingabefehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!int.TryParse(txtOverlayAutoHideSec.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int hideSec) || hideSec < 0 || hideSec > 3600)
            {
                MessageBox.Show(win, "Ungültige Auto-Hide Zeit (0 bis 3600 Sekunden).", "Eingabefehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!int.TryParse(txtTicketCost.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int cost) || cost < 0 || cost > 10000000)
            {
                MessageBox.Show(win, "Ungültiger Ticket-Preis (0 bis 10000000).", "Eingabefehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!int.TryParse(txtMinTickets.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int minT) || minT < 1 || minT > 1000)
            {
                MessageBox.Show(win, "Ungültige Min. Tickets (1 bis 1000).", "Eingabefehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!int.TryParse(txtMaxTickets.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int maxT) || maxT < minT || maxT > 10000)
            {
                MessageBox.Show(win, "Ungültige Max. Tickets (müssen >= Min. Tickets und <= 10000 sein).", "Eingabefehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!TryParseInvariantDouble(txtSubMult.Text, out double subM) || subM < 1.0 || subM > 100.0 ||
                !TryParseInvariantDouble(txtVipMult.Text, out double vipM) || vipM < 1.0 || vipM > 100.0 ||
                !TryParseInvariantDouble(txtFolMult.Text, out double folM) || folM < 1.0 || folM > 100.0)
            {
                MessageBox.Show(win, "Ungültiger Multiplikator (erlaubt: 1.0 bis 100.0).", "Eingabefehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!int.TryParse(txtClaimTimeoutSec.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int claimSec) || claimSec < 10 || claimSec > 600)
            {
                MessageBox.Show(win, "Ungültiges Claim-Timeout (10 bis 600 Sekunden).", "Eingabefehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!int.TryParse(txtMinFollowDays.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int folDays) || folDays < 0 || folDays > 10000 ||
                !int.TryParse(txtMinFollowMinutes.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int folMins) || folMins < 0 || folMins > 10000000)
            {
                MessageBox.Show(win, "Ungültige Follow-Mindestdauer.", "Eingabefehler", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Auto-apply active template editor (if a template is selected) so no edits are lost on Save
            if (selectedTplIndex >= 0 && working.Templates != null && selectedTplIndex < working.Templates.Count)
            {
                if (!applyEditorToSelectedTemplate(true))
                    return;
            }
            working.DefaultTemplateKey = GetSelectedComboTag(cmbDefaultTemplate, working.DefaultTemplateKey ?? "");

            // Tab 1
            working.DefaultPrize = txtDefaultPrize.Text;
            working.DefaultDurationMin = durMin;
            working.DrawDurationMs = drawMs;
            working.JoinCommand = cmbJoinCommand.SelectedItem != null ? cmbJoinCommand.SelectedItem.ToString() : "!join";
            working.OverlayAutoHideSec = hideSec;
            working.ReminderSeconds = txtReminderSeconds.Text;
            working.WinnerActionName = txtWinnerActionName.Text;
            working.TickTimerId = txtTickTimerId.Text;
            working.AutoDrawOnClose = chkAutoDrawOnClose.IsChecked == true;
            working.OverlayAutoShow = chkOverlayAutoShow.IsChecked == true;
            working.AnnounceEntries = chkAnnounceEntries.IsChecked == true;

            working.StreamDeckEnabled = chkStreamDeckEnabled.IsChecked == true;
            working.StreamDeckButtonId = (txtStreamDeckButtonId.Text ?? "").Trim();
            working.StreamDeckIndicatorButtonId = (txtStreamDeckIndicatorButtonId.Text ?? "").Trim();
            working.StreamDeckInvertState = chkStreamDeckInvertState.IsChecked == true;
            working.OnlineDeckEnabled = chkOnlineDeckEnabled.IsChecked == true;
            working.OnlineDeckId = (txtOnlineDeckId.Text ?? "").Trim();
            working.OnlineDeckItemId = (txtOnlineDeckItemId.Text ?? "").Trim();
            working.OnlineDeckIndicatorItemId = (txtOnlineDeckIndicatorItemId.Text ?? "").Trim();
            working.OnlineDeckInvertState = chkOnlineDeckInvertState.IsChecked == true;
            working.DeckIndicatorTitleFormat = string.IsNullOrWhiteSpace(txtDeckIndicatorTitleFormat.Text) ? "👥 %participants%" : txtDeckIndicatorTitleFormat.Text;
            working.DeckIndicatorIdleTitle = string.IsNullOrWhiteSpace(txtDeckIndicatorIdleTitle.Text) ? "—" : txtDeckIndicatorIdleTitle.Text;

            working.TicketCost = cost;
            working.MinTicketsPerUser = minT;
            working.MaxTicketsPerUser = maxT;
            working.AllowTopUp = chkAllowTopUp.IsChecked == true;
            working.SubMultiplier = subM;
            working.VipMultiplier = vipM;
            working.FollowerMultiplier = folM;
            working.MultiplierMode = GetSelectedComboTag(cmbMultMode, "highest");
            working.RequireClaim = chkRequireClaim.IsChecked == true;
            working.ClaimCommand = cmbClaimCommand.SelectedItem != null ? cmbClaimCommand.SelectedItem.ToString() : "!claim";
            working.ClaimTimeoutSec = claimSec;
            working.AutoRerollOnClaimTimeout = chkAutoReroll.IsChecked == true;

            // Tab 2
            working.CurrencySystem = rbCurrSe.IsChecked == true ? "streamelements" : (rbCurrNone.IsChecked == true ? "none" : "uservar");
            working.CurrencyVarName = txtCurrencyVarName.Text;
            working.CurrencyLabel = txtCurrencyLabel.Text;
            working.RefundOnCancel = chkRefundOnCancel.IsChecked == true;
            working.StreamElementsChannelId = txtSeChannelId.Text;

            working.ExcludedGroups = txtExcludedGroups.Text;
            working.ExcludedUsers = txtExcludedUsers.Text;
            working.ExcludeBroadcaster = chkExcludeBroadcaster.IsChecked == true;
            working.RequireFollower = chkRequireFollower.IsChecked == true;
            working.MinFollowDays = folDays;
            working.MinFollowMinutes = folMins;
            working.RequireSubscriber = chkRequireSub.IsChecked == true;
            working.RequireVip = chkRequireVip.IsChecked == true;
            working.RankSystemName = GetSelectedComboTag(cmbRankSystemName, "");
            working.RequiredRank = string.IsNullOrEmpty(working.RankSystemName) ? "" : GetSelectedComboTag(cmbRequiredRank, "");

            // Tabs 3, 4, 5
            working.Language = cmbLang.SelectedItem != null ? NormalizeLanguage(cmbLang.SelectedItem.ToString()) : DetectSystemLanguage();
            working.UpdateChannel = rbChanDev.IsChecked == true ? "dev" : "stable";
            working.CheckForUpdates = chkAutoUpd.IsChecked == true;
            working.UpdateNotifyChat = chkNotifyChat.IsChecked == true;
            working.DebugMode = chkDebug.IsChecked == true;

            bool jwtOk = true;
            if (jwtDirty)
            {
                string currentJwt = jwtRevealed ? txtSeJwtPlain.Text : pwdSeJwt.Password;
                jwtOk = SaveSecretFile(StreamElementsJwtFileName, currentJwt);
                if (jwtOk)
                {
                    jwtDirty = false;
                    setJwtStatusHint(currentJwt);
                }
            }

            if (SaveSettings(working) && jwtOk)
            {
                if (applyGuiLanguage != null) applyGuiLanguage(working.Language);
                txtUpdBannerVer.Text = $"v{ScriptVersion} ({working.UpdateChannel.ToUpperInvariant()})";
                refreshLiveStatus();
                setStatus(UiTextFmt("status_saved", currentUiLang, DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture)), brush(34, 197, 94));
            }
            else
            {
                MessageBox.Show(win, "Fehler beim Speichern von settings.json (oder streamelements_jwt.txt). Details im Streamer.bot-Log.", "Speicherfehler", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };
        btnSave.Click += delegate { saveCurrentSettings(); };

        applyGuiLanguage = delegate (string lang)
        {
            currentUiLang = ResolveGuiLanguage(lang);
            ApplyGuiLanguageToTree(win, currentUiLang);
            applyChanBadge(working.UpdateChannel);
            rebuildPluginVarCategories();
            refreshLiveStatus();
        };
        applyGuiLanguage(working.Language);
        setStatus(UiTextFmt("status_ready", currentUiLang, FormatChatSafePath(GetSettingsFilePath(), false)), brush(34, 197, 94));

        return win;
    }

    private string ResolveInstalledDevShaWithFolderFallback(string rawSha)
    {
        string s = (rawSha ?? "").Trim().ToLowerInvariant();
        if (s.StartsWith("dev-", StringComparison.Ordinal)) s = s.Substring(4).Trim();
        if (string.IsNullOrEmpty(s))
        {
            try
            {
                string updDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "plugins", GitHubRepoName, "updates");
                if (Directory.Exists(updDir))
                {
                    string latestDir = null;
                    DateTime latestWt = DateTime.MinValue;
                    string[] dirs = Directory.GetDirectories(updDir, "dev-*");
                    for (int di = 0; di < dirs.Length; di++)
                    {
                        DateTime wt = Directory.GetLastWriteTimeUtc(dirs[di]);
                        if (wt > latestWt) { latestWt = wt; latestDir = Path.GetFileName(dirs[di]); }
                    }
                    if (!string.IsNullOrEmpty(latestDir) && latestDir.Length > 4)
                        s = latestDir.Substring(4).Trim().ToLowerInvariant();
                }
            }
            catch { }
        }
        return s.Length > 7 ? s.Substring(0, 7) : s;
    }

    // -------------------------------------------------------------------------
    // Responsives Masonry-Kachel-Panel (3 -> 2 -> 1 Spalte, 100% Height)
    // -------------------------------------------------------------------------
    private sealed class MasonryPanel : Panel
    {
        public double MinColumnWidth { get; set; }
        public int MaxColumns { get; set; }
        public double Spacing { get; set; }

        public MasonryPanel()
        {
            MinColumnWidth = 340.0;
            MaxColumns = 3;
            Spacing = 14.0;
        }

        private int GetColumnCount(double availableWidth, int visibleCount)
        {
            int maxAllowed = MaxColumns < 1 ? 1 : MaxColumns;
            if (visibleCount > 0 && visibleCount < maxAllowed)
                maxAllowed = visibleCount;
            if (double.IsInfinity(availableWidth) || double.IsNaN(availableWidth) || availableWidth <= 0)
                return maxAllowed;
            double step = (MinColumnWidth > 1.0 ? MinColumnWidth : 340.0) + Spacing;
            int cols = (int)Math.Floor((availableWidth + Spacing) / step);
            if (cols < 1) cols = 1;
            if (cols > maxAllowed) cols = maxAllowed;
            return cols;
        }

        private static int FindShortestColumn(double[] heights)
        {
            int best = 0;
            double bestVal = heights[0];
            for (int i = 1; i < heights.Length; i++)
            {
                if (heights[i] < bestVal) { bestVal = heights[i]; best = i; }
            }
            return best;
        }

        private static double FindMaxHeight(double[] heights)
        {
            double maxVal = 0.0;
            for (int i = 0; i < heights.Length; i++)
                if (heights[i] > maxVal) maxVal = heights[i];
            return maxVal;
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            int visibleCount = 0;
            for (int i = 0; i < InternalChildren.Count; i++)
                if (InternalChildren[i].Visibility != Visibility.Collapsed) visibleCount++;

            int cols = GetColumnCount(availableSize.Width, visibleCount);
            bool infW = double.IsInfinity(availableSize.Width) || double.IsNaN(availableSize.Width);
            double colWidth = infW ? MinColumnWidth : Math.Floor((availableSize.Width - Spacing * (cols - 1)) / cols);
            if (colWidth < 120.0) colWidth = 120.0;

            double[] colHeights = new double[cols];
            for (int i = 0; i < InternalChildren.Count; i++)
            {
                UIElement child = InternalChildren[i];
                if (child.Visibility == Visibility.Collapsed) continue;
                child.Measure(new Size(colWidth, double.PositiveInfinity));
                int shortest = FindShortestColumn(colHeights);
                if (colHeights[shortest] > 0.0) colHeights[shortest] += Spacing;
                colHeights[shortest] += child.DesiredSize.Height;
            }

            double totalW = infW ? cols * colWidth + Spacing * (cols - 1) : availableSize.Width;
            return new Size(totalW, FindMaxHeight(colHeights));
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            int visibleCount = 0;
            for (int i = 0; i < InternalChildren.Count; i++)
                if (InternalChildren[i].Visibility != Visibility.Collapsed) visibleCount++;

            int cols = GetColumnCount(finalSize.Width, visibleCount);
            double colWidth = Math.Floor((finalSize.Width - Spacing * (cols - 1)) / cols);
            if (colWidth < 120.0) colWidth = 120.0;

            var colItems = new List<UIElement>[cols];
            for (int c = 0; c < cols; c++) colItems[c] = new List<UIElement>();

            double[] colHeights = new double[cols];
            for (int i = 0; i < InternalChildren.Count; i++)
            {
                UIElement child = InternalChildren[i];
                if (child.Visibility == Visibility.Collapsed) continue;
                int shortest = FindShortestColumn(colHeights);
                if (colHeights[shortest] > 0.0) colHeights[shortest] += Spacing;
                colHeights[shortest] += child.DesiredSize.Height;
                colItems[shortest].Add(child);
            }

            double maxColHeight = FindMaxHeight(colHeights);
            double targetHeight = maxColHeight;
            if (!double.IsInfinity(finalSize.Height) && !double.IsNaN(finalSize.Height) && finalSize.Height > targetHeight)
                targetHeight = finalSize.Height;

            for (int c = 0; c < cols; c++)
            {
                List<UIElement> list = colItems[c];
                if (list.Count == 0) continue;
                double x = c * (colWidth + Spacing);
                double y = 0.0;
                double extra = targetHeight - colHeights[c];
                if (extra < 0.0) extra = 0.0;

                for (int k = 0; k < list.Count; k++)
                {
                    UIElement child = list[k];
                    double h = child.DesiredSize.Height;
                    if (k == list.Count - 1) h += extra;
                    child.Arrange(new Rect(x, y, colWidth, h));
                    y += h + Spacing;
                }
            }

            return new Size(finalSize.Width, targetHeight);
        }
    }

    private static MasonryPanel ConvertContainerToMasonry(FrameworkElement container, double minColumnWidth = 340.0, int maxColumns = 3, double spacing = 14.0)
    {
        if (container == null) return null;
        Panel sourcePanel = container as Panel;
        ScrollViewer targetSv = container as ScrollViewer;
        if (targetSv != null)
            sourcePanel = targetSv.Content as Panel;
        if (sourcePanel == null) return null;

        var rawItems = new List<UIElement>();
        for (int i = 0; i < sourcePanel.Children.Count; i++)
            rawItems.Add(sourcePanel.Children[i]);
        sourcePanel.Children.Clear();

        var cards = new List<UIElement>();
        for (int i = 0; i < rawItems.Count; i++)
        {
            StackPanel sp = rawItems[i] as StackPanel;
            if (sp != null && sp.Children.Count > 0)
            {
                bool allBorders = true;
                for (int j = 0; j < sp.Children.Count; j++)
                    if (!(sp.Children[j] is Border)) { allBorders = false; break; }
                if (allBorders)
                {
                    var sub = new List<UIElement>();
                    for (int j = 0; j < sp.Children.Count; j++) sub.Add(sp.Children[j]);
                    sp.Children.Clear();
                    cards.AddRange(sub);
                    continue;
                }
            }
            cards.Add(rawItems[i]);
        }

        var masonry = new MasonryPanel
        {
            MinColumnWidth = minColumnWidth,
            MaxColumns = maxColumns,
            Spacing = spacing,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Margin = new Thickness(0, 0, 4, 8)
        };

        for (int i = 0; i < cards.Count; i++)
        {
            FrameworkElement fe = cards[i] as FrameworkElement;
            if (fe != null)
            {
                fe.Width = double.NaN;
                fe.VerticalAlignment = VerticalAlignment.Stretch;
                fe.Margin = new Thickness(0);
            }
            masonry.Children.Add(cards[i]);
        }

        if (targetSv != null)
        {
            targetSv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            targetSv.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            targetSv.Content = masonry;
            return masonry;
        }

        Grid hostGrid = container as Grid;
        if (hostGrid != null)
        {
            hostGrid.ColumnDefinitions.Clear();
            hostGrid.RowDefinitions.Clear();
            var sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = masonry
            };
            hostGrid.Children.Add(sv);
        }
        return masonry;
    }
}
