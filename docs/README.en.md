# 🎁 Streamer.bot Giveaway System (`sbot_giveaway`)

🌐 **Languages:** [🇩🇪 Deutsch](README.de.md) · **🇺🇸 English** · [🇪🇸 Español](README.es.md) · [🇫🇷 Français](README.fr.md) · [🇧🇷 Português (BR)](README.pt-br.md) · [🇹🇷 Türkçe](README.tr.md) · [🇳🇱 Nederlands](README.nl.md) · [🇵🇱 Polski](README.pl.md)

![Streamer.bot](https://img.shields.io/badge/Streamer.bot-v1.0.7%2B-blueviolet)
![C#](https://img.shields.io/badge/C%23-7.3%20%2F%20.NET%204.8-blue)
![Languages](https://img.shields.io/badge/Languages-8%20%2B%20custom-brightgreen)
![Version](https://img.shields.io/badge/Version-v2.2.0-0284c7)
![License](https://img.shields.io/badge/License-Apache--2.0-lightgrey)

> 🧩 **Tip:** This plugin can also be installed and kept up to date with 1 click via the **[Streamer.bot Plugin Center](https://github.com/neoshadow02/sbot_plugin_center)**.

A complete, modular **Giveaway System for Streamer.bot v1.0.7+** (C# 7.3 / .NET Framework 4.8) featuring a **native multilingual Dark-Mode WPF Settings GUI (6 tabs)**, weighted tickets, role multipliers, flexible eligibility criteria & exclusions (`sbot_multirank`), dual currency support (**Streamer.bot User Variables** + **StreamElements API v2**), **`!claim` winner confirmation**, **8 languages (+ `custom`)**, **Dual-Channel GitHub Auto-Updater (`Stable` / `Dev` + Rollback)**, **Stream Deck & Online Deck sync**, and seamless **Zelda BotW Giveaway Overlay** (`sbot_overlay_zelda`) integration.

---

## ✨ Highlights

- **🖥️ Native Multilingual Dark-Mode WPF Settings GUI (6 Tabs):** Automatically starts in your Windows display language (`de`, `en`, `es`, `fr`, `pt-br`, `tr`, `nl`, `pl`; fallback `en`), remembers your saved choice, and uses English as GUI base in `custom` mode while chat messages use your custom templates (Right-click → *Test Trigger* on `[Giveaway] - Settings GUI - Open GUI`).
- **🎟️ Tickets, Templates & Role Multipliers:** Viewers buy `1..N` tickets (`!join [count]` / `!enter [count]`) with optional top-up, unlimited giveaway presets (`!giveaway start <template>`), external start with `giveawayPrize` override (e.g. `sbot_excel_key_manager` re-raffle), and role multipliers (`highest` / `stack`).
- **💰 Flexible Currency System:** `uservar` (Streamer.bot User Variable), `streamelements` (Points API v2 with export-safe local JWT in `data\streamelements_jwt.txt`), or `none` (free) with auto-refund on `!giveaway cancel`.
- **🛡️ Exclusions & Eligibility Criteria:** Groups (`Bots`), individual accounts, broadcaster exclusion, follower/follow-age, subscriber, VIP & `sbot_multirank` rank gates.
- **💾 Central JSON Persistence & Backups:** Saved under `plugins\sbot_giveaway\data\settings.json` with backup rotation (latest 10) & legacy migration.
- **🔄 Dual-Channel GitHub Auto-Updater (Broadcaster-only):** 24h check, `!giveawayUpdate [stable|dev]`, `!giveawayGetUpdate [force] [full] [stable|dev]`, SHA256SUMS verification & rollback.

---

## 🚀 Quick Start (1-Click Import)

1. Copy the import string from [`import.sb`](../import.sb) → **Streamer.bot** → **Import** → **Ctrl+V** → **Import**.
2. Open **`[Giveaway] - Core - Main Engine`** → **Execute C# Code** → **References** → **Find Refs** → **Save and Compile**.
3. Open **`[Giveaway] - Settings GUI - Open GUI`** via right-click → **Test Trigger**, configure settings, and click **💾 Save**.
4. Enable the desired commands under **Commands → `[sbot_giveaway] Giveaway`** (`!join`, `!claim`, `!tickets`, `!giveawayrank`, `!giveaway`, `!giveawayUpdate`, `!giveawayGetUpdate`).

For regular updates, prefer [`update.sb`](../update.sb) (*Overwrite Existing*) to preserve `settings.json`, commands, and triggers.

---

## 📄 License

Apache-2.0 — see [LICENSE](../LICENSE) for details.
