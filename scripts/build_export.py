#!/usr/bin/env python3
"""
Builds and verifies the dual Streamer.bot export packages for sbot_giveaway:
  - import.sb : Full Initial Setup (Core Action, Settings - Open GUI,
                Viewer Commands, Mod/Control Commands, Tick Timer, Broadcaster-only Update Commands)
  - update.sb : Safe Core-Update (ONLY Core Action with identical GUIDs; preserves user settings.json & Triggers)

Usage:
  python3 scripts/build_exports.py           # Generate import.sb, update.sb, and sync README.md
  python3 scripts/build_exports.py --verify  # Verify import.sb, update.sb, main.cs, XAML, and README.md sync & integrity
"""

import argparse
import base64
import gzip
import hashlib
import json
import os
import re
import sys
import uuid
import xml.etree.ElementTree as ET

REPO_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MAIN_CS_PATH = os.path.join(REPO_ROOT, "main.cs")
IMPORT_SB_PATH = os.path.join(REPO_ROOT, "import.sb")
UPDATE_SB_PATH = os.path.join(REPO_ROOT, "update.sb")
SHA256SUMS_PATH = os.path.join(REPO_ROOT, "SHA256SUMS")
README_PATH = os.path.join(REPO_ROOT, "README.md")
CATALOG_JSON_PATH = os.path.join(REPO_ROOT, "plugin.catalog.json")

UUID_NAMESPACE = uuid.UUID("a3f28e41-5b09-4d1c-8c7e-202600000001")


def stable_guid(name: str) -> str:
    return str(uuid.uuid5(UUID_NAMESPACE, name))


# Fixed deterministic GUIDs (MUST remain stable across releases to prevent duplicates on re-import!)
CORE_ACTION_ID = stable_guid("action:core_engine")
CORE_CSHARP_SUBACTION_ID = stable_guid("subaction:core_csharp")
SETTINGS_OPEN_GUI_ACTION_ID = stable_guid("action:settings_open_gui")
INIT_ACTION_ID = stable_guid("action:init")
UPDATE_CHECK_ACTION_ID = stable_guid("action:update_check")
UPDATE_DOWNLOAD_ACTION_ID = stable_guid("action:update_download")
JOIN_ACTION_ID = stable_guid("action:join")
CLAIM_ACTION_ID = stable_guid("action:claim")
MY_TICKETS_ACTION_ID = stable_guid("action:my_tickets")
CHECK_RANK_ACTION_ID = stable_guid("action:check_rank")
CONTROL_ACTION_ID = stable_guid("action:control")
TICK_TIMER_ACTION_ID = stable_guid("action:tick_timer")
DECK_OVERLAY_TOGGLE_ACTION_ID = stable_guid("action:deck_overlay_toggle")
DECK_START_TEMPLATE_ACTION_ID = stable_guid("action:deck_start_template")
DECK_CLOSE_ACTION_ID = stable_guid("action:deck_close")
DECK_DRAW_ACTION_ID = stable_guid("action:deck_draw")
DECK_REROLL_ACTION_ID = stable_guid("action:deck_reroll")
DECK_CANCEL_ACTION_ID = stable_guid("action:deck_cancel")

# Matches DefaultTickTimerId in main.cs!
TICK_TIMER_ID = "d7a807d4-37f7-5b15-9942-34a1c3f90b10"
TICK_TIMER_QUEUE_ID = stable_guid("queue:giveaway_timer")

PORTABLE_REFERENCES = [
    r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\mscorlib.dll",
    r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.dll",
    r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Core.dll",
    r".\Newtonsoft.Json.dll",
    r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationFramework.dll",
    r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll",
    r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll",
    r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Xaml.dll",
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


def make_twitch_follow_age_subaction(guid: str, index: int = 0, parent_id=None):
    return {
        "sourceType": 0,
        "variableName": "",
        "id": guid,
        "weight": 0.0,
        "type": 2002,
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
        name="[Giveaway] - Core - Main Engine",
        group="[sbot_giveaway] Giveaway - Core",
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


def build_settings_open_gui_action():
    return make_action(
        action_id=SETTINGS_OPEN_GUI_ACTION_ID,
        name="[Giveaway] - Settings GUI - Open GUI",
        group="[sbot_giveaway] Giveaway - Settings GUI",
        triggers=[
            {
                "variables": {},
                "id": stable_guid("trig:settings_open_gui_test"),
                "type": 702,
                "enabled": True,
                "exclusions": [],
            }
        ],
        sub_actions=[
            make_comment(
                "Right-click the Test Trigger above -> 'Test Trigger' to open the native Dark-Mode Settings GUI (settings.json + 10 backups + 8 languages + Dual-Channel Updater + Changelog).",
                "#80FF00",
                stable_guid("sub:gui_comment"),
                0,
            ),
            make_exec_method("OpenSettingsGui", stable_guid("sub:gui_exec"), 1),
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
        make_command(cmd_join_id, "!join\r\n!enter", "[sbot_giveaway] Giveaway"),
        make_command(cmd_claim_id, "!claim", "[sbot_giveaway] Giveaway"),
        make_command(cmd_tickets_id, "!tickets\r\n!mychance", "[sbot_giveaway] Giveaway"),
        make_command(cmd_rank_id, "!giveawayrank", "[sbot_giveaway] Giveaway"),
        make_command(cmd_control_id, "!giveaway", "[sbot_giveaway] Giveaway", sources=7),
        make_command(cmd_update_id, "!giveawayUpdate", "[sbot_giveaway] Giveaway"),
        make_command(cmd_getupdate_id, "!giveawayGetUpdate", "[sbot_giveaway] Giveaway"),
    ]

    timers = [
        {
            "id": TICK_TIMER_ID,
            "name": "[Giveaway] - Timer - Tick",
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
        build_settings_open_gui_action(),
        make_action(
            action_id=INIT_ACTION_ID,
            name="[Giveaway] - Core - Initialize",
            group="[sbot_giveaway] Giveaway - Core",
            sub_actions=[
                make_exec_method("InitGiveaway", stable_guid("sub:init_exec"), 0),
            ],
        ),
        make_action(
            action_id=UPDATE_CHECK_ACTION_ID,
            name="[Giveaway] - Core - Update Check (!giveawayUpdate)",
            group="[sbot_giveaway] Giveaway - Core",
            triggers=[make_command_trigger(cmd_update_id, stable_guid("trig:update"))],
            sub_actions=[
                make_exec_method("CheckUpdateManual", stable_guid("sub:upd_exec"), 0),
            ],
        ),
        make_action(
            action_id=UPDATE_DOWNLOAD_ACTION_ID,
            name="[Giveaway] - Core - Update Download (!giveawayGetUpdate)",
            group="[sbot_giveaway] Giveaway - Core",
            triggers=[make_command_trigger(cmd_getupdate_id, stable_guid("trig:getupdate"))],
            sub_actions=[
                make_exec_method("DownloadUpdate", stable_guid("sub:dl_exec"), 0),
            ],
        ),
        make_action(
            action_id=JOIN_ACTION_ID,
            name="[Giveaway] - Join / Buy Tickets",
            group="[sbot_giveaway] Giveaway - Viewer Commands",
            triggers=[make_command_trigger(cmd_join_id, stable_guid("trig:join"))],
            sub_actions=[
                make_twitch_follow_age_subaction(stable_guid("sub:join_follow_age"), 0),
                make_exec_method("JoinGiveaway", stable_guid("sub:join_exec"), 1),
            ],
        ),
        make_action(
            action_id=CLAIM_ACTION_ID,
            name="[Giveaway] - Claim Prize",
            group="[sbot_giveaway] Giveaway - Viewer Commands",
            triggers=[make_command_trigger(cmd_claim_id, stable_guid("trig:claim"))],
            sub_actions=[
                make_exec_method("ClaimGiveaway", stable_guid("sub:claim_exec"), 0),
            ],
        ),
        make_action(
            action_id=MY_TICKETS_ACTION_ID,
            name="[Giveaway] - My Tickets & Chance",
            group="[sbot_giveaway] Giveaway - Viewer Commands",
            triggers=[make_command_trigger(cmd_tickets_id, stable_guid("trig:tickets"))],
            sub_actions=[
                make_exec_method("CheckMyTickets", stable_guid("sub:tickets_exec"), 0),
            ],
        ),
        make_action(
            action_id=CHECK_RANK_ACTION_ID,
            name="[Giveaway] - Check Rank",
            group="[sbot_giveaway] Giveaway - Viewer Commands",
            triggers=[make_command_trigger(cmd_rank_id, stable_guid("trig:rank"))],
            sub_actions=[
                make_exec_method("CheckGiveawayRank", stable_guid("sub:rank_exec"), 0),
            ],
        ),
        make_action(
            action_id=CONTROL_ACTION_ID,
            name="[Giveaway] - Control Command",
            group="[sbot_giveaway] Giveaway - Mod & Control",
            triggers=[make_command_trigger(cmd_control_id, stable_guid("trig:control"))],
            sub_actions=[
                make_exec_method("HandleGiveawayCommand", stable_guid("sub:ctrl_exec"), 0),
            ],
        ),
        make_action(
            action_id=TICK_TIMER_ACTION_ID,
            name="[Giveaway] - Tick Timer",
            group="[sbot_giveaway] Giveaway - Mod & Control",
            queue_id=TICK_TIMER_QUEUE_ID,
            exclude_from_history=True,
            exclude_from_pending=True,
            triggers=[make_timer_trigger(TICK_TIMER_ID, stable_guid("trig:tick_timer"))],
            sub_actions=[
                make_exec_method("TimerTick", stable_guid("sub:tick_exec"), 0),
            ],
        ),
        make_action(
            action_id=DECK_OVERLAY_TOGGLE_ACTION_ID,
            name="[Giveaway] - Overlay Toggle (Stream Deck / Online Deck)",
            group="[sbot_giveaway] Giveaway - Deck Actions",
            sub_actions=[
                make_comment(
                    "Optional Deck Trigger: Bind this action to an Elgato Stream Deck Action Switch or Online Deck Toggle button. Configure Button/Deck/Item IDs in Settings GUI -> Tab 1 -> Deck Sync.",
                    "#38BDF8",
                    stable_guid("sub:deck_overlay_toggle_comment"),
                    0,
                ),
                make_exec_method("ToggleOverlayVisibility", stable_guid("sub:deck_overlay_toggle_exec"), 1),
            ],
        ),
        make_action(
            action_id=DECK_START_TEMPLATE_ACTION_ID,
            name="[Giveaway] - Start Template (Stream Deck / Online Deck)",
            group="[sbot_giveaway] Giveaway - Deck Actions",
            sub_actions=[
                make_comment(
                    "Optional Deck Trigger: Bind to a Stream Deck / Online Deck button. Pass argument 'giveawayTemplate' = <templateKey> (or leave empty for Default Template).",
                    "#38BDF8",
                    stable_guid("sub:deck_start_template_comment"),
                    0,
                ),
                make_exec_method("StartGiveaway", stable_guid("sub:deck_start_template_exec"), 1),
            ],
        ),
        make_action(
            action_id=DECK_CLOSE_ACTION_ID,
            name="[Giveaway] - Close (Stream Deck / Online Deck)",
            group="[sbot_giveaway] Giveaway - Deck Actions",
            sub_actions=[
                make_comment(
                    "Optional Deck Trigger: Bind to a Stream Deck / Online Deck button to close ticket entries for the active giveaway.",
                    "#38BDF8",
                    stable_guid("sub:deck_close_comment"),
                    0,
                ),
                make_exec_method("CloseGiveaway", stable_guid("sub:deck_close_exec"), 1),
            ],
        ),
        make_action(
            action_id=DECK_DRAW_ACTION_ID,
            name="[Giveaway] - Draw Winner (Stream Deck / Online Deck)",
            group="[sbot_giveaway] Giveaway - Deck Actions",
            sub_actions=[
                make_comment(
                    "Optional Deck Trigger: Bind to a Stream Deck / Online Deck button to draw a winner.",
                    "#38BDF8",
                    stable_guid("sub:deck_draw_comment"),
                    0,
                ),
                make_exec_method("DrawWinner", stable_guid("sub:deck_draw_exec"), 1),
            ],
        ),
        make_action(
            action_id=DECK_REROLL_ACTION_ID,
            name="[Giveaway] - Reroll Winner (Stream Deck / Online Deck)",
            group="[sbot_giveaway] Giveaway - Deck Actions",
            sub_actions=[
                make_comment(
                    "Optional Deck Trigger: Bind to a Stream Deck / Online Deck button to reroll the current winner.",
                    "#38BDF8",
                    stable_guid("sub:deck_reroll_comment"),
                    0,
                ),
                make_exec_method("RerollWinner", stable_guid("sub:deck_reroll_exec"), 1),
            ],
        ),
        make_action(
            action_id=DECK_CANCEL_ACTION_ID,
            name="[Giveaway] - Cancel (Stream Deck / Online Deck)",
            group="[sbot_giveaway] Giveaway - Deck Actions",
            sub_actions=[
                make_comment(
                    "Optional Deck Trigger: Bind to a Stream Deck / Online Deck button to cancel the active giveaway (refunds tickets if RefundOnCancel is enabled).",
                    "#38BDF8",
                    stable_guid("sub:deck_cancel_comment"),
                    0,
                ),
                make_exec_method("CancelGiveaway", stable_guid("sub:deck_cancel_exec"), 1),
            ],
        ),
    ]

    queues = [
        {
            "id": TICK_TIMER_QUEUE_ID,
            "name": "[Giveaway] - Queue - Timer",
            "blocking": True,
        }
    ]

    full_import = {
        "meta": {
            "name": "sbot_giveaway (Full Setup)",
            "author": "NEoShadow02",
            "version": version,
            "description": "Weighted Ticket Giveaway System for Streamer.bot (v2.0 WPF Dark-Mode Settings GUI, settings.json, 8 Languages, Dual-Channel Updater, UserVar + StreamElements & Zelda BotW Overlay Sync)",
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
            "description": "Core Engine update only — preserves data\\settings.json, Commands, Timer and custom Triggers.",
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


def verify_main_cs_xaml(main_cs_text: str):
    assert not re.search(r"^\s*using\s+System\.Windows\.Shapes\s*;", main_cs_text, re.MULTILINE), (
        "main.cs must NOT contain 'using System.Windows.Shapes;' (CS0104 Path collision)"
    )
    m_xaml = re.search(r'@"(<Window\b[\s\S]*?</Window>)"', main_cs_text)
    assert m_xaml is not None, "Could not locate WPF <Window> XAML in main.cs"
    xaml_text = m_xaml.group(1).replace('""', '"')
    root = ET.fromstring(xaml_text)

    x_ns = "{http://schemas.microsoft.com/winfx/2006/xaml}"
    defined_keys = {e.attrib[f"{x_ns}Key"] for e in root.iter() if f"{x_ns}Key" in e.attrib}
    defined_names = {e.attrib[f"{x_ns}Name"] for e in root.iter() if f"{x_ns}Name" in e.attrib}
    refs = {
        r
        for e in root.iter()
        for v in e.attrib.values()
        for r in re.findall(r"\{StaticResource\s+([A-Za-z0-9_]+)\}", v)
    }
    missing_keys = sorted(refs - defined_keys)
    assert not missing_keys, f"Undefined StaticResource(s) in XAML: {missing_keys}"

    find_names = set(re.findall(r'\.FindName\(\s*"([^"]+)"\s*\)', main_cs_text))
    missing_names = sorted(find_names - defined_names)
    assert not missing_names, f"FindName() calls missing in XAML: {missing_names}"


def verify_package(sb_path: str, expected_main_bytes: bytes, expected_version: str, is_update: bool):
    with open(sb_path, "r", encoding="ascii") as f:
        sb_text = f.read().strip()

    assert sb_text.startswith("U0JBRR+LCAAAAAAA"), f"{sb_path}: invalid SBAE+GZip header"
    obj = decode_sb(sb_text)

    assert obj.get("version") == 24, f"{sb_path}: root version must be 24"
    assert obj.get("exportedFrom") == "1.0.7", f"{sb_path}: exportedFrom must be 1.0.7"
    assert obj.get("minimumVersion") == "1.0.0-alpha.1", f"{sb_path}: minimumVersion missing"
    assert obj["meta"]["version"] == expected_version, f"{sb_path}: meta.version mismatch"

    actions = obj["data"]["actions"]
    commands = obj["data"]["commands"]
    timers = obj["data"]["timers"]

    if is_update:
        assert len(actions) == 1, "update.sb must contain ONLY the Core Engine action"
        assert len(commands) == 0 and len(timers) == 0, "update.sb must not contain commands or timers"

    for a in actions:
        assert isinstance(a.get("collapsedGroups"), list), f"{sb_path}: action '{a.get('name')}' missing collapsedGroups[]"

    core = [a for a in actions if a["id"] == CORE_ACTION_ID]
    assert len(core) == 1, f"{sb_path}: missing core action GUID {CORE_ACTION_ID}"
    cs_subs = [s for s in core[0]["subActions"] if s.get("type") == 99999]
    assert len(cs_subs) == 1 and cs_subs[0]["id"] == CORE_CSHARP_SUBACTION_ID, f"{sb_path}: core C# subaction GUID mismatch"
    assert cs_subs[0].get("references") == PORTABLE_REFERENCES, f"{sb_path}: references must match all 8 Core+WPF DLLs"

    embedded_bytes = base64.b64decode(cs_subs[0]["byteCode"])
    assert embedded_bytes == expected_main_bytes, f"{sb_path}: byteCode does not match main.cs byte-for-byte!"

    obj_meta_only = json.loads(json.dumps(obj, ensure_ascii=False))
    for a in obj_meta_only["data"]["actions"]:
        for s in a.get("subActions", []):
            if s.get("type") == 99999:
                s["byteCode"] = ""
    scan_forbidden_secrets(json.dumps(obj_meta_only, ensure_ascii=False), os.path.basename(sb_path))

    if not is_update:
        gui_actions = [a for a in actions if a["id"] == SETTINGS_OPEN_GUI_ACTION_ID]
        assert len(gui_actions) == 1 and "Open GUI" in gui_actions[0].get("name", ""), "Missing Settings - Open GUI action"
        assert any(t.get("type") == 702 and t.get("enabled") is True for t in gui_actions[0].get("triggers", [])), (
            "Settings - Open GUI action must have an enabled Test Trigger (type 702)"
        )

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


def sync_catalog(version: str):
    if not os.path.exists(CATALOG_JSON_PATH) or not version:
        return
    with open(CATALOG_JSON_PATH, "r", encoding="utf-8") as f:
        data = json.load(f)
    if data.get("version") != version:
        data["version"] = version
        with open(CATALOG_JSON_PATH, "w", encoding="utf-8", newline="\n") as f:
            f.write(json.dumps(data, indent=2, ensure_ascii=False) + "\n")
        print(f"[OK] Synced plugin.catalog.json version -> {version}")


def sync_readme_import_block(import_sb: str, version: str):
    if not os.path.exists(README_PATH):
        return
    with open(README_PATH, "r", encoding="utf-8") as f:
        readme = f.read()
    marker_pat = re.compile(
        r"(<!--\s*IMPORT_SB_START\s*-->[\s\S]*?```[^\n]*\n)(.*?)(\n```[\s\S]*?<!--\s*IMPORT_SB_END\s*-->)",
        re.DOTALL,
    )
    if marker_pat.search(readme):
        updated = marker_pat.sub(lambda m: m.group(1) + import_sb + m.group(3), readme, count=1)
    else:
        pattern = re.compile(r"(<details>.*?```text\s*\n)(U0JBRR[^\s`]+)(\s*\n```.*?</details>)", re.DOTALL)
        m = pattern.search(readme)
        if not m:
            return
        updated = readme[:m.start(2)] + import_sb + readme[m.end(2):]
    if updated != readme:
        with open(README_PATH, "w", encoding="utf-8", newline="\n") as f:
            f.write(updated)
        print(f"[OK] Synced README.md inline import string (v{version}).")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--verify", action="store_true", help="Verify import.sb, update.sb, main.cs, XAML, and README.md")
    args = parser.parse_args()

    with open(MAIN_CS_PATH, "rb") as f:
        main_cs_bytes = f.read()
    main_cs_text = main_cs_bytes.decode("utf-8")
    version = extract_script_version(main_cs_text)
    verify_main_cs_xaml(main_cs_text)

    if args.verify:
        import_sb = verify_package(IMPORT_SB_PATH, main_cs_bytes, version, is_update=False)
        verify_package(UPDATE_SB_PATH, main_cs_bytes, version, is_update=True)

        if os.path.exists(CATALOG_JSON_PATH):
            with open(CATALOG_JSON_PATH, "r", encoding="utf-8") as f:
                catalog = json.load(f)
            assert catalog.get("version") == version, (
                f"plugin.catalog.json version ({catalog.get('version')}) != ScriptVersion ({version})"
            )

        if os.path.exists(README_PATH):
            with open(README_PATH, "r", encoding="utf-8") as f:
                readme = f.read()
            m = re.search(r"<details>.*?```text\s*\n(U0JBRR[^\s`]+)\s*\n```.*?</details>", readme, re.DOTALL)
            assert m is not None, "README.md missing <details> import.sb code block!"
            assert m.group(1).strip() == import_sb, "README.md inline import string is out of sync with import.sb!"

        print(f"[OK] Verified import.sb, update.sb, main.cs, XAML, catalog, and README.md (v{version}).")
        return 0

    full_obj, update_obj = build_export_objects(main_cs_bytes, version)
    import_sb = encode_sb(full_obj)
    update_sb = encode_sb(update_obj)

    with open(IMPORT_SB_PATH, "w", encoding="ascii", newline="\n") as f:
        f.write(import_sb + "\n")
    with open(UPDATE_SB_PATH, "w", encoding="ascii", newline="\n") as f:
        f.write(update_sb + "\n")

    with open(IMPORT_SB_PATH, "rb") as f:
        import_sha = hashlib.sha256(f.read()).hexdigest()
    with open(UPDATE_SB_PATH, "rb") as f:
        update_sha = hashlib.sha256(f.read()).hexdigest()
    with open(SHA256SUMS_PATH, "w", encoding="ascii", newline="\n") as f:
        f.write(f"{import_sha}  import.sb\n")
        f.write(f"{update_sha}  update.sb\n")

    sync_catalog(version)
    sync_readme_import_block(import_sb, version)

    print(f"[OK] Generated import.sb ({len(import_sb)} chars), update.sb ({len(update_sb)} chars), and SHA256SUMS for v{version}.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
