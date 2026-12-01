#!/usr/bin/env python3
"""
Builds and verifies the dual Streamer.bot export packages for sbot_giveaway:
  - import.sb : Full Initial Setup (Core Action, Settings - Config, Settings - Language,
                Viewer Commands, Mod/Control Commands, Tick Timer, Broadcaster-only Update Commands)
  - update.sb : Safe Core-Update (ONLY Core Action with identical GUIDs; preserves user Settings & Triggers)

Usage:
  python3 scripts/build_exports.py           # Generate import.sb and update.sb
  python3 scripts/build_exports.py --verify  # Verify import.sb, update.sb, main.cs, and README.md sync & integrity
"""

import argparse
import base64
import gzip
import json
import os
import re
import sys
import uuid

REPO_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MAIN_CS_PATH = os.path.join(REPO_ROOT, "main.cs")
IMPORT_SB_PATH = os.path.join(REPO_ROOT, "import.sb")
UPDATE_SB_PATH = os.path.join(REPO_ROOT, "update.sb")
README_PATH = os.path.join(REPO_ROOT, "README.md")

UUID_NAMESPACE = uuid.UUID("a3f28e41-5b09-4d1c-8c7e-202600000001")


def stable_guid(name: str) -> str:
    return str(uuid.uuid5(UUID_NAMESPACE, name))


# Fixed deterministic GUIDs (MUST remain stable across releases to prevent duplicates on re-import!)
CORE_ACTION_ID = stable_guid("action:core_engine")
CORE_CSHARP_SUBACTION_ID = stable_guid("subaction:core_csharp")
SETTINGS_CONFIG_ACTION_ID = stable_guid("action:settings_config")
SETTINGS_LANGUAGE_ACTION_ID = stable_guid("action:settings_language")
INIT_ACTION_ID = stable_guid("action:init")
UPDATE_CHECK_ACTION_ID = stable_guid("action:update_check")
UPDATE_DOWNLOAD_ACTION_ID = stable_guid("action:update_download")
JOIN_ACTION_ID = stable_guid("action:join")
CLAIM_ACTION_ID = stable_guid("action:claim")
MY_TICKETS_ACTION_ID = stable_guid("action:my_tickets")
CHECK_RANK_ACTION_ID = stable_guid("action:check_rank")
CONTROL_ACTION_ID = stable_guid("action:control")
TICK_TIMER_ACTION_ID = stable_guid("action:tick_timer")

# Matches DefaultTickTimerId in main.cs!
TICK_TIMER_ID = "d7a807d4-37f7-5b15-9942-34a1c3f90b10"
TICK_TIMER_QUEUE_ID = stable_guid("queue:giveaway_timer")

PORTABLE_REFERENCES = [
    r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\mscorlib.dll",
    r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.dll",
    r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Core.dll",
    r".\Newtonsoft.Json.dll",
]

FORBIDDEN_SECRET_PATTERNS = [
    r"C:\\Users\\",
    r"D:\\",
    r"eyJhbGci",
    r"ghp_",
    r"github_pat_",
    r"oauth:",
    r"Bearer ",
]


def extract_script_version(main_cs_text: str) -> str:
    m = re.search(r'private\s+const\s+string\s+ScriptVersion\s*=\s*"([^"]+)"\s*;', main_cs_text)
    if not m:
        raise ValueError("Could not find ScriptVersion constant in main.cs")
    return m.group(1)


def make_comment(value: str, color: str, guid: str, index: int, parent_id=None):
    return {
        "value": value,
        "color": color,
        "id": guid,
        "weight": 0.0,
        "type": 1009,
        "parentId": parent_id,
        "enabled": True,
        "index": index,
    }


def make_set_arg(var_name: str, value, guid: str, index: int, parent_id=None, enabled: bool = True):
    return {
        "variableName": var_name,
        "value": value,
        "autoType": False,
        "id": guid,
        "weight": 0.0,
        "type": 123,
        "parentId": parent_id,
        "enabled": enabled,
        "index": index,
    }


def make_group(name: str, color: str, guid: str, index: int, sub_actions: list, parent_id=None):
    return {
        "name": name,
        "color": color,
        "random": False,
        "subActions": sub_actions,
        "id": guid,
        "weight": 0.0,
        "type": 99900,
        "parentId": parent_id,
        "enabled": True,
        "index": index,
    }


def make_run_action(action_id: str, guid: str, index: int, parent_id=None):
    return {
        "actionId": action_id,
        "runImmedately": True,  # Exact Streamer.bot JSON key
        "id": guid,
        "weight": 0.0,
        "type": 4,
        "parentId": parent_id,
        "enabled": True,
        "index": index,
    }


def make_exec_method(method: str, guid: str, index: int, parent_id=None):
    return {
        "executeCodeId": CORE_CSHARP_SUBACTION_ID,
        "method": method,
        "runOnUiThread": False,
        "saveResultToVariable": False,
        "saveToVariable": None,
        "id": guid,
        "weight": 0.0,
        "type": 99998,
        "parentId": parent_id,
        "enabled": True,
        "index": index,
    }


def make_action(
    action_id: str,
    name: str,
    sub_actions: list,
    triggers: list = None,
    group: str = "[Giveaway] 00 - Core & Settings",
    queue_id: str = "00000000-0000-0000-0000-000000000000",
    exclude_from_history: bool = False,
    exclude_from_pending: bool = False,
):
    return {
        "id": action_id,
        "queue": queue_id,
        "enabled": True,
        "excludeFromHistory": exclude_from_history,
        "excludeFromPending": exclude_from_pending,
        "name": name,
        "group": group,
        "alwaysRun": False,
        "randomAction": False,
        "concurrent": False,
        "triggers": triggers if triggers is not None else [],
        "subActions": sub_actions,
        "collapsedGroups": [],
    }


def make_command(cmd_id: str, command_text: str, group: str = "[Giveaway]", sources: int = 3):
    return {
        "id": cmd_id,
        "name": command_text.splitlines()[0],
        "enabled": True,
        "include": False,
        "mode": 0,
        "command": command_text,
        "regexExplicitCapture": False,
        "location": 0,
        "ignoreBotAccount": True,
        "ignoreInternal": True,
        "sources": sources,
        "persistCounter": False,
        "persistUserCounter": False,
        "caseSensitive": False,
        "globalCooldown": 0,
        "userCooldown": 0,
        "group": group,
        "grantType": 0,
        "permittedUsers": [],
        "permittedGroups": [],
        "_uiIwwMNAAL8h4D3YWTFGiJcGDYdb": command_text,
    }


def make_command_trigger(cmd_id: str, trig_id: str):
    return {
        "commandId": cmd_id,
        "id": trig_id,
        "type": 401,
        "enabled": True,
        "exclusions": [],
    }


def make_timer_trigger(timer_id: str, trig_id: str):
    return {
        "timerId": timer_id,
        "id": trig_id,
        "type": 701,
        "enabled": True,
        "exclusions": [],
    }


def build_core_action(bytecode_b64: str):
    return make_action(
        action_id=CORE_ACTION_ID,
        name="[CORE] Giveaway Engine",
        group="[Giveaway] 00 - Core & Settings",
        sub_actions=[
            {
                "name": "Giveaway Core Engine",
                "description": None,
                "byteCode": bytecode_b64,
                "precompile": True,
                "delayStart": False,
                "saveResultToVariable": False,
                "saveToVariable": None,
                "references": list(PORTABLE_REFERENCES),
                "id": CORE_CSHARP_SUBACTION_ID,
                "weight": 0.0,
                "type": 99999,
                "parentId": None,
                "enabled": True,
                "index": 0,
            }
        ],
    )


def build_settings_config_action():
    def build_group(key, title, color, idx, items):
        gid = stable_guid(f"cfg_group:{key}")
        subs = []
        for i, (var_name, val) in enumerate(items):
            subs.append(make_set_arg(var_name, val, stable_guid(f"cfg:{var_name}"), i, parent_id=gid))
        return make_group(title, color, gid, idx, subs)

    groups = [
        build_group(
            "general",
            "1. General & Timing",
            "#00FFFF",
            1,
            [
                ("giveawayDefaultPrize", "Mystery Prize"),
                ("giveawayDefaultDurationMin", "5"),
                ("giveawayAutoDrawOnClose", "true"),
                ("giveawayDrawDurationMs", "6500"),
                ("giveawayOverlayAutoShow", "true"),
                ("giveawayOverlayAutoHideSec", "30"),
                ("giveawayJoinCommand", "!join"),
                ("giveawayWinnerActionName", ""),
                ("giveawayTickTimerId", TICK_TIMER_ID),
            ],
        ),
        build_group(
            "tickets",
            "2. Tickets & Role Multipliers",
            "#FFD700",
            2,
            [
                ("giveawayTicketCost", "100"),
                ("giveawayMinTicketsPerUser", "1"),
                ("giveawayMaxTicketsPerUser", "10"),
                ("giveawayAllowTopUp", "true"),
                ("giveawaySubMultiplier", "2.0"),
                ("giveawayVipMultiplier", "1.5"),
                ("giveawayFollowerMultiplier", "1.0"),
                ("giveawayMultiplierMode", "highest"),
            ],
        ),
        build_group(
            "currency",
            "3. Currency System (none / uservar / streamelements)",
            "#80FF00",
            3,
            [
                ("giveawayCurrencySystem", "uservar"),
                ("giveawayCurrencyVarName", "points"),
                ("giveawayCurrencyLabel", "Rubine"),
                ("giveawayStreamElementsChannelId", ""),
                ("giveawayRefundOnCancel", "true"),
            ],
        ),
        build_group(
            "eligibility",
            "4. Eligibility & Exclusions",
            "#FF9900",
            4,
            [
                ("giveawayExcludedGroups", "Bots"),
                ("giveawayExcludedUsers", ""),
                ("giveawayExcludeBroadcaster", "true"),
                ("giveawayRequireFollower", "false"),
                ("giveawayMinFollowDays", "0"),
                ("giveawayMinFollowMinutes", "0"),
                ("giveawayRequireSubscriber", "false"),
                ("giveawayRequireVip", "false"),
                ("giveawayRankSystemName", ""),
                ("giveawayRequiredRank", ""),
            ],
        ),
        build_group(
            "claim",
            "5. Winner Claim & Reminders",
            "#FF66CC",
            5,
            [
                ("giveawayRequireClaim", "true"),
                ("giveawayClaimCommand", "!claim"),
                ("giveawayClaimTimeoutSec", "60"),
                ("giveawayAutoRerollOnClaimTimeout", "false"),
                ("giveawayAnnounceEntries", "true"),
                ("giveawayReminderSeconds", "60,10"),
            ],
        ),
        build_group(
            "updater",
            "6. GitHub Update Checker",
            "#66CCFF",
            6,
            [
                ("giveawayCheckForUpdates", "true"),
                ("giveawayUpdateNotifyChat", "true"),
            ],
        ),
    ]

    sub_actions = [
        make_comment(
            "Configure Giveaway settings below. For StreamElements JWT, NEVER paste tokens here — place JWT in <Streamer.bot>\\plugins\\sbot_giveaway\\data\\streamelements_jwt.txt (or env var SBOT_GIVEAWAY_SE_JWT).",
            "#80FF00",
            stable_guid("cfg:header_comment"),
            0,
        )
    ] + groups

    return make_action(
        action_id=SETTINGS_CONFIG_ACTION_ID,
        name="Settings - Config",
        group="[Giveaway] 00 - Core & Settings",
        sub_actions=sub_actions,
    )


def build_settings_language_action():
    custom_root_id = stable_guid("lang:custom_root")

    def build_subgroup(key, title, color, idx, items):
        sg_id = stable_guid(f"lang_sub:{key}")
        subs = []
        for i, (k, v) in enumerate(items):
            subs.append(make_set_arg(k, v, stable_guid(f"lang_key:{k}"), i, parent_id=sg_id))
        return make_group(title, color, sg_id, idx, subs, parent_id=custom_root_id)

    subgroups = [
        build_subgroup(
            "lifecycle",
            "1. Giveaway Lifecycle & Status",
            "#80FF00",
            0,
            [
                ("langMsgOpened", "🎁 Giveaway gestartet: %prize%! Tippe %command% [Anzahl] (Preis: %cost% %currency%/Ticket, max. %maxTickets% Tickets | Laufzeit: %duration%)!"),
                ("langMsgOpenedFree", "🎁 Kostenloses Giveaway gestartet: %prize%! Tippe %command% [Anzahl] (max. %maxTickets% Tickets | Laufzeit: %duration%)!"),
                ("langMsgAlreadyOpen", "⚠️ Es läuft bereits ein Giveaway (%prize%)!"),
                ("langMsgNotOpen", "ℹ️ Aktuell ist kein Giveaway für Teilnahmen geöffnet."),
                ("langMsgNotActive", "ℹ️ Aktuell ist kein Giveaway aktiv."),
                ("langMsgClosed", "🔒 Giveaway '%prize%' geschlossen! Teilnehmer: %participants% | Tickets: %tickets%."),
                ("langMsgStatusOpen", "🎁 Giveaway '%prize%' läuft! Teilnehmer: %participants% | Tickets: %tickets% | Restzeit: %time% | Mitmachen: %command%"),
                ("langMsgStatusClosed", "🔒 Giveaway '%prize%' ist geschlossen (%participants% Teilnehmer, %tickets% Tickets) – bereit zur Ziehung (!giveaway draw)."),
                ("langMsgStatusPendingClaim", "⏳ Giveaway '%prize%' wartet auf %user%! Tippe %claimCommand% (noch %seconds%s)."),
                ("langMsgStatusClaimed", "🏆 Giveaway '%prize%' wurde von %user% gewonnen und bestätigt!"),
                ("langMsgCancelled", "🚫 Giveaway '%prize%' wurde abgebrochen (Erstattungen: %refunded%)."),
                ("langMsgReset", "🧹 Giveaway wurde zurückgesetzt."),
                ("langMsgReminder", "⏰ Nur noch %time% für das Giveaway '%prize%'! Jetzt noch mit %command% teilnehmen!"),
                ("langMsgUserExcludedAdmin", "🚫 %target% wurde für Giveaways ausgeschlossen."),
                ("langMsgUserUnexcludedAdmin", "✅ Ausschluss für %target% wurde aufgehoben."),
            ],
        ),
        build_subgroup(
            "entries",
            "2. Entry, Tickets & Currency",
            "#FFD700",
            1,
            [
                ("langMsgJoined", "🎟️ %user% hat %added% Ticket(s) gekauft (-%cost% %currency%)! Gesamt: %tickets% Tickets (%multiplier%, Chance: %chance%%)."),
                ("langMsgJoinedFree", "🎟️ %user% nimmt mit %tickets% Ticket(s) teil (%multiplier%, Chance: %chance%%)!"),
                ("langMsgInvalidTicketCount", "❌ %user%, bitte gib eine gültige Ticket-Anzahl zwischen %min% und %max% an."),
                ("langMsgAlreadyEntered", "ℹ️ %user%, du nimmst bereits mit %tickets% Ticket(s) teil."),
                ("langMsgMaxTicketsReached", "⚠️ %user%, maximal %maxTickets% Ticket(s) pro Person erlaubt."),
                ("langMsgInsufficientCurrency", "❌ %user%, nicht genug %currency%! Benötigt: %cost%, Guthaben: %balance%."),
                ("langMsgCurrencyError", "⚠️ %user%, Währungsprüfung fehlgeschlagen. Bitte später erneut versuchen."),
                ("langMsgMyTickets", "🎟️ %user%: %tickets%/%maxTickets% Tickets (%multiplier%) | Gewinnchance: %chance%% (%totalParticipants% Teilnehmer)."),
                ("langMsgNotEntered", "ℹ️ %user%, du bist noch nicht im Giveaway. Tippe %command% zum Mitmachen!"),
            ],
        ),
        build_subgroup(
            "eligibility",
            "3. Eligibility & Exclusions",
            "#FF9900",
            2,
            [
                ("langMsgExcluded", "🚫 %user%, dein Account ist von diesem Giveaway ausgeschlossen."),
                ("langMsgRequireFollower", "❌ %user%, für dieses Giveaway musst du dem Kanal folgen!"),
                ("langMsgRequireFollowAge", "❌ %user%, du musst dem Kanal mindestens %required% folgen, um teilzunehmen!"),
                ("langMsgFollowInfoMissing", "⚠️ %user%, Follow-Status konnte nicht geprüft werden (Streamer.bot-Setup prüfen)."),
                ("langMsgRequireSub", "❌ %user%, dieses Giveaway ist nur für Subscriber!"),
                ("langMsgRequireVip", "❌ %user%, dieses Giveaway ist nur für VIPs!"),
                ("langMsgRequireRank", "❌ %user%, du benötigst mindestens den Rang \"%required%\" im System %system% (aktuell: %rank%, noch %needed% Punkte fehlen)!"),
                ("langMsgRankCheckEligible", "✅ %user%, dein %system%-Rang ist \"%rank%\" (%points% Punkte) – du bist für das Giveaway berechtigt!"),
                ("langMsgRankCheckNotEligible", "⏳ %user%, dein %system%-Rang ist \"%rank%\" (%points%/%requiredPoints% Punkte) – dir fehlen noch %needed% Punkte für \"%required%\"!"),
                ("langMsgRankCheckDisabled", "ℹ️ %user%, aktuell ist kein Rang-System für das Giveaway erforderlich."),
                ("langMsgRankSystemNotFound", "⚠️ %user%, das Rang-System \"%system%\" wurde in Streamer.bot nicht gefunden."),
            ],
        ),
        build_subgroup(
            "drawing",
            "4. Drawing, Claim & Reroll",
            "#FF66CC",
            3,
            [
                ("langMsgNoParticipants", "ℹ️ Keine Teilnehmer im Giveaway '%prize%' – Ziehung nicht möglich."),
                ("langMsgNoEligibleReroll", "ℹ️ Keine weiteren Teilnehmer für einen Reroll in '%prize%' übrig."),
                ("langMsgDrawing", "🎲 Ziehung für '%prize%' läuft... Viel Glück!"),
                ("langMsgWinnerClaim", "🎉 Gewinner für '%prize%': %user% (%tickets% Tickets, %chance%% Chance)! Tippe %claimCommand% innerhalb von %seconds%s zum Bestätigen!"),
                ("langMsgWinnerInstant", "🏆 Herzlichen Glückwunsch %user%! Du gewinnst '%prize%' (%tickets% Tickets, %chance%% Chance)!"),
                ("langMsgClaimed", "✅ %user% hat den Gewinn '%prize%' erfolgreich bestätigt! Herzlichen Glückwunsch!"),
                ("langMsgClaimTimeout", "⌛ %user% hat '%prize%' nicht rechtzeitig bestätigt! Nutze !giveaway reroll für einen neuen Gewinner."),
                ("langMsgClaimTimeoutReroll", "⌛ %user% hat '%prize%' nicht rechtzeitig bestätigt! Starte automatischen Reroll..."),
            ],
        ),
        build_subgroup(
            "updater",
            "5. Update System & Permissions",
            "#66CCFF",
            4,
            [
                ("langMsgPermissionDenied", "❌ %user%, du hast keine Berechtigung für diesen Befehl! (Nur Moderatoren/Broadcaster)"),
                ("langMsgUpdateAvailable", "🔔 Giveaway-Update verfügbar! Aktuell: v%currentVersion% → Neu: v%latestVersion% | %url%"),
                ("langMsgUpdateUpToDate", "✅ Giveaway ist auf dem neuesten Stand (v%currentVersion%)."),
                ("langMsgUpdateCheckFailed", "⚠️ Update-Prüfung fehlgeschlagen (aktuell: v%currentVersion%). Details im Streamer.bot-Log."),
                ("langMsgUpdateDenied", "❌ %user%, nur der Broadcaster darf den Update-Check ausführen!"),
                ("langMsgUpdateDownloadSuccess", "📦 Update v%latestVersion% gespeichert (%filePath%) & in die Zwischenablage kopiert! In Streamer.bot: Import → Strg+V → Import."),
                ("langMsgUpdateDownloadFileOnly", "📦 Update v%latestVersion% gespeichert unter: %filePath% (Inhalt kopieren → Streamer.bot → Import)."),
                ("langMsgUpdateDownloadFailed", "❌ Download von Update v%latestVersion% fehlgeschlagen. Details im Streamer.bot-Log."),
                ("langMsgUpdateDownloadDenied", "❌ %user%, nur der Broadcaster darf das Update herunterladen!"),
            ],
        ),
    ]

    return make_action(
        action_id=SETTINGS_LANGUAGE_ACTION_ID,
        name="Settings - Language",
        group="[Giveaway] 00 - Core & Settings",
        sub_actions=[
            make_comment(
                "Available Built-in Languages: custom, de (German), en (English), es (Spanish), fr (French), pt-br (Portuguese), tr (Turkish), nl (Dutch), pl (Polish)",
                "#80FF00",
                stable_guid("lang:comment"),
                0,
            ),
            make_set_arg("giveawayLanguage", "de", stable_guid("lang:arg"), 1),
            make_group(
                "Custom Language: Only applies when %giveawayLanguage% is set to 'custom'",
                "#00FFFF",
                custom_root_id,
                2,
                subgroups,
            ),
        ],
    )


def build_export_objects(main_cs_bytes: bytes, version: str):
    bytecode_b64 = base64.b64encode(main_cs_bytes).decode("ascii")
    core_action = build_core_action(bytecode_b64)

    # Commands
    cmd_join_id = stable_guid("cmd:join")
    cmd_claim_id = stable_guid("cmd:claim")
    cmd_tickets_id = stable_guid("cmd:tickets")
    cmd_rank_id = stable_guid("cmd:giveawayRank")
    cmd_control_id = stable_guid("cmd:giveaway")
    cmd_update_id = stable_guid("cmd:giveawayUpdate")
    cmd_getupdate_id = stable_guid("cmd:giveawayGetUpdate")

    commands = [
        make_command(cmd_join_id, "!join\r\n!enter", "[Giveaway]"),
        make_command(cmd_claim_id, "!claim", "[Giveaway]"),
        make_command(cmd_tickets_id, "!tickets\r\n!mychance", "[Giveaway]"),
        make_command(cmd_rank_id, "!giveawayrank", "[Giveaway]"),
        make_command(cmd_control_id, "!giveaway", "[Giveaway]", sources=7),
        make_command(cmd_update_id, "!giveawayUpdate", "[Giveaway]"),
        make_command(cmd_getupdate_id, "!giveawayGetUpdate", "[Giveaway]"),
    ]

    timers = [
        {
            "id": TICK_TIMER_ID,
            "name": "Giveaway Tick Timer",
            "enabled": False,
            "repeat": True,
            "interval": 1,
            "randomInterval": False,
            "upperInterval": 0,
            "lines": 0,
            "counter": 0,
        }
    ]

    actions = [
        core_action,
        build_settings_config_action(),
        build_settings_language_action(),
        make_action(
            action_id=INIT_ACTION_ID,
            name="[INIT] Initialize Giveaway",
            group="[Giveaway] 00 - Core & Settings",
            sub_actions=[
                make_run_action(SETTINGS_CONFIG_ACTION_ID, stable_guid("sub:init_cfg"), 0),
                make_run_action(SETTINGS_LANGUAGE_ACTION_ID, stable_guid("sub:init_lang"), 1),
                make_exec_method("InitGiveaway", stable_guid("sub:init_exec"), 2),
            ],
        ),
        make_action(
            action_id=UPDATE_CHECK_ACTION_ID,
            name="[UPDATE] Check For Update",
            group="[Giveaway] 00 - Core & Settings",
            triggers=[make_command_trigger(cmd_update_id, stable_guid("trig:update"))],
            sub_actions=[
                make_run_action(SETTINGS_CONFIG_ACTION_ID, stable_guid("sub:upd_cfg"), 0),
                make_run_action(SETTINGS_LANGUAGE_ACTION_ID, stable_guid("sub:upd_lang"), 1),
                make_exec_method("CheckUpdateManual", stable_guid("sub:upd_exec"), 2),
            ],
        ),
        make_action(
            action_id=UPDATE_DOWNLOAD_ACTION_ID,
            name="[UPDATE] Download Update",
            group="[Giveaway] 00 - Core & Settings",
            triggers=[make_command_trigger(cmd_getupdate_id, stable_guid("trig:getupdate"))],
            sub_actions=[
                make_run_action(SETTINGS_CONFIG_ACTION_ID, stable_guid("sub:dl_cfg"), 0),
                make_run_action(SETTINGS_LANGUAGE_ACTION_ID, stable_guid("sub:dl_lang"), 1),
                make_exec_method("DownloadUpdate", stable_guid("sub:dl_exec"), 2),
            ],
        ),
        make_action(
            action_id=JOIN_ACTION_ID,
            name="[Giveaway] Join / Buy Tickets",
            group="[Giveaway] 01 - Viewer Commands",
            triggers=[make_command_trigger(cmd_join_id, stable_guid("trig:join"))],
            sub_actions=[
                make_comment(
                    "OPTIONAL (for Follower / Follow-Age criteria): Add 'Twitch -> Followers -> Get Follow Age Info for Target' (Source: User) RIGHT ABOVE Execute C# Method: JoinGiveaway.",
                    "#FFAA00",
                    stable_guid("sub:join_follow_hint"),
                    0,
                ),
                make_exec_method("JoinGiveaway", stable_guid("sub:join_exec"), 1),
            ],
        ),
        make_action(
            action_id=CLAIM_ACTION_ID,
            name="[Giveaway] Claim Prize",
            group="[Giveaway] 01 - Viewer Commands",
            triggers=[make_command_trigger(cmd_claim_id, stable_guid("trig:claim"))],
            sub_actions=[
                make_exec_method("ClaimGiveaway", stable_guid("sub:claim_exec"), 0),
            ],
        ),
        make_action(
            action_id=MY_TICKETS_ACTION_ID,
            name="[Giveaway] My Tickets & Chance",
            group="[Giveaway] 01 - Viewer Commands",
            triggers=[make_command_trigger(cmd_tickets_id, stable_guid("trig:tickets"))],
            sub_actions=[
                make_exec_method("CheckMyTickets", stable_guid("sub:tickets_exec"), 0),
            ],
        ),
        make_action(
            action_id=CHECK_RANK_ACTION_ID,
            name="[Giveaway] Check Rank",
            group="[Giveaway] 01 - Viewer Commands",
            triggers=[make_command_trigger(cmd_rank_id, stable_guid("trig:rank"))],
            sub_actions=[
                make_exec_method("CheckGiveawayRank", stable_guid("sub:rank_exec"), 0),
            ],
        ),
        make_action(
            action_id=CONTROL_ACTION_ID,
            name="[Giveaway] Control Command",
            group="[Giveaway] 02 - Mod & Control",
            triggers=[make_command_trigger(cmd_control_id, stable_guid("trig:control"))],
            sub_actions=[
                make_run_action(SETTINGS_CONFIG_ACTION_ID, stable_guid("sub:ctrl_cfg"), 0),
                make_run_action(SETTINGS_LANGUAGE_ACTION_ID, stable_guid("sub:ctrl_lang"), 1),
                make_exec_method("HandleGiveawayCommand", stable_guid("sub:ctrl_exec"), 2),
            ],
        ),
        make_action(
            action_id=TICK_TIMER_ACTION_ID,
            name="[Giveaway] Tick Timer",
            group="[Giveaway] 02 - Mod & Control",
            queue_id=TICK_TIMER_QUEUE_ID,
            exclude_from_history=True,
            exclude_from_pending=True,
            triggers=[make_timer_trigger(TICK_TIMER_ID, stable_guid("trig:tick_timer"))],
            sub_actions=[
                make_exec_method("TimerTick", stable_guid("sub:tick_exec"), 0),
            ],
        ),
    ]

    queues = [
        {
            "id": TICK_TIMER_QUEUE_ID,
            "name": "Giveaway Timer",
            "blocking": True,
        }
    ]

    full_import = {
        "meta": {
            "name": "sbot_giveaway (Full Setup)",
            "author": "NEoShadow02",
            "version": version,
            "description": "Weighted Ticket Giveaway System for Streamer.bot (8 Languages, UserVar + StreamElements, Eligibility Filters, !claim & Zelda BotW Overlay Sync)",
            "autoRunAction": INIT_ACTION_ID,
            "minimumVersion": None,
        },
        "data": {
            "actions": actions,
            "queues": queues,
            "commands": commands,
            "websocketServers": [],
            "websocketClients": [],
            "timers": timers,
        },
        "version": 24,
        "exportedFrom": "1.0.7",
        "minimumVersion": "1.0.0-alpha.1",
    }

    safe_update = {
        "meta": {
            "name": "sbot_giveaway (Safe Core Update)",
            "author": "NEoShadow02",
            "version": version,
            "description": "Core Engine update only — preserves Settings - Config, Settings - Language, Commands and custom Triggers.",
            "autoRunAction": None,
            "minimumVersion": None,
        },
        "data": {
            "actions": [core_action],
            "queues": [],
            "commands": [],
            "websocketServers": [],
            "websocketClients": [],
            "timers": [],
        },
        "version": 24,
        "exportedFrom": "1.0.7",
        "minimumVersion": "1.0.0-alpha.1",
    }

    return full_import, safe_update


def encode_sb(obj: dict) -> str:
    json_bytes = json.dumps(obj, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
    payload = b"SBAE" + gzip.compress(json_bytes, compresslevel=9, mtime=0)
    sb_string = base64.b64encode(payload).decode("ascii")
    if not sb_string.startswith("U0JBRR+LCAAAAAAA"):
        raise AssertionError("Encoded .sb string does not start with deterministic SBAE GZip header!")
    return sb_string


def decode_sb(sb_string: str) -> dict:
    raw = base64.b64decode(sb_string.strip())
    if raw[:4] != b"SBAE":
        raise ValueError("Missing SBAE magic header")
    return json.loads(gzip.decompress(raw[4:]).decode("utf-8"))


def scan_forbidden_secrets(text: str, label: str):
    for pat in FORBIDDEN_SECRET_PATTERNS:
        if re.search(pat, text):
            raise AssertionError(f"Forbidden pattern '{pat}' found in {label}!")


def verify_package(sb_path: str, expected_main_bytes: bytes, expected_version: str, is_update: bool):
    with open(sb_path, "r", encoding="ascii") as f:
        sb_text = f.read().strip()

    assert sb_text.startswith("U0JBRR+LCAAAAAAA"), f"{sb_path}: invalid SBAE+GZip header"
    obj = decode_sb(sb_text)

    assert obj.get("version") == 24, f"{sb_path}: root version must be 24"
    assert obj.get("exportedFrom") == "1.0.7", f"{sb_path}: exportedFrom must be 1.0.7"
    assert obj.get("minimumVersion") == "1.0.0-alpha.1", f"{sb_path}: minimumVersion missing"
    assert obj["meta"]["version"] == expected_version, f"{sb_path}: meta.version mismatch"

    raw_json_str = json.dumps(obj, ensure_ascii=False)
    scan_forbidden_secrets(raw_json_str, os.path.basename(sb_path))

    actions = obj["data"]["actions"]
    commands = obj["data"]["commands"]
    timers = obj["data"]["timers"]

    if is_update:
        assert len(actions) == 1, "update.sb must contain ONLY the Core Engine action"
        assert len(commands) == 0 and len(timers) == 0, "update.sb must not contain commands or timers"

    core = [a for a in actions if a["id"] == CORE_ACTION_ID]
    assert len(core) == 1, f"{sb_path}: missing core action GUID {CORE_ACTION_ID}"
    cs_subs = [s for s in core[0]["subActions"] if s.get("type") == 99999]
    assert len(cs_subs) == 1 and cs_subs[0]["id"] == CORE_CSHARP_SUBACTION_ID, f"{sb_path}: core C# subaction GUID mismatch"

    embedded_bytes = base64.b64decode(cs_subs[0]["byteCode"])
    assert embedded_bytes == expected_main_bytes, f"{sb_path}: byteCode does not match main.cs byte-for-byte!"

    if not is_update:
        action_ids = {a["id"] for a in actions}
        cmd_ids = {c["id"] for c in commands}
        timer_ids = {t["id"] for t in timers}
        assert TICK_TIMER_ID in timer_ids, "Tick timer GUID missing"

        def walk_subs(subs):
            for s in subs:
                if s.get("type") == 4:
                    assert s["actionId"] in action_ids, f"Broken RunAction target: {s['actionId']}"
                if s.get("type") == 99998:
                    assert s["executeCodeId"] == CORE_CSHARP_SUBACTION_ID, "Broken ExecuteCSharpMethod executeCodeId"
                if s.get("subActions"):
                    walk_subs(s["subActions"])

        for a in actions:
            walk_subs(a.get("subActions", []))
            for t in a.get("triggers", []):
                if t.get("type") == 401:
                    assert t["commandId"] in cmd_ids, f"Broken command trigger: {t['commandId']}"
                if t.get("type") == 701:
                    assert t["timerId"] in timer_ids, f"Broken timer trigger: {t['timerId']}"

    return sb_text


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--verify", action="store_true", help="Verify import.sb, update.sb, main.cs, and README.md")
    args = parser.parse_args()

    with open(MAIN_CS_PATH, "rb") as f:
        main_cs_bytes = f.read()
    main_cs_text = main_cs_bytes.decode("utf-8")
    version = extract_script_version(main_cs_text)

    if args.verify:
        import_sb = verify_package(IMPORT_SB_PATH, main_cs_bytes, version, is_update=False)
        verify_package(UPDATE_SB_PATH, main_cs_bytes, version, is_update=True)

        if os.path.exists(README_PATH):
            with open(README_PATH, "r", encoding="utf-8") as f:
                readme = f.read()
            m = re.search(r"<details>.*?```text\s*\n(U0JBRR[^\s`]+)\s*\n```.*?</details>", readme, re.DOTALL)
            assert m is not None, "README.md missing <details> import.sb code block!"
            assert m.group(1).strip() == import_sb, "README.md inline import string is out of sync with import.sb!"

        print(f"[OK] Verified import.sb, update.sb, main.cs, and README.md (v{version}).")
        return 0

    full_obj, update_obj = build_export_objects(main_cs_bytes, version)
    import_sb = encode_sb(full_obj)
    update_sb = encode_sb(update_obj)

    with open(IMPORT_SB_PATH, "w", encoding="ascii", newline="\n") as f:
        f.write(import_sb + "\n")
    with open(UPDATE_SB_PATH, "w", encoding="ascii", newline="\n") as f:
        f.write(update_sb + "\n")

    print(f"[OK] Generated import.sb ({len(import_sb)} chars) and update.sb ({len(update_sb)} chars) for v{version}.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
