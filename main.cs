using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    // =========================================================================
    // PROJECT & UPDATE CONSTANTS
    // =========================================================================
    private const string ScriptVersion = "1.2.0";
    private const string GitHubRepoOwner = "neoshadow02";
    private const string GitHubRepoName = "sbot_giveaway";
    private const string GitHubRepoUrl = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName;
    private const string GitHubLatestReleaseUrl = "https://api.github.com/repos/" + GitHubRepoOwner + "/" + GitHubRepoName + "/releases/latest";
    private const string GitHubReleasesFallbackUrl = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/releases/latest";
    private const string GitHubReleaseUrlPrefix = "https://github.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/";
    private const string GitHubRawFileUrlTemplate = "https://raw.githubusercontent.com/" + GitHubRepoOwner + "/" + GitHubRepoName + "/{0}/{1}";

    private const string GlobalPrefix = "GIVEAWAY_";
    private const string LogTag = "[Giveaway]";
    private const string PluginsRootFolderName = "plugins";
    private const string PluginUpdatesFolderName = "updates";
    private const string PluginUpdatesVersionFolderName = "version";
    private const string PluginDataFolderName = "data";
    private const string PluginReadmeLinkFileName = "readme.lnk";
    private const string PluginReadmeUrlFallbackFileName = "readme.url";
    private const string GitHubTokenFileName = "github_token.txt";
    private const string GitHubTokenEnvVar = "SBOT_GIVEAWAY_GITHUB_TOKEN";
    private const string StreamElementsJwtFileName = "streamelements_jwt.txt";
    private const string StreamElementsJwtEnvVar = "SBOT_GIVEAWAY_SE_JWT";
    private const string StreamElementsApiHost = "api.streamelements.com";
    private const string DefaultTickTimerName = "Giveaway Tick Timer";
    private const string DefaultTickTimerId = "d7a807d4-37f7-5b15-9942-34a1c3f90b10";

    private const int UpdateCheckIntervalHours = 24;
    private const int ManualUpdateCooldownSeconds = 15;
    private const int UpdateCheckTimeoutMs = 3000;
    private const int UpdateDownloadTimeoutMs = 10000;
    private const int StreamElementsTimeoutMs = 5000;
    private const int MaxChatMessageLength = 490;
    private const int MaxReleaseJsonBytes = 512 * 1024;             // 512 KB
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

    // Standard updater globals
    private const string VarCheckForUpdates = GlobalPrefix + "giveawayCheckForUpdates";
    private const string VarUpdateNotifyChat = GlobalPrefix + "giveawayUpdateNotifyChat";
    private const string VarScriptVersion = GlobalPrefix + "script_version";
    private const string VarLatestVersion = GlobalPrefix + "latest_version";
    private const string VarUpdateAvailable = GlobalPrefix + "update_available";
    private const string VarLastUpdateCheckIso = GlobalPrefix + "last_update_check_iso";
    private const string VarLastManualUpdateIso = GlobalPrefix + "last_manual_update_iso";

    // =========================================================================
    // RUNTIME LOCKS, REGEXES & IN-FLIGHT GUARDS
    // =========================================================================
    private static readonly object StateLock = new object();
    private static readonly Dictionary<string, bool> InFlightPurchases = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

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
    private class MultirankEntry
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
        public string Prize { get; set; }
        public string JoinCommand { get; set; }
        public string ClaimCommand { get; set; }
        public bool RequireClaim { get; set; }
        public int ClaimTimeoutSec { get; set; }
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
            string lang = GetLanguage();
            SyncSettingsFromArgs(lang);
            SetVar(VarScriptVersion, ScriptVersion);
            CPH.LogInfo($"{LogTag} Initialized v{ScriptVersion} (Language: {lang}).");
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
            CPH.LogInfo($"{LogTag} v{ScriptVersion} HandleGiveawayCommand: resolved='{SanitizeLogText(rawInput)}' (tokens={tokens.Length}, argsCount={(_threadArgs != null ? _threadArgs.Count : -1)})");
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

                case "update":
                    return CheckUpdateManual();

                case "getupdate":
                case "downloadupdate":
                    ParseUpdateDownloadFlags(rest, out bool forceDl, out bool fullDl);
                    HandleGetUpdateCommand(lang, forceDl, fullDl);
                    return true;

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
                Prize = prize,
                JoinCommand = joinCmd,
                ClaimCommand = claimCmd,
                RequireClaim = reqClaim,
                ClaimTimeoutSec = claimTimeout,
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
            CPH.SetGlobalVar(VarOverlayVisible, true, true);
        }

        BroadcastStateEvent("GIVEAWAY_STATE", state, lang);

        string templateKey = state.TicketCost > 0 ? "langMsgOpened" : "langMsgOpenedFree";
        string timeText = durationMin > 0 ? FormatDurationShort(durationMin * 60) : "∞";
        SafeSendMessage(Msg(templateKey, lang)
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

            // 1. Check giveaway state & deadline
            GiveawayState snapshot;
            int existingTickets = 0;
            lock (StateLock)
            {
                snapshot = LoadStateUnsafe();
                if (snapshot.Status != "OPEN")
                {
                    SafeSendMessage(Msg("langMsgNotOpen", lang).Replace("%user%", safeDisplay));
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

        bool autoDraw = IsConfigBoolTrue("giveawayAutoDrawOnClose", VarAutoDrawOnClose, true);
        int autoHideSec = GetConfigInt("giveawayOverlayAutoHideSec", VarOverlayAutoHideSec, 30, 0, 3600);
        GiveawayState state;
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
        CPH.SetGlobalVar(VarOverlayVisible, true, true);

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
        CPH.SetGlobalVar(VarOverlayVisible, false, true);
        BroadcastHideEvent(lang);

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
        CPH.SetGlobalVar(VarOverlayVisible, false, true);
        BroadcastHideEvent(lang);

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
                CPH.SetGlobalVar(VarOverlayVisible, false, true);
                BroadcastHideEvent(lang);
                return true;
            }

            if (shouldClaimTimeout && expiredWinner != null)
            {
                bool autoReroll = IsConfigBoolTrue("giveawayAutoRerollOnClaimTimeout", VarAutoRerollOnClaimTimeout, false);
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

        CPH.SetGlobalVar(VarOverlayVisible, visible, true);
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
        try
        {
            string dataDir = GetDataDirectory();
            if (!string.IsNullOrEmpty(dataDir))
            {
                string jwtPath = Path.Combine(dataDir, StreamElementsJwtFileName);
                if (File.Exists(jwtPath))
                {
                    string cleaned = StripControlChars(File.ReadAllText(jwtPath, Encoding.UTF8)).Trim();
                    if (!string.IsNullOrEmpty(cleaned)) return cleaned;
                }
            }
        }
        catch { }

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
        string actionName = GetConfigString("giveawayWinnerActionName", VarWinnerActionName, "");
        if (string.IsNullOrWhiteSpace(actionName)) return;

        try
        {
            CPH.SetArgument("giveawayWinner", winner.DisplayName);
            CPH.SetArgument("giveawayWinnerLogin", winner.UserLogin);
            CPH.SetArgument("giveawayWinnerId", winner.UserId ?? "");
            CPH.SetArgument("giveawayPrize", state.Prize);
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
    // 09 - GITHUB RELEASES UPDATE CHECKER & 1-CLICK DOWNLOADER (BROADCASTER-ONLY)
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

            RunUpdateCheck(lang, false);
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

            string rawInput = ResolveCommandInput().ToLowerInvariant();
            string[] tokens = rawInput.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length > 0 && (tokens[0] == "get" || tokens[0] == "getupdate" || tokens[0] == "download"))
            {
                ParseUpdateDownloadFlags(rawInput, out bool forceDownload, out bool fullImport);
                HandleGetUpdateCommand(lang, forceDownload, fullImport);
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

            SetVar(VarLastManualUpdateIso, GetUtcNow().ToString("o", CultureInfo.InvariantCulture));
            RunUpdateCheck(lang, true);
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
            ParseUpdateDownloadFlags(ResolveCommandInput(), out bool forceDownload, out bool fullImport);
            HandleGetUpdateCommand(lang, forceDownload, fullImport);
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

    private void ParseUpdateDownloadFlags(string rawInput, out bool forceDownload, out bool fullImport)
    {
        forceDownload = false;
        fullImport = false;
        string cleaned = StripInvisibleChatChars(rawInput, true);
        if (string.IsNullOrWhiteSpace(cleaned)) return;
        string[] parts = cleaned.ToLowerInvariant().Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            string p = parts[i];
            if (p == "force") forceDownload = true;
            else if (p == "full" || p == "all" || p == "init" || p == "initial") fullImport = true;
        }
    }

    private void HandleGetUpdateCommand(string lang, bool forceDownload, bool fullImport = false)
    {
        if (!HasBroadcasterPermission(out string userName))
        {
            SafeSendMessage(Msg("langMsgUpdateDownloadDenied", lang).Replace("%user%", SanitizeUserName(userName)));
            return;
        }

        string cleanLatest = ScriptVersion;
        try
        {
            string json = FetchLatestReleaseJson(GitHubLatestReleaseUrl, UpdateCheckTimeoutMs);
            if (string.IsNullOrEmpty(json))
            {
                CPH.LogWarn($"{LogTag} Update download aborted: could not query GitHub latest release.");
                SafeSendMessage(Msg("langMsgUpdateCheckFailed", lang).Replace("%currentVersion%", ScriptVersion));
                return;
            }

            JObject obj = JObject.Parse(json);
            string tagName = obj["tag_name"] != null ? obj["tag_name"].ToString().Trim() : "";
            string releaseUrl = ValidateReleaseUrl(obj["html_url"] != null ? obj["html_url"].ToString().Trim() : "");

            cleanLatest = NormalizeVersionString(tagName);
            if (!IsSafeTagName(tagName) || !IsSafeCleanVersion(cleanLatest))
            {
                CPH.LogWarn($"{LogTag} Update download aborted: invalid tag_name '{SanitizeLogText(tagName)}'.");
                SafeSendMessage(Msg("langMsgUpdateDownloadFailed", lang)
                    .Replace("%latestVersion%", ScriptVersion)
                    .Replace("%currentVersion%", ScriptVersion));
                return;
            }

            bool updateAvailable = IsNewerVersion(ScriptVersion, cleanLatest);
            SetVar(VarScriptVersion, ScriptVersion);
            SetVar(VarLatestVersion, cleanLatest);
            SetVar(VarUpdateAvailable, updateAvailable ? "true" : "false");
            SetVar(VarLastUpdateCheckIso, GetUtcNow().ToString("o", CultureInfo.InvariantCulture));

            if (!updateAvailable && !forceDownload)
            {
                SafeSendMessage(Msg("langMsgUpdateUpToDate", lang)
                    .Replace("%currentVersion%", ScriptVersion)
                    .Replace("%latestVersion%", cleanLatest)
                    .Replace("%url%", releaseUrl));
                return;
            }

            string targetFileKind = fullImport ? "import" : "update";
            string rawUrl = string.Format(CultureInfo.InvariantCulture, GitHubRawFileUrlTemplate, Uri.EscapeDataString(tagName), targetFileKind + ".sb");
            string importContent = DownloadImportString(rawUrl, UpdateDownloadTimeoutMs);

            if (string.IsNullOrEmpty(importContent) && !fullImport)
            {
                CPH.LogInfo($"{LogTag} No update.sb found for {SanitizeLogText(tagName)}, falling back to full import.sb.");
                targetFileKind = "import";
                rawUrl = string.Format(CultureInfo.InvariantCulture, GitHubRawFileUrlTemplate, Uri.EscapeDataString(tagName), "import.sb");
                importContent = DownloadImportString(rawUrl, UpdateDownloadTimeoutMs);
            }

            if (string.IsNullOrEmpty(importContent))
            {
                CPH.LogError($"{LogTag} Failed to download {targetFileKind}.sb from {SanitizeLogText(rawUrl)}");
                SafeSendMessage(Msg("langMsgUpdateDownloadFailed", lang)
                    .Replace("%latestVersion%", cleanLatest)
                    .Replace("%currentVersion%", ScriptVersion));
                return;
            }

            importContent = importContent.Trim();
            if (!ValidateStreamerBotImportPayload(importContent, out string validationError))
            {
                CPH.LogError($"{LogTag} Downloaded {targetFileKind}.sb failed integrity check: {SanitizeLogText(validationError)}");
                SafeSendMessage(Msg("langMsgUpdateDownloadFailed", lang)
                    .Replace("%latestVersion%", cleanLatest)
                    .Replace("%currentVersion%", ScriptVersion));
                return;
            }

            EnsurePluginDirectoryAndReadmeLink();

            string updatesBaseDir = Path.GetFullPath(GetUpdateOutputDirectory());
            string versionDir = Path.GetFullPath(GetUpdateVersionDirectory(cleanLatest));
            string updatesBasePrefix = updatesBaseDir.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? updatesBaseDir
                : updatesBaseDir + Path.DirectorySeparatorChar;
            if (!versionDir.StartsWith(updatesBasePrefix, StringComparison.OrdinalIgnoreCase))
            {
                CPH.LogError($"{LogTag} Update download aborted: resolved version directory escaped updates directory.");
                SafeSendMessage(Msg("langMsgUpdateDownloadFailed", lang)
                    .Replace("%latestVersion%", cleanLatest)
                    .Replace("%currentVersion%", ScriptVersion));
                return;
            }

            Directory.CreateDirectory(versionDir);
            string fileName = targetFileKind == "update" ? "update.sb" : "import.sb";
            string filePath = Path.GetFullPath(Path.Combine(versionDir, fileName));

            string expectedPrefix = versionDir.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? versionDir
                : versionDir + Path.DirectorySeparatorChar;
            if (!filePath.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase))
            {
                CPH.LogError($"{LogTag} Update download aborted: resolved path escaped version directory.");
                SafeSendMessage(Msg("langMsgUpdateDownloadFailed", lang)
                    .Replace("%latestVersion%", cleanLatest)
                    .Replace("%currentVersion%", ScriptVersion));
                return;
            }

            File.WriteAllText(filePath, importContent, Encoding.ASCII);

            bool copiedToClipboard = TryCopyToClipboard(importContent);
            CPH.LogInfo($"{LogTag} Downloaded v{cleanLatest} {targetFileKind}.sb to '{SanitizeLogText(filePath)}' (clipboard: {copiedToClipboard}).");

            string templateKey = copiedToClipboard ? "langMsgUpdateDownloadSuccess" : "langMsgUpdateDownloadFileOnly";
            SafeSendMessage(Msg(templateKey, lang)
                .Replace("%latestVersion%", cleanLatest)
                .Replace("%currentVersion%", ScriptVersion)
                .Replace("%filePath%", FormatChatSafePath(filePath, false))
                .Replace("%url%", releaseUrl));
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag} Update download error: {SanitizeLogText(ex.Message)}");
            SafeSendMessage(Msg("langMsgUpdateDownloadFailed", lang)
                .Replace("%latestVersion%", cleanLatest)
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

            RunUpdateCheck(lang, false);
        }
        catch (Exception ex)
        {
            CPH.LogWarn($"{LogTag} Scheduled update check skipped: {SanitizeLogText(ex.Message)}");
        }
    }

    private void RunUpdateCheck(string lang, bool isManualCommand)
    {
        SetVar(VarScriptVersion, ScriptVersion);
        SetVar(VarLastUpdateCheckIso, GetUtcNow().ToString("o", CultureInfo.InvariantCulture));

        try
        {
            string json = FetchLatestReleaseJson(GitHubLatestReleaseUrl, UpdateCheckTimeoutMs);
            if (string.IsNullOrEmpty(json))
            {
                CPH.LogWarn($"{LogTag} Update check failed (no response). Current: v{ScriptVersion}");
                if (isManualCommand)
                    SafeSendMessage(Msg("langMsgUpdateCheckFailed", lang).Replace("%currentVersion%", ScriptVersion));
                return;
            }

            JObject obj = JObject.Parse(json);
            string tagName = obj["tag_name"] != null ? obj["tag_name"].ToString().Trim() : "";
            string releaseUrl = ValidateReleaseUrl(obj["html_url"] != null ? obj["html_url"].ToString().Trim() : "");
            string cleanLatest = NormalizeVersionString(tagName);

            if (!IsSafeCleanVersion(cleanLatest))
            {
                CPH.LogWarn($"{LogTag} Invalid tag_name '{SanitizeLogText(tagName)}'.");
                if (isManualCommand)
                    SafeSendMessage(Msg("langMsgUpdateCheckFailed", lang).Replace("%currentVersion%", ScriptVersion));
                return;
            }

            bool updateAvailable = IsNewerVersion(ScriptVersion, cleanLatest);
            SetVar(VarLatestVersion, cleanLatest);
            SetVar(VarUpdateAvailable, updateAvailable ? "true" : "false");

            if (updateAvailable)
            {
                CPH.LogWarn($"{LogTag} Update available! Current: v{ScriptVersion} -> Latest: v{cleanLatest} | {releaseUrl}");
                if (isManualCommand || IsConfigBoolTrue("giveawayUpdateNotifyChat", VarUpdateNotifyChat, true))
                {
                    SafeSendMessage(Msg("langMsgUpdateAvailable", lang)
                        .Replace("%currentVersion%", ScriptVersion)
                        .Replace("%latestVersion%", cleanLatest)
                        .Replace("%url%", releaseUrl));
                }
            }
            else
            {
                CPH.LogInfo($"{LogTag} Up to date (v{ScriptVersion}, latest: v{cleanLatest}).");
                if (isManualCommand)
                {
                    SafeSendMessage(Msg("langMsgUpdateUpToDate", lang)
                        .Replace("%currentVersion%", ScriptVersion)
                        .Replace("%latestVersion%", cleanLatest)
                        .Replace("%url%", releaseUrl));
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

    protected virtual string DownloadImportString(string rawUrl, int timeoutMs)
    {
        return HttpGetBounded(rawUrl, "raw.githubusercontent.com", "text/plain", timeoutMs, MaxImportDownloadBytes);
    }

    protected virtual string GetPluginRootDirectory()
    {
        return Path.Combine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, PluginsRootFolderName), GitHubRepoName);
    }

    protected virtual string GetUpdateOutputDirectory()
    {
        return Path.Combine(GetPluginRootDirectory(), PluginUpdatesFolderName);
    }

    protected virtual string GetUpdateVersionDirectory(string cleanVersion)
    {
        return Path.Combine(Path.Combine(GetUpdateOutputDirectory(), PluginUpdatesVersionFolderName), cleanVersion);
    }

    protected virtual string GetDataDirectory()
    {
        return Path.Combine(GetPluginRootDirectory(), PluginDataFolderName);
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
        try
        {
            string dataDir = GetDataDirectory();
            if (!string.IsNullOrEmpty(dataDir))
            {
                string tokenPath = Path.Combine(dataDir, GitHubTokenFileName);
                if (File.Exists(tokenPath))
                {
                    string cleaned = StripControlChars(File.ReadAllText(tokenPath, Encoding.UTF8)).Trim();
                    if (!string.IsNullOrEmpty(cleaned)) return cleaned;
                }
            }
        }
        catch { }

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
        return Version.TryParse(NormalizeVersionString(currentRaw), out Version cur) &&
               Version.TryParse(NormalizeVersionString(latestRaw), out Version lat) &&
               lat > cur;
    }

    private string FormatChatSafePath(string fullPath, bool isDirectory)
    {
        if (string.IsNullOrWhiteSpace(fullPath)) return isDirectory ? ".\\" : "";
        try
        {
            string normalizedTarget = Path.GetFullPath(fullPath).TrimEnd('\\', '/');
            string baseDirRaw = AppDomain.CurrentDomain.BaseDirectory;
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
        string globalLang = GetGlobalStringRaw(VarLanguage);
        return !string.IsNullOrEmpty(globalLang) ? NormalizeLanguage(globalLang) : "de";
    }

    private string NormalizeLanguage(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "de";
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
            default: return "de";
        }
    }

    private void SyncSettingsFromArgs(string lang)
    {
        string normalized = NormalizeLanguage(lang);
        SetVar(VarLanguage, normalized);

        // Sync config args into persistent globals when Settings - Config was loaded
        SyncArgIfPresent("giveawayDefaultPrize", VarDefaultPrize);
        SyncArgIfPresent("giveawayDefaultDurationMin", VarDefaultDurationMin);
        SyncArgIfPresent("giveawayAutoDrawOnClose", VarAutoDrawOnClose);
        SyncArgIfPresent("giveawayDrawDurationMs", VarDrawDurationMs);
        SyncArgIfPresent("giveawayOverlayAutoShow", VarOverlayAutoShow);
        SyncArgIfPresent("giveawayOverlayAutoHideSec", VarOverlayAutoHideSec);
        SyncArgIfPresent("giveawayWinnerActionName", VarWinnerActionName);
        SyncArgIfPresent("giveawayJoinCommand", VarJoinCommand);
        SyncArgIfPresent("giveawayTickTimerId", VarTickTimerId);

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
            string savedVal = GetGlobalStringPreserveSpaces(GlobalPrefix + key);
            if (!string.IsNullOrEmpty(savedVal))
                return savedVal;

            return GetBuiltInMessage(key, "de");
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
            default: return GetMessagesDe(key);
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
}
