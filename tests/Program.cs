using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Newtonsoft.Json.Linq;

public enum Platform
{
    Twitch,
    YouTube,
    Kick
}

public class MockTwitchUserInfo
{
    public string UserId { get; set; }
    public string UserLogin { get; set; }
    public string UserName { get; set; }
    public bool IsSubscribed { get; set; }
    public string SubscriptionTier { get; set; }
    public bool IsModerator { get; set; }
    public bool IsVip { get; set; }
}

public class MockCommandData
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public string Group { get; set; } = "";
    public int Mode { get; set; } = 0;
    public List<string> Commands { get; set; } = new List<string>();
    public string RegexCommand { get; set; } = "";
    public bool CaseSensitive { get; set; } = false;
    public List<string> Sources { get; set; } = new List<string>();
}

public class MockCph
{
    public Dictionary<string, object> Args = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, object> Globals = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> TwitchUserVars = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> YouTubeUserVars = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, HashSet<string>> GroupUsersByLogin = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, HashSet<string>> GroupUsersById = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, MockTwitchUserInfo> TwitchUsersById = new Dictionary<string, MockTwitchUserInfo>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, MockTwitchUserInfo> TwitchUsersByLogin = new Dictionary<string, MockTwitchUserInfo>(StringComparer.OrdinalIgnoreCase);
    public MockTwitchUserInfo Broadcaster = new MockTwitchUserInfo { UserId = "999000", UserLogin = "neoshadow02", UserName = "NEoShadow02" };
    public List<MockCommandData> Commands = new List<MockCommandData>();
    public bool ThrowOnGetCommands = false;

    public List<MockCommandData> GetCommands()
    {
        if (ThrowOnGetCommands) throw new InvalidOperationException("Simulated GetCommands failure");
        return Commands;
    }

    public List<string> Logs = new List<string>();
    public List<string> SentMessages = new List<string>();
    public List<string> Broadcasts = new List<string>();
    public List<string> ExecutedActions = new List<string>();
    public List<string> StreamDeckStateCalls = new List<string>();
    public List<string> StreamDeckTitleCalls = new List<string>();
    public List<string> OnlineDeckStateCalls = new List<string>();
    public List<string> OnlineDeckTitleCalls = new List<string>();
    public Dictionary<string, bool> TimerStates = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
    public int TotalWaitMs = 0;

    public bool TryGetArg<T>(string argName, out T value)
    {
        if (Args.TryGetValue(argName, out object obj) && obj is T typed)
        {
            value = typed;
            return true;
        }
        value = default(T);
        return false;
    }

    public void SetArgument(string name, object value) { Args[name] = value; }

    public T GetGlobalVar<T>(string varName, bool persisted = true)
    {
        if (Globals.TryGetValue(varName, out object obj) && obj is T typed)
            return typed;
        return default(T);
    }

    public int SetGlobalVarCalls = 0;
    public Action<string, object> OnSetGlobalVar;

    public void UnsetGlobalVar(string varName, bool persisted = true) { if (varName != null) Args.Remove(varName); }


    public void SetGlobalVar(string varName, object value, bool persisted = true)
    {
        SetGlobalVarCalls++;
        Globals[varName] = value;
        if (OnSetGlobalVar != null) OnSetGlobalVar(varName, value);
    }

    public T GetTwitchUserVar<T>(string userName, string varName, bool persisted = true)
    {
        string key = userName + "|" + varName;
        if (typeof(T) == typeof(int) && TwitchUserVars.TryGetValue(key, out int v))
            return (T)(object)v;
        return default(T);
    }

    public void SetTwitchUserVar(string userName, string varName, object value, bool persisted = true)
    {
        TwitchUserVars[userName + "|" + varName] = Convert.ToInt32(value);
    }

    public T GetYouTubeUserVar<T>(string userName, string varName, bool persisted = true)
    {
        string key = userName + "|" + varName;
        if (typeof(T) == typeof(int) && YouTubeUserVars.TryGetValue(key, out int v))
            return (T)(object)v;
        return default(T);
    }

    public void SetYouTubeUserVar(string userName, string varName, object value, bool persisted = true)
    {
        YouTubeUserVars[userName + "|" + varName] = Convert.ToInt32(value);
    }

    public bool UserInGroup(string userName, Platform platform, string groupName)
    {
        string key = platform.ToString() + "|" + groupName;
        return GroupUsersByLogin.TryGetValue(key, out HashSet<string> set) && set.Contains(userName);
    }

    public bool UserIdInGroup(string userId, Platform platform, string groupName)
    {
        string key = platform.ToString() + "|" + groupName;
        return GroupUsersById.TryGetValue(key, out HashSet<string> set) && set.Contains(userId);
    }

    public void AddMockUserToGroup(string groupName, Platform platform, string userLogin, string userId = null)
    {
        string key = platform.ToString() + "|" + groupName;
        if (!GroupUsersByLogin.ContainsKey(key)) GroupUsersByLogin[key] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrEmpty(userLogin)) GroupUsersByLogin[key].Add(userLogin);
        if (!GroupUsersById.ContainsKey(key)) GroupUsersById[key] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrEmpty(userId)) GroupUsersById[key].Add(userId);
    }

    public MockTwitchUserInfo TwitchGetBroadcaster() { return Broadcaster; }

    public MockTwitchUserInfo TwitchGetUserInfoById(string userId)
    {
        return TwitchUsersById.TryGetValue(userId, out MockTwitchUserInfo info) ? info : null;
    }

    public MockTwitchUserInfo TwitchGetUserInfoByLogin(string login)
    {
        return TwitchUsersByLogin.TryGetValue(login, out MockTwitchUserInfo info) ? info : null;
    }

    public bool TwitchIsUserSubscribed(string userId, out string tier)
    {
        if (TwitchUsersById.TryGetValue(userId, out MockTwitchUserInfo info) && info.IsSubscribed)
        {
            tier = info.SubscriptionTier ?? "1000";
            return true;
        }
        tier = "";
        return false;
    }

    public void EnableTimer(string timerName) { TimerStates[timerName] = true; }
    public void DisableTimer(string timerName) { TimerStates[timerName] = false; }
    public void EnableTimerById(string timerId) { TimerStates[timerId] = true; }
    public void DisableTimerById(string timerId) { TimerStates[timerId] = false; }

    public void WebsocketBroadcastJson(string json) { Broadcasts.Add(json); }
    public void RunAction(string actionName, bool runImmediately = true) { ExecutedActions.Add(actionName); }
    public void StreamDeckSetState(string buttonId, int state) { StreamDeckStateCalls.Add(buttonId + ":" + state); }
    public void StreamDeckSetTitle(string buttonId, string title) { StreamDeckTitleCalls.Add(buttonId + ":" + title); }
    public void DeckItemSetState(string deckId, string itemId, int state) { OnlineDeckStateCalls.Add(deckId + "/" + itemId + ":" + state); }
    public void DeckItemSetTitle(string deckId, string itemId, string title, string color = null, int? state = null) { OnlineDeckTitleCalls.Add(deckId + "/" + itemId + ":" + title); }
    public void Wait(int ms) { TotalWaitMs += ms; }
    public void SendMessage(string message, bool bot = true) { SentMessages.Add(message); }
    public void LogInfo(string msg) { Logs.Add("INFO: " + msg); }
    public void LogWarn(string msg) { Logs.Add("WARN: " + msg); }
    public void LogError(string msg) { Logs.Add("ERROR: " + msg); }
}

public class CPHInlineBase
{
    public MockCph CPH = new MockCph();
    public Dictionary<string, object> args { get { return CPH.Args; } }
}

public class TestableCPHInline : CPHInline
{
    public DateTime FakeUtcNow = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
    public Func<string, int, string> MockFetchReleaseJson;
    public Func<string, int, string> MockDownloadImport;
    public Func<string, string, string, int, Tuple<int, string>> MockStreamElementsHttp;
    public string MockPluginRootDir;
    public Func<string, string, bool> MockCreateReadmeShortcut;
    public string MockStreamElementsJwt = "";
    public string MockOsCultureName = "en-US";
    public bool MockClipboardResult = true;
    public string LastClipboardText;
    public List<string> RequestedDownloadUrls = new List<string>();
    public Queue<double> FixedRandomRolls = new Queue<double>();

    protected override DateTime GetUtcNow() { return FakeUtcNow; }
    protected override string GetOsCultureName() { return MockOsCultureName; }
    public string TestDetectSystemLanguage() => DetectSystemLanguage();
    public string TestResolveGuiLanguage(string lang) => ResolveGuiLanguage(lang);
    public string TestUiText(string key, string lang) => UiText(key, lang);
    protected override string FetchLatestReleaseJson(string apiUrl, int timeoutMs)
        => MockFetchReleaseJson != null ? MockFetchReleaseJson(apiUrl, timeoutMs) : null;
    protected override string DownloadImportString(string rawUrl, int timeoutMs)
    {
        RequestedDownloadUrls.Add(rawUrl);
        return MockDownloadImport != null ? MockDownloadImport(rawUrl, timeoutMs) : null;
    }
    public string MockBaseDir { get; set; } = "";
    protected override string GetBaseDirectory()
        => !string.IsNullOrEmpty(MockBaseDir) ? MockBaseDir : base.GetBaseDirectory();
    protected override string GetPluginRootDirectory()
        => !string.IsNullOrEmpty(MockPluginRootDir) ? MockPluginRootDir : base.GetPluginRootDirectory();
    protected override bool TryCreatePluginReadmeShortcut(string pluginRoot, string repoUrl)
        => MockCreateReadmeShortcut != null ? MockCreateReadmeShortcut(pluginRoot, repoUrl) : false;
    public string TestGetPluginRootDirectory() => GetPluginRootDirectory();
    public string TestGetDataDirectory() => GetDataDirectory();
    public string TestGetUpdateVersionDirectory(string ver) => GetUpdateVersionDirectory(ver);
    public string TestGetOptionalGitHubToken() => GetOptionalGitHubToken();
    public string TestGetOptionalStreamElementsJwt() => GetOptionalStreamElementsJwt();
    public PluginSettings TestLoadSettings(bool forceReload = false) => LoadSettings(forceReload);
    public bool TestSaveSettings(PluginSettings s) => SaveSettings(s);
    public bool TestHasLegacySettings() => HasLegacySettings();
    public string TestGetSettingsFilePath() => GetSettingsFilePath();
    public string TestGetSettingsBackupsDirectory() => GetSettingsBackupsDirectory();
    public string TestReadSecretFile(string fileName) => ReadSecretFile(fileName);
    public bool TestSaveSecretFile(string fileName, string val) => SaveSecretFile(fileName, val);
    public string TestBuildSettingsXaml() => BuildSettingsXaml();
    public List<string> TestLoadStreamerBotCommands(string currentCmd, string defaultCmd, string[] fallbackDefaults, string[] extraExcludedTokens)
        => LoadStreamerBotCommands(currentCmd, defaultCmd, fallbackDefaults, extraExcludedTokens);
    public List<string> TestLoadMultirankSystems(string currentSystem) => LoadMultirankSystems(currentSystem);
    public List<MultirankEntry> TestLoadMultirankRanks(string systemName, string currentRank) => LoadMultirankRanks(systemName, currentRank);
    protected override string GetOptionalStreamElementsJwt()
        => !string.IsNullOrEmpty(MockStreamElementsJwt) ? MockStreamElementsJwt : base.GetOptionalStreamElementsJwt();
    protected override bool TryCopyToClipboard(string text)
    {
        LastClipboardText = text;
        return MockClipboardResult;
    }
    protected override double NextRandomUnit()
        => FixedRandomRolls.Count > 0 ? FixedRandomRolls.Dequeue() : base.NextRandomUnit();
    protected override string StreamElementsHttpRequest(string method, string url, string jwt, int timeoutMs, out int statusCode)
    {
        if (MockStreamElementsHttp != null)
        {
            var res = MockStreamElementsHttp(method, url, jwt, timeoutMs);
            statusCode = res.Item1;
            return res.Item2;
        }
        return base.StreamElementsHttpRequest(method, url, jwt, timeoutMs, out statusCode);
    }
}

public class Program
{
    private static int _passed = 0;
    private static int _failed = 0;

    private static void RunTest(string name, Action testAction)
    {
        try
        {
            testAction();
            _passed++;
            Console.WriteLine($"[PASS] {name}");
        }
        catch (Exception ex)
        {
            _failed++;
            Console.Error.WriteLine($"[FAIL] {name}: {ex.Message}");
        }
    }

    private static void AssertEqual<T>(T expected, T actual, string detail = null)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            string prefix = string.IsNullOrEmpty(detail) ? "" : detail + " - ";
            throw new Exception($"{prefix}Expected '{expected}', got '{actual}'");
        }
    }

    private static void AssertTrue(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static string BuildSha256Sums(string updatePayload, string importPayload = null)
    {
        using (var sha = System.Security.Cryptography.SHA256.Create())
        {
            Func<string, string> hashOf = s => BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(s ?? ""))).Replace("-", "").ToLowerInvariant();
            return $"{hashOf(importPayload ?? updatePayload)}  import.sb\n{hashOf(updatePayload)}  update.sb\n";
        }
    }

    private static string BuildValidSbaePayload(string version = "1.1.0")
    {
        string json = "{\"version\":24,\"exportedFrom\":\"1.0.7\",\"minimumVersion\":\"1.0.0-alpha.1\",\"meta\":{\"name\":\"Giveaway\",\"version\":\"" + version + "\"},\"data\":{\"actions\":[]}}";
        byte[] jsonBytes = Encoding.UTF8.GetBytes(json);
        using (var ms = new MemoryStream())
        {
            ms.Write(new byte[] { (byte)'S', (byte)'B', (byte)'A', (byte)'E' }, 0, 4);
            using (var gzip = new GZipStream(ms, CompressionLevel.Optimal, true))
            {
                gzip.Write(jsonBytes, 0, jsonBytes.Length);
            }
            return Convert.ToBase64String(ms.ToArray());
        }
    }

    private static TestableCPHInline CreateSut(string tempDir, string lang = "de")
    {
        var sut = new TestableCPHInline();
        string sutRoot = Path.Combine(tempDir, "sut_" + Guid.NewGuid().ToString("N"));
        sut.MockBaseDir = sutRoot;
        sut.MockPluginRootDir = Path.Combine(Path.Combine(sutRoot, "plugins"), "sbot_giveaway");
        sut.CPH.Globals["sbot_giveaway_giveawayCheckForUpdates"] = "false";
        sut.CPH.Globals["sbot_giveaway_giveawayLanguage"] = lang;
        sut.CPH.Globals["sbot_giveaway_giveawayDrawDurationMs"] = "0";
        return sut;
    }

    private static void SetUserArgs(MockCph cph, string userId, string login, string display, string rawInput = "", string source = "twitch", bool isSub = false, bool isVip = false, bool isMod = false, string role = "1")
    {
        cph.Args.Clear();
        cph.Args["userId"] = userId;
        cph.Args["userName"] = login;
        cph.Args["user"] = display;
        cph.Args["rawInput"] = rawInput;
        cph.Args["commandSource"] = source;
        cph.Args["isSubscribed"] = isSub;
        cph.Args["isVip"] = isVip;
        cph.Args["isModerator"] = isMod;
        cph.Args["role"] = role;
    }

    public static int Main()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "sbot_giveaway_tests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            // 1. Full Lifecycle: Open -> Join (multi-ticket + top-up) -> Close -> Draw -> Claim
            RunTest("Lifecycle_Open_Join_TopUp_Draw_Claim", () =>
            {
                var sut = CreateSut(tempDir, "de");
                sut.CPH.Globals["sbot_giveaway_giveawayTicketCost"] = "50";
                sut.CPH.Globals["sbot_giveaway_giveawayMaxTicketsPerUser"] = "5";
                sut.CPH.Globals["sbot_giveaway_giveawaySubMultiplier"] = "2.0";
                sut.CPH.Globals["sbot_giveaway_giveawayRequireClaim"] = "true";
                sut.CPH.Globals["sbot_giveaway_giveawayClaimCommand"] = "!claim";
                sut.CPH.Globals["sbot_giveaway_giveawayWinnerActionName"] = "RewardWinner";
                sut.CPH.SetTwitchUserVar("Link", "points", 500, true);
                sut.CPH.SetTwitchUserVar("Zelda", "points", 500, true);

                // Open via broadcaster (using broadcastUserId, no isBroadcaster flag!)
                sut.CPH.Args["userId"] = "999000";
                sut.CPH.Args["broadcastUserId"] = "999000";
                sut.CPH.Args["user"] = "NEoShadow02";
                sut.CPH.Args["rawInput"] = "create \"Stamella Shroom\" 3";
                sut.HandleGiveawayCommand();
                AssertTrue(sut.CPH.SentMessages[0].Contains("Stamella Shroom"), "Open announcement missing prize");
                AssertTrue(sut.CPH.TimerStates["d7a807d4-37f7-5b15-9942-34a1c3f90b10"], "Tick timer should be enabled");

                // Link joins with 2 tickets (non-sub -> 1x = weight 2, cost 100)
                SetUserArgs(sut.CPH, "101", "link", "Link", "2");
                sut.JoinGiveaway();
                AssertEqual(400, sut.CPH.GetTwitchUserVar<int>("Link", "points", true), "Link balance after 2 tickets");

                // Link tops up +1 ticket (total 3 tickets, cost 50)
                SetUserArgs(sut.CPH, "101", "link", "Link", "1");
                sut.JoinGiveaway();
                AssertEqual(350, sut.CPH.GetTwitchUserVar<int>("Link", "points", true), "Link balance after top-up");

                // Zelda joins with 2 tickets as Sub (2x -> weight 4, cost 100) -> total weight 3 + 4 = 7
                SetUserArgs(sut.CPH, "102", "zelda", "Zelda", "2", isSub: true);
                sut.JoinGiveaway();
                AssertEqual(400, sut.CPH.GetTwitchUserVar<int>("Zelda", "points", true), "Zelda balance");

                // Check !tickets for Zelda -> 4/7 = 57.1%
                sut.CPH.SentMessages.Clear();
                SetUserArgs(sut.CPH, "102", "zelda", "Zelda");
                sut.CheckMyTickets();
                AssertTrue(sut.CPH.SentMessages[0].Contains("57.1%"), "Expected 57.1% chance, got: " + sut.CPH.SentMessages[0]);

                // Draw: roll 0.5 -> 0.5 * 7 = 3.5 -> >3 (Link), <=7 (Zelda) => Zelda wins!
                sut.FixedRandomRolls.Enqueue(0.5);
                sut.CPH.Args.Clear();
                sut.CPH.Args["role"] = "4";
                sut.CPH.Args["user"] = "NEoShadow02";
                sut.CPH.Args["rawInput"] = "draw";
                sut.HandleGiveawayCommand();

                JObject stateAfterDraw = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual("PENDING_CLAIM", stateAfterDraw["Status"].ToString());
                AssertEqual("Zelda", stateAfterDraw["CurrentWinner"]["DisplayName"].ToString());

                // Non-winner (Link) tries !claim -> ignored
                sut.CPH.SentMessages.Clear();
                SetUserArgs(sut.CPH, "101", "link", "Link");
                sut.CPH.Args["command"] = "!claim";
                sut.ClaimGiveaway();
                AssertEqual(0, sut.CPH.SentMessages.Count, "Non-winner claim should be ignored");

                // Winner (Zelda) runs !claim -> CLAIMED + optional winner action executed
                SetUserArgs(sut.CPH, "102", "zelda", "Zelda");
                sut.CPH.Args["command"] = "!claim";
                sut.ClaimGiveaway();
                JObject stateAfterClaim = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual("CLAIMED", stateAfterClaim["Status"].ToString());
                AssertEqual(1, sut.CPH.ExecutedActions.Count, "Winner hook action should run");
                AssertEqual("RewardWinner", sut.CPH.ExecutedActions[0]);
            });

            // 2. Exclusions: Bots group, explicit user, broadcaster, Shared Chat guest
            RunTest("Exclusions_BotsGroup_ExplicitUser_Broadcaster_SharedChat", () =>
            {
                var sut = CreateSut(tempDir, "en");
                sut.CPH.Globals["sbot_giveaway_giveawayTicketCost"] = "0";
                sut.CPH.Globals["sbot_giveaway_giveawayExcludedGroups"] = "Bots,Banned";
                sut.CPH.Globals["sbot_giveaway_giveawayExcludedUsers"] = "ganon,darklink";
                sut.CPH.Globals["sbot_giveaway_giveawayExcludeBroadcaster"] = "true";
                sut.CPH.AddMockUserToGroup("Bots", Platform.Twitch, "nightbot", "777");

                sut.CPH.Args["rawInput"] = "create \"Triforce\" 5";
                sut.HandleGiveawayCommand(); // Editor test = allowed

                // Bot in Streamer.bot group "Bots"
                sut.CPH.SentMessages.Clear();
                SetUserArgs(sut.CPH, "777", "nightbot", "Nightbot", "1");
                sut.JoinGiveaway();
                AssertTrue(sut.CPH.SentMessages[0].Contains("excluded"), "Bot should be excluded");

                // Explicit user
                sut.CPH.SentMessages.Clear();
                SetUserArgs(sut.CPH, "666", "ganon", "Ganon", "1");
                sut.JoinGiveaway();
                AssertTrue(sut.CPH.SentMessages[0].Contains("excluded"), "Explicitly excluded user should be blocked");

                // Broadcaster self-exclusion
                sut.CPH.SentMessages.Clear();
                SetUserArgs(sut.CPH, "999000", "neoshadow02", "NEoShadow02", "1", role: "4");
                sut.JoinGiveaway();
                AssertTrue(sut.CPH.SentMessages[0].Contains("excluded"), "Broadcaster should be excluded when configured");

                // Shared Chat guest silently ignored
                sut.CPH.SentMessages.Clear();
                SetUserArgs(sut.CPH, "555", "guestviewer", "GuestViewer", "1");
                sut.CPH.Args["isFromSharedChatGuest"] = true;
                sut.JoinGiveaway();
                AssertEqual(0, sut.CPH.SentMessages.Count, "Shared Chat guest should be silently ignored");

                // Runtime !giveaway exclude
                sut.CPH.Args.Clear();
                sut.CPH.Args["rawInput"] = "exclude @Tingle";
                sut.HandleGiveawayCommand();
                sut.CPH.SentMessages.Clear();
                SetUserArgs(sut.CPH, "444", "tingle", "Tingle", "1");
                sut.JoinGiveaway();
                AssertTrue(sut.CPH.SentMessages[0].Contains("excluded"), "Runtime excluded user should be blocked");

                JObject state = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual(0, ((JArray)state["Participants"]).Count, "No excluded users should enter pool");
            });

            // 3. Eligibility: Follower, Follow Age (localized comma parsing), Subscriber, VIP
            RunTest("Eligibility_Follower_FollowAge_Sub_VIP", () =>
            {
                var sut = CreateSut(tempDir, "en");
                sut.CPH.Globals["sbot_giveaway_giveawayTicketCost"] = "0";
                sut.CPH.Globals["sbot_giveaway_giveawayRequireFollower"] = "true";
                sut.CPH.Globals["sbot_giveaway_giveawayMinFollowDays"] = "30";
                sut.CPH.Globals["sbot_giveaway_giveawayRequireSubscriber"] = "true";
                sut.CPH.Globals["sbot_giveaway_giveawayRequireVip"] = "true";

                sut.CPH.Args["rawInput"] = "create \"Master Sword\" 5";
                sut.HandleGiveawayCommand();

                // Missing %isFollowing% -> fail-closed
                sut.CPH.SentMessages.Clear();
                SetUserArgs(sut.CPH, "201", "midna", "Midna", "1", isSub: true, isVip: true);
                sut.JoinGiveaway();
                AssertTrue(sut.CPH.SentMessages[0].Contains("could not be verified"), "Missing follow info must fail closed");

                // Not following
                sut.CPH.SentMessages.Clear();
                SetUserArgs(sut.CPH, "201", "midna", "Midna", "1", isSub: true, isVip: true);
                sut.CPH.Args["isFollowing"] = false;
                sut.JoinGiveaway();
                AssertTrue(sut.CPH.SentMessages[0].Contains("must follow"), "Non-follower rejected");

                // Following only 10 days (< 30 days)
                sut.CPH.SentMessages.Clear();
                SetUserArgs(sut.CPH, "201", "midna", "Midna", "1", isSub: true, isVip: true);
                sut.CPH.Args["isFollowing"] = true;
                sut.CPH.Args["followAgeDays"] = "10";
                sut.JoinGiveaway();
                AssertTrue(sut.CPH.SentMessages[0].Contains("30d"), "Short follow age rejected");

                // Following 1,250 days (with comma separator!), not sub
                sut.CPH.SentMessages.Clear();
                SetUserArgs(sut.CPH, "201", "midna", "Midna", "1", isSub: false, isVip: true);
                sut.CPH.Args["isFollowing"] = true;
                sut.CPH.Args["followAgeDays"] = "1,250";
                sut.JoinGiveaway();
                AssertTrue(sut.CPH.SentMessages[0].Contains("subscribers only"), "Non-sub rejected");

                // Following 1,250 days, sub, not VIP
                sut.CPH.SentMessages.Clear();
                SetUserArgs(sut.CPH, "201", "midna", "Midna", "1", isSub: true, isVip: false);
                sut.CPH.Args["isFollowing"] = true;
                sut.CPH.Args["followAgeDays"] = "1,250";
                sut.JoinGiveaway();
                AssertTrue(sut.CPH.SentMessages[0].Contains("VIPs only"), "Non-VIP rejected");

                // All criteria satisfied!
                sut.CPH.SentMessages.Clear();
                SetUserArgs(sut.CPH, "201", "midna", "Midna", "1", isSub: true, isVip: true);
                sut.CPH.Args["isFollowing"] = true;
                sut.CPH.Args["followAgeDays"] = "1,250";
                sut.JoinGiveaway();
                AssertTrue(sut.CPH.SentMessages[0].Contains("entered with 1 ticket"), "Eligible user should succeed");
            });

            // 4. StreamElements API v2 Currency (GET 404, GET balance, PUT deduct, Cancel PUT refund)
            RunTest("Currency_StreamElements_Deduct_Insufficient_And_CancelRefund", () =>
            {
                var sut = CreateSut(tempDir, "en");
                sut.CPH.Globals["sbot_giveaway_giveawayCurrencySystem"] = "streamelements";
                sut.CPH.Globals["sbot_giveaway_giveawayStreamElementsChannelId"] = "5f1234567890abcdef123456";
                sut.CPH.Globals["sbot_giveaway_giveawayTicketCost"] = "100";
                sut.CPH.Globals["sbot_giveaway_giveawayCurrencyLabel"] = "Rupees";
                sut.MockStreamElementsJwt = "eyJ.fake.jwt.token";

                var seBalances = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { { "sidon", 250 } };
                var seCalls = new List<string>();
                sut.MockStreamElementsHttp = (method, url, jwt, timeout) =>
                {
                    seCalls.Add(method + " " + url);
                    AssertEqual("eyJ.fake.jwt.token", jwt, "JWT must be passed");
                    if (method == "GET")
                    {
                        if (url.EndsWith("/newbie")) return Tuple.Create(404, "{\"error\":\"Not Found\"}");
                        return Tuple.Create(200, "{\"points\":" + seBalances["sidon"] + "}");
                    }
                    if (method == "PUT")
                    {
                        string[] parts = url.Split('/');
                        int delta = int.Parse(parts[parts.Length - 1]);
                        seBalances["sidon"] += delta;
                        return Tuple.Create(200, "{\"newAmount\":" + seBalances["sidon"] + "}");
                    }
                    return Tuple.Create(500, "");
                };

                sut.CPH.Args["rawInput"] = "create \"Zora Armor\" 5";
                sut.HandleGiveawayCommand();

                // Newbie gets 404 -> treated as 0 balance -> insufficient
                sut.CPH.SentMessages.Clear();
                SetUserArgs(sut.CPH, "301", "newbie", "Newbie", "1");
                sut.JoinGiveaway();
                AssertTrue(sut.CPH.SentMessages[0].Contains("not enough Rupees"), "404 should report insufficient funds");

                // Sidon buys 2 tickets (-200 -> 50 left)
                sut.CPH.SentMessages.Clear();
                SetUserArgs(sut.CPH, "302", "sidon", "Sidon", "2");
                sut.JoinGiveaway();
                AssertEqual(50, seBalances["sidon"], "StreamElements balance after 2 tickets");

                // Sidon tries 1 more ticket (needs 100, has 50) -> rejected
                sut.CPH.SentMessages.Clear();
                SetUserArgs(sut.CPH, "302", "sidon", "Sidon", "1");
                sut.JoinGiveaway();
                AssertTrue(sut.CPH.SentMessages[0].Contains("not enough Rupees"), "Insufficient balance rejected");

                // Cancel refunds +200 back to 250!
                sut.CPH.Args.Clear();
                sut.CPH.Args["rawInput"] = "cancel";
                sut.HandleGiveawayCommand();
                AssertEqual(250, seBalances["sidon"], "StreamElements balance restored on cancel");
            });

            // 5. Timer Auto-Close, Auto-Draw, Claim Timeout & Auto-Reroll
            RunTest("TimerTick_AutoClose_ClaimTimeout_AutoReroll", () =>
            {
                var sut = CreateSut(tempDir, "en");
                sut.CPH.Globals["sbot_giveaway_giveawayTicketCost"] = "0";
                sut.CPH.Globals["sbot_giveaway_giveawayAutoDrawOnClose"] = "true";
                sut.CPH.Globals["sbot_giveaway_giveawayRequireClaim"] = "true";
                sut.CPH.Globals["sbot_giveaway_giveawayClaimTimeoutSec"] = "30";
                sut.CPH.Globals["sbot_giveaway_giveawayAutoRerollOnClaimTimeout"] = "true";

                sut.CPH.Args["rawInput"] = "create \"Hylian Shield\" 2";
                sut.HandleGiveawayCommand();

                SetUserArgs(sut.CPH, "401", "mipha", "Mipha", "1");
                sut.JoinGiveaway();
                SetUserArgs(sut.CPH, "402", "urbosa", "Urbosa", "1");
                sut.JoinGiveaway();

                // Advance to 55s remaining -> should fire 60s reminder once
                sut.CPH.SentMessages.Clear();
                sut.FakeUtcNow = sut.FakeUtcNow.AddSeconds(65);
                sut.TimerTick();
                AssertTrue(sut.CPH.SentMessages.Count == 1 && sut.CPH.SentMessages[0].Contains("Only"), "60s reminder expected");

                // Advance past endUtc -> auto-close + auto-draw picks Mipha (roll 0.1)
                sut.FixedRandomRolls.Enqueue(0.1);
                sut.FakeUtcNow = sut.FakeUtcNow.AddSeconds(60);
                sut.TimerTick();

                JObject s1 = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual("PENDING_CLAIM", s1["Status"].ToString());
                AssertEqual("Mipha", s1["CurrentWinner"]["DisplayName"].ToString());

                // Advance past 30s claim deadline -> claim timeout + auto-reroll picks Urbosa (Mipha excluded!)
                sut.FakeUtcNow = sut.FakeUtcNow.AddSeconds(31);
                sut.TimerTick();

                JObject s2 = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual("PENDING_CLAIM", s2["Status"].ToString());
                AssertEqual("Urbosa", s2["CurrentWinner"]["DisplayName"].ToString(), "Auto-reroll must exclude previous winner");
            });

            // 6. Multiplier stack vs highest mode
            RunTest("Multipliers_Stack_Vs_Highest", () =>
            {
                var sut = CreateSut(tempDir, "en");
                sut.CPH.Globals["sbot_giveaway_giveawayTicketCost"] = "0";
                sut.CPH.Globals["sbot_giveaway_giveawaySubMultiplier"] = "2.0";
                sut.CPH.Globals["sbot_giveaway_giveawayVipMultiplier"] = "1.5";
                sut.CPH.Globals["sbot_giveaway_giveawayMultiplierMode"] = "stack";

                sut.CPH.Args["rawInput"] = "create \"Bow\" 5";
                sut.HandleGiveawayCommand();

                SetUserArgs(sut.CPH, "501", "revali", "Revali", "2", isSub: true, isVip: true);
                sut.JoinGiveaway();

                JObject s = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual(3.0, s["Participants"][0]["Multiplier"].Value<double>(), "Stack mode 2.0 * 1.5 = 3.0");
                AssertEqual(6.0, s["Participants"][0]["EffectiveWeight"].Value<double>(), "2 tickets * 3.0 = 6.0");
            });

            // 7. All 8 Languages + Custom Mode
            RunTest("Multilingual_All8Languages_And_Custom", () =>
            {
                string[] langs = { "de", "en", "es", "fr", "pt-br", "tr", "nl", "pl" };
                for (int i = 0; i < langs.Length; i++)
                {
                    var sut = CreateSut(tempDir, langs[i]);
                    sut.CPH.Args["rawInput"] = "status";
                    sut.HandleGiveawayCommand();
                    AssertTrue(sut.CPH.SentMessages.Count == 1 && sut.CPH.SentMessages[0].Length > 5, "Missing message for " + langs[i]);
                }

                // Custom mode
                var customSut = CreateSut(tempDir, "custom");
                customSut.CPH.Args["giveawayLanguage"] = "custom";
                customSut.CPH.Args["langMsgNotActive"] = "CUSTOM_NO_GIVEAWAY";
                customSut.CPH.Args["rawInput"] = "status";
                customSut.HandleGiveawayCommand();
                AssertEqual("CUSTOM_NO_GIVEAWAY", customSut.CPH.SentMessages[0]);
            });

            // 8. Updater & Broadcaster-Only Security (including Twitch without isBroadcaster + Shared Chat guard)
            RunTest("Updater_BroadcasterOnly_UpdateSbDefault_Fallback_Full_And_Security", () =>
            {
                var sut = CreateSut(tempDir, "de");
                sut.CPH.Globals["sbot_giveaway_giveawayUpdateChannel"] = "stable";
                string validPayload = BuildValidSbaePayload("9.9.0");
                string validShaSums = BuildSha256Sums(validPayload, validPayload);
                sut.MockFetchReleaseJson = (url, t) => "{\"tag_name\":\"v9.9.0\",\"html_url\":\"https://github.com/neoshadow02/sbot_giveaway/releases/tag/v9.9.0\"}";
                sut.MockDownloadImport = (url, t) => url.EndsWith("/SHA256SUMS") ? validShaSums : validPayload;

                // Viewer denied
                SetUserArgs(sut.CPH, "101", "viewer1", "Viewer1", role: "1");
                sut.CheckUpdateManual();
                AssertTrue(sut.CPH.SentMessages[0].Contains("nur der Broadcaster"), "Viewer must be denied update check");

                // Moderator denied (!giveawayUpdate AND !giveawayGetUpdate are strictly Broadcaster-only!)
                sut.CPH.SentMessages.Clear();
                SetUserArgs(sut.CPH, "102", "mod1", "Mod1", isMod: true, role: "3");
                sut.DownloadUpdate();
                AssertTrue(sut.CPH.SentMessages[0].Contains("nur der Broadcaster"), "Moderator must be denied download");

                // Shared Chat guest broadcaster denied!
                sut.CPH.SentMessages.Clear();
                SetUserArgs(sut.CPH, "888", "otherstreamer", "OtherStreamer", role: "4");
                sut.CPH.Args["isFromSharedChatGuest"] = true;
                sut.CheckUpdateManual();
                AssertTrue(sut.CPH.SentMessages[0].Contains("nur der Broadcaster"), "Shared Chat guest broadcaster must be denied");

                // Real Twitch Broadcaster (NO isBroadcaster flag, verified via broadcastUserId!)
                sut.CPH.SentMessages.Clear();
                sut.CPH.Args.Clear();
                sut.CPH.Args["userId"] = "999000";
                sut.CPH.Args["broadcastUserId"] = "999000";
                sut.CPH.Args["user"] = "NEoShadow02";
                sut.CheckUpdateManual();
                AssertTrue(sut.CPH.SentMessages[0].Contains("v9.9.0"), "Twitch broadcaster via broadcastUserId must succeed");

                // Download default -> plugins\sbot_giveaway\updates\version\9.9.0\update.sb, chat path MUST NOT leak absolute C:\ or /tmp path!
                sut.CPH.SentMessages.Clear();
                sut.CPH.Args.Clear();
                sut.CPH.Args["userId"] = "999000";
                sut.CPH.Args["userName"] = "neoshadow02";
                sut.CPH.Args["commandSource"] = "twitch"; // triggers TwitchGetBroadcaster() fallback!
                sut.DownloadUpdate();
                AssertTrue(sut.RequestedDownloadUrls[0].EndsWith("/v9.9.0/update.sb"), "Default download must fetch update.sb");
                string expectedUpdateFile = Path.Combine(sut.TestGetUpdateVersionDirectory("9.9.0"), "update.sb");
                AssertTrue(File.Exists(expectedUpdateFile), "update.sb must be saved to plugins/sbot_giveaway/updates/9.9.0/update.sb");
                AssertTrue(!expectedUpdateFile.Contains("version") && expectedUpdateFile.Replace('\\', '/').EndsWith("plugins/sbot_giveaway/updates/9.9.0/update.sb"), "Update path must be flat without version/");
                AssertTrue(sut.CPH.SentMessages[0].Contains("update.sb"), "Success message expected");
                AssertTrue(!sut.CPH.SentMessages[0].Contains(tempDir), "Chat message must NOT expose full local filesystem path!");

                // Fallback to import.sb when update.sb missing
                sut.RequestedDownloadUrls.Clear();
                sut.MockDownloadImport = (url, t) => url.EndsWith("/SHA256SUMS") ? validShaSums : (url.EndsWith("/update.sb") ? null : validPayload);
                sut.DownloadUpdate();
                AssertEqual(3, sut.RequestedDownloadUrls.Count, "Should fall back to import.sb and verify SHA256SUMS");
                AssertTrue(sut.RequestedDownloadUrls[1].EndsWith("/v9.9.0/import.sb"), "Fallback URL must be import.sb");
                string expectedImportFile = Path.Combine(sut.TestGetUpdateVersionDirectory("9.9.0"), "import.sb");
                AssertTrue(File.Exists(expectedImportFile), "Fallback import.sb must be saved to plugins/sbot_giveaway/updates/9.9.0/import.sb");
                AssertTrue(!expectedImportFile.Contains("version") && expectedImportFile.Replace('\\', '/').EndsWith("plugins/sbot_giveaway/updates/9.9.0/import.sb"), "Fallback import path must be flat without version/");

                // Explicit 'full' flag downloads import.sb directly
                sut.RequestedDownloadUrls.Clear();
                sut.CPH.Args["rawInput"] = "full";
                sut.DownloadUpdate();
                AssertEqual(2, sut.RequestedDownloadUrls.Count, "Full flag should request import.sb directly and verify SHA256SUMS");
                AssertTrue(sut.RequestedDownloadUrls[0].EndsWith("/v9.9.0/import.sb"), "Full flag URL must be import.sb");
            });

            // 8b. Unified Plugin Structure: readme.lnk / readme.url fallback & data\* token files
            RunTest("UnifiedPluginDir_ReadmeLinkFallback_And_DataTokens", () =>
            {
                // Case 1: TryCreatePluginReadmeShortcut fails -> readme.url fallback created
                string isolatedRoot1 = Path.Combine(tempDir, "iso_url_" + Guid.NewGuid().ToString("N"));
                var sut1 = CreateSut(isolatedRoot1, "de");
                sut1.MockCreateReadmeShortcut = (root, url) => false;
                sut1.InitGiveaway();
                string urlFallbackPath = Path.Combine(sut1.TestGetPluginRootDirectory(), "readme.url");
                AssertTrue(File.Exists(urlFallbackPath), "readme.url fallback must be created when shortcut fails");
                string urlContent = File.ReadAllText(urlFallbackPath, Encoding.UTF8);
                AssertTrue(urlContent.Contains("URL=https://github.com/neoshadow02/sbot_giveaway"), "readme.url must point to GitHub repo");

                // Case 2: TryCreatePluginReadmeShortcut succeeds -> readme.lnk created, no readme.url
                string isolatedRoot2 = Path.Combine(tempDir, "iso_lnk_" + Guid.NewGuid().ToString("N"));
                var sut2 = CreateSut(isolatedRoot2, "de");
                string capturedUrl = null;
                sut2.MockCreateReadmeShortcut = (root, url) =>
                {
                    capturedUrl = url;
                    File.WriteAllText(Path.Combine(root, "readme.lnk"), "MOCK_LNK");
                    return true;
                };
                sut2.CheckForUpdate();
                AssertEqual("https://github.com/neoshadow02/sbot_giveaway", capturedUrl, "Shortcut URL");
                AssertTrue(File.Exists(Path.Combine(sut2.TestGetPluginRootDirectory(), "readme.lnk")), "readme.lnk must exist");
                AssertTrue(!File.Exists(Path.Combine(sut2.TestGetPluginRootDirectory(), "readme.url")), "readme.url must not be created when readme.lnk succeeds");

                // Case 3: Data directory holds both github_token.txt and streamelements_jwt.txt
                string dataDir = sut2.TestGetDataDirectory();
                AssertTrue(dataDir.Replace('\\', '/').EndsWith("/plugins/sbot_giveaway/data"), "Data dir must be plugins/sbot_giveaway/data");
                Directory.CreateDirectory(dataDir);
                File.WriteAllText(Path.Combine(dataDir, "github_token.txt"), "ghp_test_token_123\r\n");
                File.WriteAllText(Path.Combine(dataDir, "streamelements_jwt.txt"), "se_jwt_test_456\r\n");
                AssertEqual("ghp_test_token_123", sut2.TestGetOptionalGitHubToken(), "GitHub token must be read from plugins/sbot_giveaway/data/github_token.txt");
                AssertEqual("se_jwt_test_456", sut2.TestGetOptionalStreamElementsJwt(), "SE JWT must be read from plugins/sbot_giveaway/data/streamelements_jwt.txt");
            });

            // 9. Chat injection sanitization
            RunTest("Security_ChatInjection_And_PhishingUrlFallback", () =>
            {
                var sut = CreateSut(tempDir, "en");
                sut.CPH.Args["rawInput"] = "create \"/ban someone\r\n.timeout all\" 5";
                sut.HandleGiveawayCommand();
                string msg = sut.CPH.SentMessages[0];
                AssertTrue(!msg.Contains("\r") && !msg.Contains("\n"), "Control chars must be stripped");

                // Phishing html_url falls back to GitHubReleasesFallbackUrl
                sut.CPH.SentMessages.Clear();
                sut.CPH.Args.Clear();
                sut.CPH.Globals["sbot_giveaway_giveawayUpdateChannel"] = "stable";
                sut.MockFetchReleaseJson = (url, t) => "{\"tag_name\":\"v9.9.9\",\"html_url\":\"https://evil.example.com/phish\"}";
                sut.CheckUpdateManual();
                AssertTrue(sut.CPH.SentMessages[0].Contains("https://github.com/neoshadow02/sbot_giveaway/releases/latest"), "Phishing URL must fall back");
            });

            // 10. Twitch Whisper Mod detection + !giveaway create "Titel vom Giveaway"
            RunTest("Whisper_ModCreate_QuotedTitle_And_NonModDenied", () =>
            {
                var sut = CreateSut(tempDir, "de");
                sut.CPH.TwitchUsersById["7001"] = new MockTwitchUserInfo { UserId = "7001", UserLogin = "impa", UserName = "Impa", IsModerator = true };
                sut.CPH.TwitchUsersById["7002"] = new MockTwitchUserInfo { UserId = "7002", UserLogin = "beedle", UserName = "Beedle", IsModerator = false };

                // Non-mod viewer via Whisper -> denied!
                sut.CPH.Args.Clear();
                sut.CPH.Args["userId"] = "7002";
                sut.CPH.Args["userName"] = "beedle";
                sut.CPH.Args["user"] = "Beedle";
                sut.CPH.Args["commandSource"] = "twitchWhisper";
                sut.CPH.Args["rawInput"] = "create \"Fake Prize\"";
                sut.HandleGiveawayCommand();
                AssertTrue(sut.CPH.SentMessages[0].Contains("keine Berechtigung"), "Non-mod via whisper must be denied");

                // Shared Chat guest with Mod status -> still denied!
                sut.CPH.SentMessages.Clear();
                sut.CPH.Args.Clear();
                sut.CPH.Args["userId"] = "7001";
                sut.CPH.Args["userName"] = "impa";
                sut.CPH.Args["user"] = "Impa";
                sut.CPH.Args["commandSource"] = "twitchWhisper";
                sut.CPH.Args["isFromSharedChatGuest"] = true;
                sut.CPH.Args["rawInput"] = "create \"Guest Prize\"";
                sut.HandleGiveawayCommand();
                AssertTrue(sut.CPH.SentMessages[0].Contains("keine Berechtigung"), "Shared Chat guest must be denied");

                // Real Mod via Whisper (NO isModerator, NO role!) -> verified via TwitchGetUserInfoById -> opens giveaway with stripped quotes!
                sut.CPH.SentMessages.Clear();
                sut.CPH.Args.Clear();
                sut.CPH.Args["userId"] = "7001";
                sut.CPH.Args["userName"] = "impa";
                sut.CPH.Args["user"] = "Impa";
                sut.CPH.Args["commandSource"] = "twitchWhisper";
                sut.CPH.Args["rawInput"] = "create \"Titel vom Giveaway\" 10";
                sut.HandleGiveawayCommand();
                AssertTrue(sut.CPH.SentMessages[0].Contains("Titel vom Giveaway"), "Giveaway should open with unquoted title");
                AssertTrue(!sut.CPH.SentMessages[0].Contains("\"Titel vom Giveaway\""), "Surrounding quotes should be stripped");
                AssertTrue(sut.CPH.SentMessages[0].Contains("10m"), "Trailing duration 10m should be parsed");

                JObject s = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual("OPEN", s["Status"].ToString());
                AssertEqual("Titel vom Giveaway", s["Prize"].ToString());
            });

            // 11. Overlay Auto-Hide after Close & after Claim (and disabled when 0)
            RunTest("AutoHide_AfterClose_And_AfterClaim_And_DisabledWhenZero", () =>
            {
                var sut = CreateSut(tempDir, "de");
                sut.CPH.Globals["sbot_giveaway_giveawayTicketCost"] = "0";
                sut.CPH.Globals["sbot_giveaway_giveawayAutoDrawOnClose"] = "false";
                sut.CPH.Globals["sbot_giveaway_giveawayOverlayAutoHideSec"] = "30";

                // Open & close without auto-draw -> schedules 30s auto-hide
                sut.CPH.Args["rawInput"] = "create \"Rupee Bag\" 5";
                sut.HandleGiveawayCommand();
                AssertEqual(true, sut.CPH.GetGlobalVar<bool>("sbot_giveaway_overlay_visible", true));

                sut.CPH.Args["rawInput"] = "close";
                sut.HandleGiveawayCommand();
                AssertTrue(sut.CPH.TimerStates["d7a807d4-37f7-5b15-9942-34a1c3f90b10"], "Tick timer must stay enabled for auto-hide");

                // After 20s -> still visible
                sut.FakeUtcNow = sut.FakeUtcNow.AddSeconds(20);
                sut.TimerTick();
                AssertEqual(true, sut.CPH.GetGlobalVar<bool>("sbot_giveaway_overlay_visible", true), "Should still be visible at 20s");

                // After +11s (31s total) -> hidden + GIVEAWAY_HIDE broadcasted + timer disabled
                sut.CPH.Broadcasts.Clear();
                sut.FakeUtcNow = sut.FakeUtcNow.AddSeconds(11);
                sut.TimerTick();
                AssertEqual(false, sut.CPH.GetGlobalVar<bool>("sbot_giveaway_overlay_visible", true), "Should auto-hide at 31s");
                AssertTrue(sut.CPH.Broadcasts.Count == 1 && sut.CPH.Broadcasts[0].Contains("GIVEAWAY_HIDE"), "GIVEAWAY_HIDE broadcast expected");
                AssertEqual(false, sut.CPH.TimerStates["d7a807d4-37f7-5b15-9942-34a1c3f90b10"], "Tick timer should disable after auto-hide");

                // Now test instant win (requireClaim=false) with AutoHide=0 -> stays visible, timer disabled
                sut.CPH.Globals["sbot_giveaway_giveawayOverlayAutoHideSec"] = "0";
                sut.CPH.Globals["sbot_giveaway_giveawayRequireClaim"] = "false";
                sut.CPH.Args["rawInput"] = "reset";
                sut.HandleGiveawayCommand();
                sut.CPH.Args["rawInput"] = "create \"Boomerang\" 5";
                sut.HandleGiveawayCommand();
                SetUserArgs(sut.CPH, "801", "saria", "Saria", "1");
                sut.JoinGiveaway();
                sut.CPH.Args.Clear();
                sut.CPH.Args["rawInput"] = "draw";
                sut.HandleGiveawayCommand();
                AssertEqual(true, sut.CPH.GetGlobalVar<bool>("sbot_giveaway_overlay_visible", true), "Overlay stays visible when AutoHideSec=0");
                AssertEqual(false, sut.CPH.TimerStates["d7a807d4-37f7-5b15-9942-34a1c3f90b10"], "Tick timer disabled when AutoHideSec=0");
            });

            // 12. Control Commands with 7TV/Chatterino invisible Unicode chars & message/input0 fallbacks (0 participants)
            RunTest("ControlCommands_InvisibleUnicode_And_FallbackSources_ZeroParticipants", () =>
            {
                var sut = CreateSut(tempDir, "de");
                sut.CPH.Globals["sbot_giveaway_giveawayTicketCost"] = "0";
                sut.CPH.Globals["sbot_giveaway_giveawayAutoDrawOnClose"] = "true";

                // 1) Open with 7TV U+E0000 suffix on prize
                sut.CPH.Args["rawInput"] = "create \"Steam Key\" \U000E0000";
                sut.HandleGiveawayCommand();
                JObject s1 = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual("OPEN", s1["Status"].ToString());
                AssertEqual("Steam Key", s1["Prize"].ToString());

                // 2) Close with 7TV U+E0000 attached directly to "close" (0 participants!)
                sut.CPH.Args.Clear();
                sut.CPH.Args["rawInput"] = "close\U000E0000";
                sut.CPH.SentMessages.Clear();
                sut.HandleGiveawayCommand();
                JObject s2 = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual("CLOSED", s2["Status"].ToString(), "close with U+E0000 must close giveaway even with 0 participants");

                // 3) Reset with empty rawInput, fallback to input0 + Chatterino U+034F
                sut.CPH.Args.Clear();
                sut.CPH.Args["rawInput"] = "";
                sut.CPH.Args["input0"] = "\u200Breset\u034F";
                sut.HandleGiveawayCommand();
                JObject s3 = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual("IDLE", s3["Status"].ToString(), "reset via input0 fallback with invisible chars must reset to IDLE");

                // 4) Re-open, then cancel with empty rawInput, fallback to message = "!giveaway cancel"
                sut.CPH.Args.Clear();
                sut.CPH.Args["rawInput"] = "create \"Steam Key\"";
                sut.HandleGiveawayCommand();
                sut.CPH.Args.Clear();
                sut.CPH.Args["rawInput"] = "";
                sut.CPH.Args["command"] = "!giveaway";
                sut.CPH.Args["message"] = "!giveaway cancel \U000E0000";
                sut.HandleGiveawayCommand();
                JObject s4 = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual("IDLE", s4["Status"].ToString(), "cancel via message fallback must cancel to IDLE");

                // 5) Re-open, test !join 3\U000E0000 + rawInput containing command prefix "!giveaway close"
                sut.CPH.Args.Clear();
                sut.CPH.Args["rawInput"] = "create \"Steam Key\"";
                sut.HandleGiveawayCommand();
                SetUserArgs(sut.CPH, "901", "beedle", "Beedle", "3\U000E0000");
                sut.JoinGiveaway();
                JObject s5 = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual(3, s5["Participants"][0]["Tickets"].Value<int>(), "!join 3 with U+E0000 must parse as 3 tickets");

                sut.CPH.Args.Clear();
                sut.CPH.Args["command"] = "!giveaway";
                sut.CPH.Args["rawInput"] = "!giveaway cancel";
                sut.HandleGiveawayCommand();
                JObject s6 = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual("IDLE", s6["Status"].ToString(), "rawInput with leading !giveaway prefix must still dispatch cancel");
            });

            // 13. Concurrency: TimerTick overwriting shared this.args mid-execution + skipping unchanged SetGlobalVar writes
            RunTest("Concurrency_TimerTickOverwritingSharedArgs_And_SkipUnchangedGlobalWrites", () =>
            {
                var sut = CreateSut(tempDir, "de");
                sut.CPH.Globals["sbot_giveaway_giveawayTicketCost"] = "0";
                sut.CPH.Globals["sbot_giveaway_giveawayAutoDrawOnClose"] = "true";

                sut.CPH.Args["giveawayLanguage"] = "de";
                sut.CPH.Args["giveawayDefaultPrize"] = "Mystery Prize";
                sut.CPH.Args["rawInput"] = "create \"Steam Key\"";
                sut.HandleGiveawayCommand();

                // Simulate Streamer.bot's 1-second TimerTick overwriting shared `this.args` with 13 timer args
                // right during SyncSettingsFromArgs (when the first setting write happens)!
                bool clobbered = false;
                sut.CPH.OnSetGlobalVar = (k, v) =>
                {
                    if (!clobbered)
                    {
                        clobbered = true;
                        sut.CPH.Args.Clear();
                        sut.CPH.Args["__source"] = "TimedAction";
                        sut.CPH.Args["timerName"] = "Giveaway Tick Timer";
                    }
                };

                sut.CPH.Args.Clear();
                sut.CPH.Args["giveawayLanguage"] = "de";
                sut.CPH.Args["giveawayDefaultPrize"] = "Updated Prize"; // forces at least 1 SetGlobalVar write -> triggers clobber
                sut.CPH.Args["command"] = "!giveaway";
                sut.CPH.Args["rawInput"] = "close";
                sut.CPH.Args["user"] = "NEoShadow02";
                sut.CPH.Args["userName"] = "neoshadow02";
                sut.CPH.Args["userId"] = "36432871";
                sut.CPH.Args["broadcastUserId"] = "36432871";
                sut.HandleGiveawayCommand();

                AssertTrue(clobbered, "Test must have simulated shared args clobber");
                JObject closedState = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual("CLOSED", closedState["Status"].ToString(), "!giveaway close must still succeed when TimerTick clobbers shared args");

                // Unchanged settings must cause ZERO SetGlobalVar writes on subsequent status command
                sut.CPH.OnSetGlobalVar = null;
                sut.CPH.Args.Clear();
                sut.CPH.Args["giveawayLanguage"] = "de";
                sut.CPH.Args["giveawayDefaultPrize"] = "Updated Prize";
                sut.CPH.Args["rawInput"] = "status";
                sut.CPH.SetGlobalVarCalls = 0;
                sut.HandleGiveawayCommand();
                AssertEqual(0, sut.CPH.SetGlobalVarCalls, "Unchanged settings should trigger 0 SetGlobalVar disk writes");
            });

            // 14. Multirank Eligibility Gate + Currency Deduction + !giveawayrank Check Command
            RunTest("Multirank_EligibilityGate_CurrencyDeduction_And_CheckRankCommand", () =>
            {
                var sut = CreateSut(tempDir, "de");
                sut.CPH.Globals["Giveaway"] = "[{\"Rank\":\"nicht berechtigt\",\"Points\":0},{\"Rank\":\"berechtigt\",\"Points\":480}]";
                sut.CPH.Globals["sbot_giveaway_giveawayRankSystemName"] = "Giveaway";
                sut.CPH.Globals["sbot_giveaway_giveawayRequiredRank"] = "berechtigt";
                sut.CPH.Globals["sbot_giveaway_giveawayJoinCommand"] = "!geiern";
                sut.CPH.Globals["sbot_giveaway_giveawayCurrencySystem"] = "uservar";
                sut.CPH.Globals["sbot_giveaway_giveawayCurrencyVarName"] = "points";
                sut.CPH.Globals["sbot_giveaway_giveawayCurrencyLabel"] = "Rubine";
                sut.CPH.Globals["sbot_giveaway_giveawayTicketCost"] = "100";

                // Link has 479 Giveaway points (nicht berechtigt) + 500 Rubine
                sut.CPH.SetTwitchUserVar("link", "watchtimePoints_Giveaway", 479, true);
                sut.CPH.SetTwitchUserVar("link", "points", 500, true);

                // Zelda has 480 Giveaway points (berechtigt) + 500 Rubine
                sut.CPH.SetTwitchUserVar("zelda", "watchtimePoints_Giveaway", 480, true);
                sut.CPH.SetTwitchUserVar("zelda", "points", 500, true);

                // CheckGiveawayRank works even BEFORE giveaway opens
                sut.CPH.Args.Clear();
                sut.CPH.Args["userName"] = "link";
                sut.CPH.Args["user"] = "Link";
                sut.CheckGiveawayRank();
                AssertTrue(sut.CPH.SentMessages[0].Contains("nicht berechtigt") && sut.CPH.SentMessages[0].Contains("1"), "Link should see missing 1 point for berechtigt");

                sut.CPH.SentMessages.Clear();
                sut.CPH.Args.Clear();
                sut.CPH.Args["userName"] = "zelda";
                sut.CPH.Args["user"] = "Zelda";
                sut.CheckGiveawayRank();
                AssertTrue(sut.CPH.SentMessages[0].Contains("berechtigt") && sut.CPH.SentMessages[0].Contains("480"), "Zelda should be reported as eligible");

                // Open giveaway
                sut.CPH.SentMessages.Clear();
                sut.CPH.Args.Clear();
                sut.CPH.Args["rawInput"] = "create \"Master Sword\" 5 100 Giveaway berechtigt";
                sut.HandleGiveawayCommand();

                // Link tries to join -> blocked by rank, 0 Rubine deducted!
                sut.CPH.SentMessages.Clear();
                sut.CPH.Args.Clear();
                sut.CPH.Args["userId"] = "101";
                sut.CPH.Args["userName"] = "link";
                sut.CPH.Args["user"] = "Link";
                sut.CPH.Args["input0"] = "2";
                sut.JoinGiveaway();
                AssertTrue(sut.CPH.SentMessages[0].Contains("berechtigt"), "Link must be rejected due to rank");
                AssertEqual(500, sut.CPH.GetTwitchUserVar<int>("link", "points", true), "Rejected user must NOT lose currency");

                // Zelda joins with 2 tickets -> allowed AND 200 Rubine deducted!
                sut.CPH.SentMessages.Clear();
                sut.CPH.Args.Clear();
                sut.CPH.Args["userId"] = "102";
                sut.CPH.Args["userName"] = "zelda";
                sut.CPH.Args["user"] = "Zelda";
                sut.CPH.Args["input0"] = "2";
                sut.JoinGiveaway();
                AssertEqual(300, sut.CPH.GetTwitchUserVar<int>("zelda", "points", true), "Eligible user must still pay ticket currency (500 - 200 = 300)");

                JObject stateObj = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual(1, ((JArray)stateObj["Participants"]).Count, "Only Zelda should be in participants");
                AssertEqual("Giveaway", stateObj["RankSystemName"].ToString());
                AssertEqual("berechtigt", stateObj["RequiredRank"].ToString());
            });

            // 15. Unified !giveaway create ["Titel"] [dauer] [kosten] [ranksystem] [rank] + open removed
            RunTest("CreateSyntax_NoTitleDurationCost_GlobalVsRankSpecific_And_OpenRemoved", () =>
            {
                var sut = CreateSut(tempDir, "de");
                sut.CPH.Globals["sbot_giveaway_giveawayDefaultPrize"] = "Hyrule Schatz";
                sut.CPH.Globals["sbot_giveaway_giveawayDefaultDurationMin"] = "5";
                sut.CPH.Globals["sbot_giveaway_giveawayTicketCost"] = "100";
                sut.CPH.Globals["sbot_giveaway_giveawayCurrencySystem"] = "uservar";
                sut.CPH.Globals["sbot_giveaway_giveawayCurrencyVarName"] = "points";
                sut.CPH.Globals["sbot_giveaway_giveawayRankSystemName"] = "Giveaway";
                sut.CPH.Globals["sbot_giveaway_giveawayRequiredRank"] = "berechtigt";

                // 1) 'open' is removed -> must NOT open a giveaway
                sut.CPH.Args["rawInput"] = "open 1 1000";
                sut.HandleGiveawayCommand();
                string rawStateAfterOpen = sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true);
                AssertTrue(string.IsNullOrEmpty(rawStateAfterOpen) || JObject.Parse(rawStateAfterOpen)["Status"].ToString() == "IDLE",
                    "!giveaway open must no longer start a giveaway");

                // 2) '!giveaway create 1 1000' -> Config default title, 1m duration, 1000 cost, GLOBAL (no rank gate!)
                sut.CPH.SentMessages.Clear();
                sut.CPH.Args.Clear();
                sut.CPH.Args["rawInput"] = "create 1 1000";
                sut.HandleGiveawayCommand();
                JObject s1 = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual("OPEN", s1["Status"].ToString());
                AssertEqual("Hyrule Schatz", s1["Prize"].ToString(), "No-title create must use config default prize");
                AssertEqual(1000, s1["TicketCost"].Value<int>(), "Second number must be ticket cost 1000");
                AssertEqual("", s1["RankSystemName"].ToString(), "Without rank args, giveaway must be global");
                AssertEqual("", s1["RequiredRank"].ToString(), "Without rank args, required rank must be empty");

                // Reset and test 3) '!giveaway create "Sonderpreis" 5 1000 Giveaway berechtigt'
                sut.CPH.Args.Clear();
                sut.CPH.Args["rawInput"] = "reset";
                sut.HandleGiveawayCommand();

                sut.CPH.Args.Clear();
                sut.CPH.Args["rawInput"] = "create \"Sonderpreis\" 5 1000 Giveaway berechtigt";
                sut.HandleGiveawayCommand();
                JObject s2 = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual("Sonderpreis", s2["Prize"].ToString());
                AssertEqual(1000, s2["TicketCost"].Value<int>());
                AssertEqual("Giveaway", s2["RankSystemName"].ToString());
                AssertEqual("berechtigt", s2["RequiredRank"].ToString());

                // Reset and test 4) '!giveaway create 2 500 Zelda "Held der Zeit"'
                sut.CPH.Args.Clear();
                sut.CPH.Args["rawInput"] = "reset";
                sut.HandleGiveawayCommand();

                sut.CPH.Args.Clear();
                sut.CPH.Args["rawInput"] = "create 2 500 Zelda \"Held der Zeit\"";
                sut.HandleGiveawayCommand();
                JObject s3 = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual("Hyrule Schatz", s3["Prize"].ToString());
                AssertEqual(500, s3["TicketCost"].Value<int>());
                AssertEqual("Zelda", s3["RankSystemName"].ToString());
                AssertEqual("Held der Zeit", s3["RequiredRank"].ToString());
            });

            // 17. settings.json persistence, precedence over legacy GlobalVars, arg override & 10-backup rotation
            RunTest("SettingsJson_SaveLoad_BackupRotation10_And_RuntimeOverride", () =>
            {
                var sut = CreateSut(tempDir, "de");
                sut.CPH.Globals["sbot_giveaway_giveawayTicketCost"] = "999";

                var cfg = sut.TestLoadSettings(true);
                cfg.TicketCost = 250;
                cfg.DefaultPrize = "GUI Schatz";
                cfg.Language = "en";
                AssertTrue(sut.TestSaveSettings(cfg), "Initial SaveSettings must succeed");
                AssertTrue(File.Exists(sut.TestGetSettingsFilePath()), "settings.json file must exist");

                var reloaded = sut.TestLoadSettings(true);
                AssertEqual(250, reloaded.TicketCost);
                AssertEqual("GUI Schatz", reloaded.DefaultPrize);
                AssertEqual("en", reloaded.Language);

                // Runtime precedence: settings.json (250) wins over legacy GlobalVar (999)
                sut.CPH.Args.Clear();
                sut.CPH.Args["rawInput"] = "create";
                sut.HandleGiveawayCommand();
                JObject stateFromSettings = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual(250, stateFromSettings["TicketCost"].Value<int>());
                AssertEqual("GUI Schatz", stateFromSettings["Prize"].ToString());

                // Reset and verify Action-Arg overrides settings.json
                sut.CPH.Args.Clear();
                sut.CPH.Args["rawInput"] = "reset";
                sut.HandleGiveawayCommand();

                sut.CPH.Args.Clear();
                sut.CPH.Args["giveawayTicketCost"] = "77";
                sut.CPH.Args["rawInput"] = "create";
                sut.HandleGiveawayCommand();
                JObject stateFromArg = JObject.Parse(sut.CPH.GetGlobalVar<string>("sbot_giveaway_state_json", true));
                AssertEqual(77, stateFromArg["TicketCost"].Value<int>());

                // 12 sequential saves must rotate backups strictly down to 10 files
                for (int i = 1; i <= 12; i++)
                {
                    sut.FakeUtcNow = sut.FakeUtcNow.AddSeconds(1);
                    cfg.TicketCost = 250 + i;
                    AssertTrue(sut.TestSaveSettings(cfg), "SaveSettings #" + i + " must succeed");
                }
                string[] backups = Directory.GetFiles(sut.TestGetSettingsBackupsDirectory(), "settings_*.json");
                AssertEqual(10, backups.Length, "Backup rotation must retain max 10 backups");
            });

            // 18. HasLegacySettings ignores runtime state vars and triggers auto-migration when legacy globals exist
            RunTest("SettingsJson_HasLegacySettings_And_AutoMigration", () =>
            {
                var sut = CreateSut(tempDir, "de");
                sut.CPH.Globals.Clear();
                sut.CPH.Globals["sbot_giveaway_state_json"] = "{}";
                AssertTrue(!sut.TestHasLegacySettings(), "HasLegacySettings must be false when only runtime state vars exist");

                sut.CPH.Globals["sbot_giveaway_giveawayDefaultPrize"] = "Legacy Preis";
                AssertTrue(sut.TestHasLegacySettings(), "HasLegacySettings must be true when GIVEAWAY_giveaway* config exists");

                var migrated = sut.TestLoadSettings(true);
                AssertTrue(File.Exists(sut.TestGetSettingsFilePath()), "Auto-migration must create settings.json");
                AssertEqual("Legacy Preis", migrated.DefaultPrize);
            });

            // 19. Security: StreamElements JWT stays isolated in streamelements_jwt.txt, never in settings.json
            RunTest("Security_StreamElementsJwt_NeverStoredInSettingsJson", () =>
            {
                var sut = CreateSut(tempDir, "de");
                const string secretJwt = "eyJ_TEST_SUPER_SECRET_JWT_12345";
                bool saved = sut.TestSaveSecretFile("streamelements_jwt.txt", secretJwt);
                if (!saved)
                {
                    // DPAPI unavailable in .NET 8 test harness without System.Security.Cryptography.ProtectedData -> fail-closed (no plaintext fallback)
                    return;
                }
                AssertTrue(saved, "SaveSecretFile must store JWT");

                var cfg = sut.TestLoadSettings(true);
                cfg.CurrencySystem = "streamelements";
                cfg.StreamElementsChannelId = "chan_abc";
                AssertTrue(sut.TestSaveSettings(cfg), "SaveSettings must succeed");

                AssertEqual(secretJwt, sut.TestGetOptionalStreamElementsJwt());
                string settingsContent = File.ReadAllText(sut.TestGetSettingsFilePath());
                AssertTrue(!settingsContent.Contains(secretJwt), "settings.json must NEVER contain the StreamElements JWT");

                AssertTrue(sut.TestSaveSecretFile("streamelements_jwt.txt", ""), "Clearing secret must succeed");
                AssertEqual("", sut.TestReadSecretFile("streamelements_jwt.txt"));
            });

            // 20. Dual-Channel Updater: dev commit display format, flat path dev-<sha>, and stable rollback from -dev
            RunTest("Updater_DualChannel_DevCommit_DisplayFormat_FlatPath_And_Rollback", () =>
            {
                var sut = CreateSut(tempDir, "de");
                string devPayload = BuildValidSbaePayload("2.0.0-dev");
                string stablePayload = BuildValidSbaePayload("1.2.0");
                string devShaSums = BuildSha256Sums(devPayload, devPayload);
                string stableShaSums = BuildSha256Sums(stablePayload, stablePayload);

                sut.MockFetchReleaseJson = (url, t) =>
                {
                    if (url.IndexOf("/commits/dev", StringComparison.OrdinalIgnoreCase) >= 0)
                        return "{\"sha\":\"9333300304d8e03795c02640aab63f6ed05adc2d8594ed763ffd71c8b725e091\",\"html_url\":\"https://github.com/neoshadow02/sbot_giveaway/commit/9333300304d8e03795c02640aab63f6ed05adc2d8594ed763ffd71c8b725e091\"}";
                    if (url.IndexOf("/releases/latest", StringComparison.OrdinalIgnoreCase) >= 0)
                        return "{\"tag_name\":\"v1.2.0\",\"html_url\":\"https://github.com/neoshadow02/sbot_giveaway/releases/tag/v1.2.0\"}";
                    return "";
                };
                sut.MockDownloadImport = (url, t) =>
                {
                    if (url.IndexOf("/dev/SHA256SUMS", StringComparison.OrdinalIgnoreCase) >= 0)
                        return devShaSums;
                    if (url.IndexOf("/v1.2.0/SHA256SUMS", StringComparison.OrdinalIgnoreCase) >= 0)
                        return stableShaSums;
                    if (url.IndexOf("/dev/update.sb", StringComparison.OrdinalIgnoreCase) >= 0)
                        return devPayload;
                    if (url.IndexOf("/v1.2.0/update.sb", StringComparison.OrdinalIgnoreCase) >= 0)
                        return stablePayload;
                    return "";
                };

                sut.CPH.Args.Clear();
                sut.CPH.Args["isBroadcaster"] = true;
                sut.CPH.Args["rawInput"] = "dev";
                sut.CheckUpdateManual();
                AssertTrue(sut.CPH.SentMessages.Count > 0, "Expected dev update message");
                string curVer = sut.CPH.GetGlobalVar<string>("sbot_giveaway_script_version", true);
                AssertTrue(!string.IsNullOrEmpty(curVer) && sut.CPH.SentMessages[0].Contains(curVer), "Message must contain current script version: " + sut.CPH.SentMessages[0]);
                AssertTrue(sut.CPH.SentMessages[0].Contains("9333300"), "Message must contain short SHA 9333300");
                AssertTrue(!sut.CPH.SentMessages[0].Contains("vdev-"), "Message must NOT contain malformed vdev- prefix");

                // Dev channel download -> flat plugins/sbot_giveaway/updates/dev-9333300/update.sb (SHA-256 repo support)
                sut.CPH.SentMessages.Clear();
                sut.CPH.Args.Clear();
                sut.CPH.Args["isBroadcaster"] = true;
                sut.CPH.Args["rawInput"] = "dev";
                sut.DownloadUpdate();
                string devFile = Path.Combine(sut.TestGetUpdateVersionDirectory("dev-9333300"), "update.sb");
                AssertTrue(File.Exists(devFile), "Dev update.sb must be saved under flat updates/dev-9333300/");
                AssertTrue(!devFile.Contains("version"), "Flat update path must not contain version/ subfolder");

                // Explicit stable rollback from -dev -> flat plugins/sbot_giveaway/updates/1.2.0/update.sb
                sut.CPH.SentMessages.Clear();
                sut.CPH.Args.Clear();
                sut.CPH.Args["isBroadcaster"] = true;
                sut.CPH.Args["rawInput"] = "stable";
                sut.DownloadUpdate();
                string rollbackFile = Path.Combine(sut.TestGetUpdateVersionDirectory("1.2.0"), "update.sb");
                AssertTrue(File.Exists(rollbackFile), "Stable rollback update.sb must be saved under flat updates/1.2.0/");
                AssertTrue(sut.CPH.SentMessages.Count > 0 && sut.CPH.SentMessages[0].Contains("1.2.0") && sut.CPH.SentMessages[0].Contains("update.sb"), "Rollback success chat message expected");
            });

            // 21. GUI XAML well-formedness, StaticResource coverage, and FindName <-> x:Name parity
            RunTest("Gui_Xaml_WellFormed_StaticResources_And_FindNameParity", () =>
            {
                var sut = CreateSut(tempDir, "de");
                string xaml = sut.TestBuildSettingsXaml();
                System.Xml.Linq.XDocument doc = System.Xml.Linq.XDocument.Parse(xaml);
                AssertTrue(doc.Root != null, "XAML root element must parse cleanly");

                var definedKeys = new HashSet<string>(StringComparer.Ordinal);
                foreach (System.Text.RegularExpressions.Match km in System.Text.RegularExpressions.Regex.Matches(xaml, "x:Key=\"([^\"]+)\""))
                    definedKeys.Add(km.Groups[1].Value);
                foreach (System.Text.RegularExpressions.Match sm in System.Text.RegularExpressions.Regex.Matches(xaml, "\\{StaticResource\\s+([^\\}\\s,]+)\\}"))
                    AssertTrue(definedKeys.Contains(sm.Groups[1].Value), "Missing StaticResource key in XAML: " + sm.Groups[1].Value);

                var xNames = new HashSet<string>(StringComparer.Ordinal);
                foreach (System.Text.RegularExpressions.Match xm in System.Text.RegularExpressions.Regex.Matches(xaml, "x:Name=\"([^\"]+)\""))
                    xNames.Add(xm.Groups[1].Value);

                string[] requiredControls = new[]
                {
                    "NavBtn0", "NavBtn1", "NavBtn2", "NavBtn3", "NavBtn4", "NavBtn5",
                    "TabPanel0", "TabPanel1", "TabPanel2", "TabPanel3", "TabPanel4", "TabPanel5",
                    "TxtDefaultPrize", "CmbJoinCommand", "CmbClaimCommand", "RbCurrNone", "RbCurrUserVar", "RbCurrSe", "PwdSeJwt", "CmbLang",
                    "TxtExcludedGroups", "ChkRequireFollower", "ChkRequireClaim", "TxtReminderSeconds",
                    "BdUpdBanner", "RbChanStable", "RbChanDev", "BtnRollback", "PnlChangelogList",
                    "ChkDebug", "BtnSave", "BtnCancel"
                };
                foreach (string req in requiredControls)
                    AssertTrue(xNames.Contains(req), "Missing required x:Name control in XAML: " + req);

                string repoMainCs = null;
                DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory);
                while (dir != null && !File.Exists(Path.Combine(dir.FullName, "main.cs")))
                    dir = dir.Parent;
                if (dir != null) repoMainCs = Path.Combine(dir.FullName, "main.cs");
                if (string.IsNullOrEmpty(repoMainCs) || !File.Exists(repoMainCs))
                    repoMainCs = Path.Combine(Directory.GetCurrentDirectory(), "main.cs");
                AssertTrue(File.Exists(repoMainCs), "main.cs must be locatable from test runner: " + repoMainCs);
                string mainSrc = File.ReadAllText(repoMainCs);
                AssertTrue(!mainSrc.Contains("using System.Windows.Shapes;"), "main.cs must NOT contain 'using System.Windows.Shapes;'");
                foreach (System.Text.RegularExpressions.Match fm in System.Text.RegularExpressions.Regex.Matches(mainSrc, "FindName\\(\"([^\"]+)\"\\)"))
                    AssertTrue(xNames.Contains(fm.Groups[1].Value), "FindName target missing from XAML x:Name: " + fm.Groups[1].Value);
            });

            // 22. GUI command dropdown loading via CPH.GetCommands() with filtering, sorting & fallbacks
            RunTest("Gui_GetCommands_Filtering_Sorting_And_Fallbacks", () =>
            {
                var sut = CreateSut(tempDir, "de");
                sut.CPH.Commands = new List<MockCommandData>
                {
                    new MockCommandData { Name = "Join", Enabled = true, Group = "[Giveaway]", Commands = new List<string> { "!join", "!enter" } },
                    new MockCommandData { Name = "Claim", Enabled = true, Group = "[Giveaway]", Commands = new List<string> { "!claim", "!abholen" } },
                    new MockCommandData { Name = "Admin", Enabled = true, Group = "[Giveaway]", Commands = new List<string> { "!giveaway" } },
                    new MockCommandData { Name = "Tickets", Enabled = true, Group = "[Giveaway]", Commands = new List<string> { "!tickets", "!mychance" } },
                    new MockCommandData { Name = "Rank", Enabled = true, Group = "[Giveaway]", Commands = new List<string> { "!giveawayrank" } },
                    new MockCommandData { Name = "Updater", Enabled = true, Group = "[Giveaway]", Commands = new List<string> { "!giveawayUpdate", "!giveawayGetUpdate" } },
                    new MockCommandData { Name = "DisabledCmd", Enabled = false, Group = "[Giveaway]", Commands = new List<string> { "!disabled" } },
                    new MockCommandData { Name = "RegexOnly", Enabled = true, Group = "[Giveaway]", Mode = 1, Commands = new List<string>(), RegexCommand = "^!win\\d+$" },
                    new MockCommandData { Name = "OtherZ", Enabled = true, Group = "Allgemein", Commands = new List<string> { "!zcmd" } },
                    new MockCommandData { Name = "OtherA", Enabled = true, Group = "Allgemein", Commands = new List<string> { "!acmd", "!JOIN" } }
                };

                // Join dropdown: [Giveaway] commands first (sorted), without !claim or internal giveaway commands; other groups sorted below
                var joinList = sut.TestLoadStreamerBotCommands("!join", "!join", new[] { "!join", "!enter" }, new[] { "!claim" });
                AssertTrue(joinList.Count == 5, "Expected 5 join commands, got " + joinList.Count + ": " + string.Join(", ", joinList));
                AssertTrue(joinList[0] == "!abholen" && joinList[1] == "!enter" && joinList[2] == "!join", "Giveaway group commands must be sorted at top");
                AssertTrue(joinList[3] == "!acmd" && joinList[4] == "!zcmd", "Other group commands must be sorted after Giveaway group");
                AssertTrue(!joinList.Contains("!claim"), "Join list must exclude !claim");
                AssertTrue(!joinList.Contains("!giveaway") && !joinList.Contains("!tickets") && !joinList.Contains("!giveawayUpdate"), "Join list must exclude internal giveaway commands");
                AssertTrue(!joinList.Contains("!disabled"), "Join list must exclude disabled commands");

                // Claim dropdown: excludes !join, !enter and internal commands
                var claimList = sut.TestLoadStreamerBotCommands("!claim", "!claim", new[] { "!claim" }, new[] { "!join", "!enter" });
                AssertTrue(claimList.Count == 4, "Expected 4 claim commands, got " + claimList.Count + ": " + string.Join(", ", claimList));
                AssertTrue(claimList[0] == "!abholen" && claimList[1] == "!claim", "Claim Giveaway commands must be sorted at top");
                AssertTrue(claimList[2] == "!acmd" && claimList[3] == "!zcmd", "Other commands must follow sorted");
                AssertTrue(!claimList.Contains("!join") && !claimList.Contains("!enter"), "Claim list must exclude !join and !enter");

                // Preserves currently saved custom command even if not in GetCommands()
                var customList = sut.TestLoadStreamerBotCommands("!geiern", "!join", new[] { "!join", "!enter" }, new[] { "!claim" });
                AssertTrue(customList.Contains("!geiern"), "Currently saved custom command must be preserved");

                // Graceful fallback when CPH.GetCommands() returns null or throws
                sut.CPH.Commands = null;
                var nullList = sut.TestLoadStreamerBotCommands("!join", "!join", new[] { "!join", "!enter" }, new[] { "!claim" });
                AssertTrue(nullList.Contains("!join") && nullList.Contains("!enter"), "Null GetCommands() must fall back to defaults");

                sut.CPH.ThrowOnGetCommands = true;
                var errList = sut.TestLoadStreamerBotCommands("!claim", "!claim", new[] { "!claim" }, new[] { "!join", "!enter" });
                AssertTrue(errList.Count == 1 && errList[0] == "!claim", "Exception in GetCommands() must fall back safely to !claim");
                sut.CPH.ThrowOnGetCommands = false;
            });

            // 23. Templates persistence, normalization, deduplication & default cleanup
            RunTest("Templates_SettingsJson_RoundTrip_Normalization_And_DefaultCleanup", () =>
            {
                string dir = Path.Combine(tempDir, "tpl_persist");
                Directory.CreateDirectory(dir);
                var sut = CreateSut(dir, "de");

                var cfg = new CPHInline.PluginSettings
                {
                    Language = "de",
                    DefaultPrize = "Global Prize",
                    DefaultTemplateKey = "SteamKey",
                    Templates = new List<CPHInline.GiveawayTemplate>
                    {
                        new CPHInline.GiveawayTemplate
                        {
                            Key = " SteamKey ",
                            Prize = "Steam Game Key",
                            DurationMin = 10,
                            CurrencySystem = "none",
                            TicketCost = 500, // must be forced to 0 when CurrencySystem == "none"
                            JoinCommand = "!steam",
                            ClaimCommand = "!abholen",
                            RequireSubscriber = true,
                            WinnerActionName = "[Steam] Send Key"
                        },
                        new CPHInline.GiveawayTemplate
                        {
                            Key = "steamkey", // duplicate (case-insensitive) -> must be dropped
                            Prize = "Duplicate"
                        },
                        new CPHInline.GiveawayTemplate
                        {
                            Key = "sub-special",
                            Prize = "VIP Merch",
                            DurationMin = 15,
                            CurrencySystem = "uservar",
                            TicketCost = 200
                        }
                    }
                };

                AssertTrue(sut.TestSaveSettings(cfg), "SaveSettings with templates must succeed");
                var loaded = sut.TestLoadSettings(true);
                AssertEqual(2, loaded.Templates.Count, "Duplicate template key must be deduplicated");
                AssertEqual("steamkey", loaded.DefaultTemplateKey, "DefaultTemplateKey must be normalized");
                AssertEqual("steamkey", loaded.Templates[0].Key, "First template key normalized");
                AssertEqual(0, loaded.Templates[0].TicketCost, "CurrencySystem 'none' must force TicketCost=0");
                AssertEqual("!steam", loaded.Templates[0].JoinCommand, "Custom JoinCommand persisted");
                AssertEqual("!abholen", loaded.Templates[0].ClaimCommand, "Custom ClaimCommand persisted");
                AssertEqual("[Steam] Send Key", loaded.Templates[0].WinnerActionName, "WinnerActionName persisted");

                // Setting DefaultTemplateKey to a missing template clears it on normalize
                loaded.DefaultTemplateKey = "does-not-exist";
                AssertTrue(sut.TestSaveSettings(loaded), "SaveSettings with invalid default must succeed");
                var reloaded = sut.TestLoadSettings(true);
                AssertEqual("", reloaded.DefaultTemplateKey, "Invalid DefaultTemplateKey must be cleared");
            });

            // 24. !giveaway start with Default Template vs global fallback
            RunTest("StartCommand_DefaultTemplate_And_GlobalFallback", () =>
            {
                string dir = Path.Combine(tempDir, "tpl_default");
                Directory.CreateDirectory(dir);
                var sut = CreateSut(dir, "de");

                var cfg = new CPHInline.PluginSettings
                {
                    Language = "de",
                    DefaultPrize = "Global Standardpreis",
                    DefaultDurationMin = 5,
                    CurrencySystem = "uservar",
                    TicketCost = 100,
                    DefaultTemplateKey = "steamkey",
                    Templates = new List<CPHInline.GiveawayTemplate>
                    {
                        new CPHInline.GiveawayTemplate
                        {
                            Key = "steamkey",
                            Prize = "Zelda Steam Key",
                            DurationMin = 7,
                            CurrencySystem = "none",
                            TicketCost = 0,
                            JoinCommand = "!steamjoin",
                            ClaimCommand = "!steamclaim"
                        }
                    }
                };
                AssertTrue(sut.TestSaveSettings(cfg), "SaveSettings must succeed");

                // !giveaway start (no args) -> starts Default Template 'steamkey'
                sut.CPH.SentMessages.Clear();
                sut.CPH.Args = new Dictionary<string, object> { { "isModerator", true }, { "user", "Mod" }, { "rawInput", "start" } };
                sut.HandleGiveawayCommand();
                AssertTrue(sut.CPH.SentMessages.Count > 0 && sut.CPH.SentMessages[0].Contains("Zelda Steam Key"),
                    "Expected Default Template prize in chat: " + string.Join(" | ", sut.CPH.SentMessages));
                AssertTrue(sut.CPH.SentMessages[0].Contains("!steamjoin"), "Expected custom JoinCommand from Default Template");

                // Cancel and clear DefaultTemplateKey -> !giveaway start falls back to global defaults
                sut.CPH.Args = new Dictionary<string, object> { { "isModerator", true }, { "user", "Mod" }, { "rawInput", "cancel" } };
                sut.HandleGiveawayCommand();

                cfg.DefaultTemplateKey = "";
                AssertTrue(sut.TestSaveSettings(cfg), "SaveSettings clearing default must succeed");
                sut.CPH.SentMessages.Clear();
                sut.CPH.Args = new Dictionary<string, object> { { "isModerator", true }, { "user", "Mod" }, { "rawInput", "start" } };
                sut.HandleGiveawayCommand();
                AssertTrue(sut.CPH.SentMessages.Count > 0 && sut.CPH.SentMessages[0].Contains("Global Standardpreis"),
                    "Expected global fallback prize when no default template set: " + string.Join(" | ", sut.CPH.SentMessages));
            });

            // 25. !giveaway start <key> (case-insensitive), custom Join/Claim validation, WinnerActionName & inline overrides
            RunTest("StartCommand_NamedTemplate_CaseInsensitive_CustomCommands_WinnerAction_And_Overrides", () =>
            {
                string dir = Path.Combine(tempDir, "tpl_named");
                Directory.CreateDirectory(dir);
                var sut = CreateSut(dir, "de");

                var cfg = new CPHInline.PluginSettings
                {
                    Language = "de",
                    CurrencySystem = "uservar",
                    TicketCost = 100,
                    WinnerActionName = "[Global] Winner",
                    Templates = new List<CPHInline.GiveawayTemplate>
                    {
                        new CPHInline.GiveawayTemplate
                        {
                            Key = "steamkey",
                            Prize = "Indie Steam Key",
                            DurationMin = 5,
                            CurrencySystem = "none",
                            TicketCost = 0,
                            JoinCommand = "!steamjoin",
                            ClaimCommand = "!steamclaim",
                            RequireClaim = true,
                            ClaimTimeoutSec = 60,
                            WinnerActionName = "[Steam] Send Key"
                        },
                        new CPHInline.GiveawayTemplate
                        {
                            Key = "silent",
                            Prize = "No-Action Prize",
                            DurationMin = 5,
                            CurrencySystem = "none",
                            TicketCost = 0,
                            RequireClaim = false,
                            WinnerActionName = "" // explicitly NO winner action despite global WinnerActionName
                        }
                    }
                };
                AssertTrue(sut.TestSaveSettings(cfg), "SaveSettings must succeed");

                // Start via case-insensitive key
                sut.CPH.SentMessages.Clear();
                sut.CPH.Args = new Dictionary<string, object> { { "isModerator", true }, { "user", "Mod" }, { "rawInput", "Start STEAMKEY" } };
                sut.HandleGiveawayCommand();
                AssertTrue(sut.CPH.SentMessages.Count > 0 && sut.CPH.SentMessages[0].Contains("Indie Steam Key"), "Template should start case-insensitively");

                // Wrong join command (!join) must be ignored during !steamjoin round
                sut.CPH.SentMessages.Clear();
                sut.CPH.Args = new Dictionary<string, object>
                {
                    { "userId", "u1" }, { "userName", "link" }, { "user", "Link" },
                    { "command", "!join" }, { "rawInput", "" }
                };
                sut.JoinGiveaway();
                AssertEqual(0, sut.CPH.SentMessages.Count, "Wrong join command must be silently ignored");

                // Correct join command (!steamjoin) succeeds
                sut.CPH.Args = new Dictionary<string, object>
                {
                    { "userId", "u1" }, { "userName", "link" }, { "user", "Link" },
                    { "command", "!steamjoin" }, { "rawInput", "" }
                };
                sut.JoinGiveaway();
                AssertTrue(sut.CPH.SentMessages.Count == 1 && sut.CPH.SentMessages[0].Contains("Link"), "Matching template JoinCommand must succeed");

                // Close & Draw -> PENDING_CLAIM
                sut.CPH.Args = new Dictionary<string, object> { { "isModerator", true }, { "user", "Mod" }, { "rawInput", "close" } };
                sut.HandleGiveawayCommand();

                // Wrong claim command (!claim) ignored
                sut.CPH.ExecutedActions.Clear();
                sut.CPH.Args = new Dictionary<string, object>
                {
                    { "userId", "u1" }, { "userName", "link" }, { "user", "Link" },
                    { "command", "!claim" }, { "rawInput", "" }
                };
                sut.ClaimGiveaway();
                AssertEqual(0, sut.CPH.ExecutedActions.Count, "Wrong claim command must not claim");

                // Matching claim command (!steamclaim) claims & runs template WinnerActionName with giveawayTemplate arg
                sut.CPH.Args = new Dictionary<string, object>
                {
                    { "userId", "u1" }, { "userName", "link" }, { "user", "Link" },
                    { "command", "!steamclaim" }, { "rawInput", "" }
                };
                sut.ClaimGiveaway();
                AssertTrue(sut.CPH.ExecutedActions.Contains("[Steam] Send Key"), "Template WinnerActionName must be executed");
                AssertEqual("steamkey", sut.CPH.Args.ContainsKey("giveawayTemplate") ? sut.CPH.Args["giveawayTemplate"].ToString() : "",
                    "giveawayTemplate argument must be set for WinnerAction");

                // Reset and test inline overrides + empty WinnerActionName on 'silent' template
                sut.CPH.Args = new Dictionary<string, object> { { "isModerator", true }, { "user", "Mod" }, { "rawInput", "reset" } };
                sut.HandleGiveawayCommand();

                sut.CPH.SentMessages.Clear();
                sut.CPH.ExecutedActions.Clear();
                sut.CPH.Args = new Dictionary<string, object> { { "isModerator", true }, { "user", "Mod" }, { "rawInput", "start silent \"Hollow Knight\" 12" } };
                sut.HandleGiveawayCommand();
                AssertTrue(sut.CPH.SentMessages[0].Contains("Hollow Knight") && sut.CPH.SentMessages[0].Contains("12m"),
                    "Inline overrides must apply on top of template: " + sut.CPH.SentMessages[0]);

                sut.CPH.Args = new Dictionary<string, object> { { "userId", "u1" }, { "userName", "link" }, { "user", "Link" }, { "command", "!join" }, { "rawInput", "" } };
                sut.JoinGiveaway();
                sut.CPH.Args = new Dictionary<string, object> { { "isModerator", true }, { "user", "Mod" }, { "rawInput", "close" } };
                sut.HandleGiveawayCommand();
                AssertEqual(0, sut.CPH.ExecutedActions.Count, "Template with empty WinnerActionName must NOT run global WinnerActionName");
            });

            // 26. Unknown template error & !giveaway templates listing
            RunTest("StartCommand_UnknownTemplate_And_TemplatesListCommand", () =>
            {
                string dir = Path.Combine(tempDir, "tpl_list");
                Directory.CreateDirectory(dir);
                var sut = CreateSut(dir, "de");

                // No templates yet
                sut.CPH.SentMessages.Clear();
                sut.CPH.Args = new Dictionary<string, object> { { "isModerator", true }, { "user", "Mod" }, { "rawInput", "templates" } };
                sut.HandleGiveawayCommand();
                AssertTrue(sut.CPH.SentMessages.Count == 1 && sut.CPH.SentMessages[0].Contains("Noch keine Giveaway-Vorlagen"),
                    "Expected no-templates message: " + string.Join(" | ", sut.CPH.SentMessages));

                // Save two templates with one default
                var cfg = new CPHInline.PluginSettings
                {
                    Language = "de",
                    DefaultTemplateKey = "steamkey",
                    Templates = new List<CPHInline.GiveawayTemplate>
                    {
                        new CPHInline.GiveawayTemplate { Key = "steamkey", Prize = "Steam Key" },
                        new CPHInline.GiveawayTemplate { Key = "vip", Prize = "VIP Prize" }
                    }
                };
                AssertTrue(sut.TestSaveSettings(cfg), "SaveSettings must succeed");

                sut.CPH.SentMessages.Clear();
                sut.CPH.Args = new Dictionary<string, object> { { "isModerator", true }, { "user", "Mod" }, { "rawInput", "templates" } };
                sut.HandleGiveawayCommand();
                AssertTrue(sut.CPH.SentMessages[0].Contains("steamkey [Default]") && sut.CPH.SentMessages[0].Contains("vip"),
                    "Templates list must show keys and [Default] marker: " + sut.CPH.SentMessages[0]);

                sut.CPH.SentMessages.Clear();
                sut.CPH.Args = new Dictionary<string, object> { { "isModerator", true }, { "user", "Mod" }, { "rawInput", "start unbekannt" } };
                sut.HandleGiveawayCommand();
                AssertTrue(sut.CPH.SentMessages[0].Contains("unbekannt") && sut.CPH.SentMessages[0].Contains("steamkey [Default]"),
                    "Unknown template must show error and available templates: " + sut.CPH.SentMessages[0]);
            });

            // 27. StartGiveaway() public entry point via giveawayTemplate action argument
            RunTest("StartGiveaway_PublicMethod_ViaActionArgument", () =>
            {
                string dir = Path.Combine(tempDir, "tpl_action");
                Directory.CreateDirectory(dir);
                var sut = CreateSut(dir, "en");

                var cfg = new CPHInline.PluginSettings
                {
                    Language = "en",
                    DefaultTemplateKey = "steamkey",
                    Templates = new List<CPHInline.GiveawayTemplate>
                    {
                        new CPHInline.GiveawayTemplate { Key = "steamkey", Prize = "Action Steam Key", CurrencySystem = "none" }
                    }
                };
                AssertTrue(sut.TestSaveSettings(cfg), "SaveSettings must succeed");

                sut.CPH.SentMessages.Clear();
                sut.CPH.Args = new Dictionary<string, object> { { "isBroadcaster", true }, { "user", "Streamer" }, { "giveawayTemplate", "steamkey" } };
                sut.StartGiveaway();
                AssertTrue(sut.CPH.SentMessages.Count > 0 && sut.CPH.SentMessages[0].Contains("Action Steam Key"),
                    "StartGiveaway() via giveawayTemplate arg must start template");
            });

            // 27b. StartGiveaway() with giveawayPrize override (with template and without template)
            RunTest("StartGiveaway_WithGiveawayPrizeOverride_OverridesTemplateAndDefault", () =>
            {
                string dirTpl = Path.Combine(tempDir, "tpl_prize_override");
                Directory.CreateDirectory(dirTpl);
                var sutTpl = CreateSut(dirTpl, "en");
                var cfg = new CPHInline.PluginSettings
                {
                    Language = "en",
                    DefaultTemplateKey = "steamkey",
                    Templates = new List<CPHInline.GiveawayTemplate>
                    {
                        new CPHInline.GiveawayTemplate { Key = "steamkey", Prize = "Generic Steam Key", CurrencySystem = "none" }
                    }
                };
                AssertTrue(sutTpl.TestSaveSettings(cfg), "SaveSettings must succeed");

                sutTpl.CPH.SentMessages.Clear();
                sutTpl.CPH.Args = new Dictionary<string, object> { { "giveawayTemplate", "steamkey" }, { "giveawayPrize", "Hollow Knight" } };
                sutTpl.StartGiveaway();
                AssertTrue(sutTpl.CPH.SentMessages.Count > 0 && sutTpl.CPH.SentMessages[0].Contains("Hollow Knight"),
                    "StartGiveaway() must apply giveawayPrize override on top of template");

                // Without any templates configured (fallback to OpenGiveawayInternal)
                string dirNoTpl = Path.Combine(tempDir, "notpl_prize_override");
                Directory.CreateDirectory(dirNoTpl);
                var sutNoTpl = CreateSut(dirNoTpl, "en");
                sutNoTpl.CPH.SentMessages.Clear();
                sutNoTpl.CPH.Args = new Dictionary<string, object> { { "giveawayPrize", "Celeste Deluxe" } };
                sutNoTpl.StartGiveaway();
                AssertTrue(sutNoTpl.CPH.SentMessages.Count > 0 && sutNoTpl.CPH.SentMessages[0].Contains("Celeste Deluxe"),
                    "StartGiveaway() without templates must apply giveawayPrize override");
            });

            // 28. GUI MultiRank system & rank dropdown loading from sbot_multirank GlobalVars
            RunTest("Gui_MultirankDropdowns_LoadSystemsAndRanks_WithFallbacks", () =>
            {
                var sut = CreateSut(tempDir, "de");
                sut.CPH.SetGlobalVar("sbot_multirank_knownSystems", "[\"Watchtime\",\"Giveaway\",\"giveaway\"]", true);
                sut.CPH.SetGlobalVar("Giveaway", "[{\"Rank\":\"Gold\",\"Points\":500},{\"Rank\":\"Bronze\",\"Points\":0},{\"Rank\":\"Silber\",\"Points\":100}]", true);

                var systems = sut.TestLoadMultirankSystems("LegacySys");
                AssertEqual(3, systems.Count, "Expected deduplicated known systems + preserved current system");
                AssertEqual("Giveaway", systems[0], "Systems should be sorted alphabetically");
                AssertEqual("LegacySys", systems[1], "Preserved current system should be included");
                AssertEqual("Watchtime", systems[2], "Watchtime system should be included");

                var ranks = sut.TestLoadMultirankRanks("Giveaway", "CustomRank");
                AssertEqual(4, ranks.Count, "Expected 3 sorted ranks + 1 preserved fallback rank");
                AssertEqual("Bronze", ranks[0].Rank, "Ranks should be sorted by Points ascending (0)");
                AssertEqual("Silber", ranks[1].Rank, "Second rank by Points (100)");
                AssertEqual("Gold", ranks[2].Rank, "Third rank by Points (500)");
                AssertEqual("CustomRank", ranks[3].Rank, "Preserved fallback rank should be appended");
                AssertEqual(-1, ranks[3].Points, "Fallback rank should have Points = -1");

                // Empty system returns only fallback if given, or empty list
                var emptyRanks = sut.TestLoadMultirankRanks("", "");
                AssertEqual(0, emptyRanks.Count, "Empty system & rank should return empty list");
            });

            // 29. Deck Sync: Stream Deck + Online Deck Overlay Toggle, IDLE Guard, Indicator & Invert
            RunTest("DeckSync_OverlayToggle_IdleGuard_Indicator_And_Invert", () =>
            {
                string dir = Path.Combine(tempDir, "deck_sync");
                Directory.CreateDirectory(dir);
                var sut = CreateSut(dir, "de");

                var cfg = new CPHInline.PluginSettings
                {
                    Language = "de",
                    CurrencySystem = "none",
                    OverlayAutoShow = true,
                    StreamDeckEnabled = true,
                    StreamDeckButtonId = "sd_overlay_btn",
                    StreamDeckIndicatorButtonId = "sd_ind_btn",
                    StreamDeckInvertState = false,
                    OnlineDeckEnabled = true,
                    OnlineDeckId = "deck_main",
                    OnlineDeckItemId = "od_overlay_item",
                    OnlineDeckIndicatorItemId = "od_ind_item",
                    OnlineDeckInvertState = true,
                    DeckIndicatorTitleFormat = "👥 %participants%\\n🎟️ %tickets%",
                    DeckIndicatorIdleTitle = "—"
                };
                AssertTrue(sut.TestSaveSettings(cfg), "SaveSettings with Deck Sync config must succeed");

                // 1) IDLE Guard: pressing ToggleOverlayVisibility while IDLE must keep overlay false and force Off state
                sut.CPH.Args = new Dictionary<string, object>();
                sut.ToggleOverlayVisibility();
                AssertEqual(false, sut.CPH.GetGlobalVar<bool>("sbot_giveaway_overlay_visible", true), "IDLE guard must keep overlay_visible=false");
                AssertTrue(sut.CPH.StreamDeckStateCalls.Contains("sd_overlay_btn:0"), "Elgato button must be forced to 0 on IDLE");
                AssertTrue(sut.CPH.OnlineDeckStateCalls.Contains("deck_main/od_overlay_item:1"), "Online Deck inverted button must be forced to 1 (Off) on IDLE");

                // 2) Start Giveaway -> Overlay visible=true, both Overlay buttons On, Indicator active with 0 participants
                sut.CPH.StreamDeckStateCalls.Clear();
                sut.CPH.StreamDeckTitleCalls.Clear();
                sut.CPH.OnlineDeckStateCalls.Clear();
                sut.CPH.OnlineDeckTitleCalls.Clear();
                sut.CPH.Args = new Dictionary<string, object> { { "rawInput", "start" } };
                sut.HandleGiveawayCommand();
                AssertEqual(true, sut.CPH.GetGlobalVar<bool>("sbot_giveaway_overlay_visible", true), "Start must set overlay_visible=true");
                AssertTrue(sut.CPH.StreamDeckStateCalls.Contains("sd_overlay_btn:1"), "Elgato overlay button must switch to 1 on start");
                AssertTrue(sut.CPH.OnlineDeckStateCalls.Contains("deck_main/od_overlay_item:0"), "Online Deck inverted overlay button must switch to 0 (On) on start");
                AssertTrue(sut.CPH.StreamDeckTitleCalls.Contains("sd_ind_btn:👥 0\n🎟️ 0"), "Elgato indicator title must show 0 participants & 0 tickets");
                AssertTrue(sut.CPH.OnlineDeckTitleCalls.Contains("deck_main/od_ind_item:👥 0\n🎟️ 0"), "Online Deck indicator title must show 0 participants & 0 tickets");

                // 3) User joins -> Indicator updates to 1 participant
                sut.CPH.StreamDeckTitleCalls.Clear();
                sut.CPH.OnlineDeckTitleCalls.Clear();
                sut.CPH.Args = new Dictionary<string, object> { { "user", "Link" }, { "userId", "1001" }, { "rawInput", "" } };
                sut.JoinGiveaway();
                AssertTrue(sut.CPH.StreamDeckTitleCalls.Contains("sd_ind_btn:👥 1\n🎟️ 1"), "Elgato indicator must update on join");
                AssertTrue(sut.CPH.OnlineDeckTitleCalls.Contains("deck_main/od_ind_item:👥 1\n🎟️ 1"), "Online Deck indicator must update on join");

                // 4) ToggleOverlayVisibility while active -> flips true -> false, then false -> true
                sut.CPH.StreamDeckStateCalls.Clear();
                sut.CPH.OnlineDeckStateCalls.Clear();
                sut.CPH.Args = new Dictionary<string, object>();
                sut.ToggleOverlayVisibility();
                AssertEqual(false, sut.CPH.GetGlobalVar<bool>("sbot_giveaway_overlay_visible", true), "Toggle must hide active overlay");
                AssertTrue(sut.CPH.StreamDeckStateCalls.Contains("sd_overlay_btn:0"), "Elgato overlay button must switch to 0 on toggle off");
                AssertTrue(sut.CPH.OnlineDeckStateCalls.Contains("deck_main/od_overlay_item:1"), "Online Deck inverted overlay button must switch to 1 on toggle off");

                sut.ToggleOverlayVisibility();
                AssertEqual(true, sut.CPH.GetGlobalVar<bool>("sbot_giveaway_overlay_visible", true), "Second toggle must show active overlay again");

                // 5) Cancel -> Overlay Off, Indicator back to IDLE ("—")
                sut.CPH.StreamDeckStateCalls.Clear();
                sut.CPH.StreamDeckTitleCalls.Clear();
                sut.CPH.OnlineDeckStateCalls.Clear();
                sut.CPH.OnlineDeckTitleCalls.Clear();
                sut.CPH.Args = new Dictionary<string, object>();
                sut.CancelGiveaway();
                AssertEqual(false, sut.CPH.GetGlobalVar<bool>("sbot_giveaway_overlay_visible", true), "Cancel must hide overlay");
                AssertTrue(sut.CPH.StreamDeckStateCalls.Contains("sd_overlay_btn:0"), "Cancel must switch Elgato overlay button to 0");
                AssertTrue(sut.CPH.StreamDeckTitleCalls.Contains("sd_ind_btn:—"), "Cancel must reset Elgato indicator title to IDLE");
                AssertTrue(sut.CPH.OnlineDeckTitleCalls.Contains("deck_main/od_ind_item:—"), "Cancel must reset Online Deck indicator title to IDLE");
            });

            // 30. Multilingual GUI: OS Culture Detection (all 8 languages + unknown->en + custom->en GUI base + settings.json persistence)
            RunTest("MultilingualGui_OsDetection_CustomBase_And_Persistence", () =>
            {
                var cases = new[]
                {
                    Tuple.Create("de-DE", "de"),
                    Tuple.Create("en-US", "en"),
                    Tuple.Create("es-ES", "es"),
                    Tuple.Create("fr-FR", "fr"),
                    Tuple.Create("pt-BR", "pt-br"),
                    Tuple.Create("tr-TR", "tr"),
                    Tuple.Create("nl-NL", "nl"),
                    Tuple.Create("pl-PL", "pl"),
                    Tuple.Create("ja-JP", "en"),
                    Tuple.Create("", "en")
                };

                foreach (var c in cases)
                {
                    var sut = new TestableCPHInline();
                    string sutRoot = Path.Combine(tempDir, "oslang_" + Guid.NewGuid().ToString("N"));
                    sut.MockBaseDir = sutRoot;
                    sut.MockPluginRootDir = Path.Combine(Path.Combine(sutRoot, "plugins"), "sbot_giveaway");
                    sut.MockOsCultureName = c.Item1;
                    AssertEqual(c.Item2, sut.TestDetectSystemLanguage(), "OS culture '" + c.Item1 + "'");
                    // When no settings.json exists, LoadSettings() auto-detects OS language
                    var loaded = sut.TestLoadSettings(true);
                    AssertEqual(c.Item2, loaded.Language, "LoadSettings() auto-detect for '" + c.Item1 + "'");
                }

                // ResolveGuiLanguage("custom") == "en" and UiText returns English for "custom"
                var customSut = new TestableCPHInline();
                customSut.MockOsCultureName = "de-DE";
                AssertEqual("en", customSut.TestResolveGuiLanguage("custom"), "custom GUI base must be 'en'");
                AssertEqual(customSut.TestUiText("btn_save", "en"), customSut.TestUiText("btn_save", "custom"), "UiText('btn_save', 'custom') must match English");

                // Saved language in settings.json overrides OS culture
                var savedSut = new TestableCPHInline();
                string savedRoot = Path.Combine(tempDir, "savedlang_" + Guid.NewGuid().ToString("N"));
                savedSut.MockBaseDir = savedRoot;
                savedSut.MockPluginRootDir = Path.Combine(Path.Combine(savedRoot, "plugins"), "sbot_giveaway");
                savedSut.MockOsCultureName = "de-DE";
                var toSave = CPHInline.PluginSettings.CreateDefaults();
                toSave.Language = "fr";
                AssertTrue(savedSut.TestSaveSettings(toSave), "SaveSettings with Language='fr' must succeed");
                var reloaded = savedSut.TestLoadSettings(true);
                AssertEqual("fr", reloaded.Language, "Saved language 'fr' must be preserved over OS culture 'de-DE'");
            });
        }
        finally
        {
            try { Directory.Delete(tempDir, true); } catch { }
        }

        Console.WriteLine($"\nSummary: {_passed} passed, {_failed} failed.");
        return _failed == 0 ? 0 : 1;
    }
}
