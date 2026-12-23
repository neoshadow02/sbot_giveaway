# 🎁 Streamer.bot Giveaway System (`sbot_giveaway`)

🌐 **Sprachen:** **🇩🇪 Deutsch** · [🇺🇸 English](README.en.md) · [🇪🇸 Español](README.es.md) · [🇫🇷 Français](README.fr.md) · [🇧🇷 Português (BR)](README.pt-br.md) · [🇹🇷 Türkçe](README.tr.md) · [🇳🇱 Nederlands](README.nl.md) · [🇵🇱 Polski](README.pl.md)

![Streamer.bot](https://img.shields.io/badge/Streamer.bot-v1.0.7%2B-blueviolet)
![C#](https://img.shields.io/badge/C%23-7.3%20%2F%20.NET%204.8-blue)
![Sprachen](https://img.shields.io/badge/Sprachen-8%20%2B%20custom-brightgreen)
![Version](https://img.shields.io/badge/Version-v2.2.0-0284c7)
![License](https://img.shields.io/badge/License-Apache--2.0-lightgrey)

> 🧩 **Tipp:** Dieses Plugin lässt sich auch per 1-Klick über das **[Streamer.bot Plugin Center](https://github.com/neoshadow02/sbot_plugin_center)** installieren und aktuell halten.

Ein vollständiges, modulares **Giveaway-System für Streamer.bot v1.0.7+** (C# 7.3 / .NET Framework 4.8) mit **nativer mehrsprachiger Dark-Mode WPF Settings-GUI (6 Tabs)**, gewichteten Tickets, Rollen-Multiplikatoren, flexiblen Teilnahmekriterien & Ausschlüssen (`sbot_multirank`), dualer Währungs-Unterstützung (**Streamer.bot User-Variablen** + **StreamElements API v2**), **`!claim`-Gewinnerbestätigung**, **8 Sprachen (+ `custom`)**, **Dual-Channel GitHub Auto-Updater (`Stable` / `Dev` + Rollback)**, **Stream Deck & Online Deck Sync** sowie nahtloser Anbindung an das **Zelda: Breath of the Wild Giveaway-Overlay** (`sbot_overlay_zelda`).

---

## ✨ Highlights

- **🖥️ Native mehrsprachige Dark-Mode WPF Settings-GUI (6 Tabs):** Startet automatisch in deiner Windows-Anzeigesprache (`de`, `en`, `es`, `fr`, `pt-br`, `tr`, `nl`, `pl`; Fallback `en`), speichert deine Auswahl und nutzt im `custom`-Modus Englisch als GUI-Basis während Chat-Nachrichten deine eigenen Texte verwenden (Rechtsklick → *Test Trigger* auf `[Giveaway] - Settings GUI - Open GUI`).
- **🎟️ Tickets, Vorlagen & Rollen-Multiplikatoren:** Zuschauer kaufen `1..N` Tickets (`!join [Anzahl]` / `!enter [Anzahl]`) inkl. Nachkauf, unbegrenzter Giveaway-Vorlagen (`!giveaway start <Vorlage>`), externem Start mit `giveawayPrize`-Override (z. B. `sbot_excel_key_manager` Re-Raffle) und Rollen-Faktoren (`highest` / `stack`).
- **💰 Flexibles Währungssystem:** `uservar` (Streamer.bot User-Variable), `streamelements` (Points API v2 mit export-sicherem lokalem JWT in `data\streamelements_jwt.txt`) oder `none` (kostenlos) inkl. Erstattung bei `!giveaway cancel`.
- **🛡️ Ausschlüsse & Teilnahmekriterien:** Gruppen (`Bots`), Einzel-Accounts, Broadcaster-Ausschluss, Follower-/Follow-Age-, Subscriber-, VIP- & `sbot_multirank`-Rang-Gates.
- **💾 Zentrale JSON-Persistenz & Backups:** Speicherung unter `plugins\sbot_giveaway\data\settings.json` inkl. Backup-Rotation (letzte 10) & Legacy-Migration.
- **🔄 Dual-Channel GitHub Auto-Updater (Broadcaster-only):** 24h-Prüfung, `!giveawayUpdate [stable|dev]`, `!giveawayGetUpdate [force] [full] [stable|dev]`, SHA256SUMS-Prüfung & Rollback.

---

## 🚀 Schnellstart (1-Klick-Import)

1. Import-String aus [`import.sb`](../import.sb) kopieren → **Streamer.bot** → **Import** → **Strg+V** → **Import**.
2. **`[Giveaway] - Core - Main Engine`** öffnen → **Execute C# Code** → **References** → **Find Refs** → **Save and Compile**.
3. **`[Giveaway] - Settings GUI - Open GUI`** per Rechtsklick → **Test Trigger** starten, konfigurieren und **💾 Speichern**.
4. Unter **Commands → `[sbot_giveaway] Giveaway`** die gewünschten Befehle aktivieren (`!join`, `!claim`, `!tickets`, `!giveawayrank`, `!giveaway`, `!giveawayUpdate`, `!giveawayGetUpdate`).

Für reguläre Updates bevorzugt [`update.sb`](../update.sb) (*Overwrite Existing*) nutzen, damit `settings.json`, Befehle und Trigger erhalten bleiben.

---

## 📄 Lizenz

Apache-2.0 — Details siehe [LICENSE](../LICENSE).
