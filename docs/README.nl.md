# 🎁 Streamer.bot Giveaway System (`sbot_giveaway`)

🌐 **Talen:** [🇩🇪 Deutsch](README.de.md) · [🇺🇸 English](README.en.md) · [🇪🇸 Español](README.es.md) · [🇫🇷 Français](README.fr.md) · [🇧🇷 Português (BR)](README.pt-br.md) · [🇹🇷 Türkçe](README.tr.md) · **🇳🇱 Nederlands** · [🇵🇱 Polski](README.pl.md)

![Streamer.bot](https://img.shields.io/badge/Streamer.bot-v1.0.7%2B-blueviolet)
![C#](https://img.shields.io/badge/C%23-7.3%20%2F%20.NET%204.8-blue)
![Talen](https://img.shields.io/badge/Talen-8%20%2B%20custom-brightgreen)
![Version](https://img.shields.io/badge/Version-v2.2.0-0284c7)
![License](https://img.shields.io/badge/License-Apache--2.0-lightgrey)

> 🧩 **Tip:** Deze plugin kan ook met 1 klik worden geïnstalleerd en bijgewerkt via het **[Streamer.bot Plugin Center](https://github.com/neoshadow02/sbot_plugin_center)**.

Een compleet, modulair **Giveaway-systeem voor Streamer.bot v1.0.7+** (C# 7.3 / .NET Framework 4.8) met een **native meertalige Dark-Mode WPF Settings-GUI (6 tabbladen)**, gewogen tickets, rolvermenigvuldigers, deelnamecriteria & uitsluitingen (`sbot_multirank`), dubbele valuta-ondersteuning (**Streamer.bot User Variables** + **StreamElements API v2**), **`!claim`** winnaarsbevestiging, **8 talen (+ `custom`)**, **Dual-Channel GitHub Auto-Updater (`Stable` / `Dev` + Rollback)**, **Stream Deck**-sync en naadloze **Zelda BotW Giveaway Overlay** (`sbot_overlay_zelda`)-integratie.

---

## ✨ Hoogtepunten

- **🖥️ Native meertalige Dark-Mode WPF Settings-GUI (6 tabbladen):** Start automatisch in je Windows-weergavetaal (`de`, `en`, `es`, `fr`, `pt-br`, `tr`, `nl`, `pl`; fallback `en`), onthoudt je opgeslagen voorkeur en toont Engels als GUI-basis in `custom`-modus terwijl chatberichten je eigen teksten gebruiken (rechtermuisklik → *Test Trigger* op `[Giveaway] - Settings GUI - Open GUI`).
- **🎟️ Tickets, Sjablonen & Rolvermenigvuldigers:** Kijkers kopen `1..N` tickets (`!join [aantal]` / `!enter [aantal]`), onbeperkte presets (`!giveaway start <template>`), extern starten met `giveawayPrize`-override (bijv. `sbot_excel_key_manager` re-raffle) en rolvermenigvuldigers (`highest` / `stack`).
- **💰 Flexibel Valutasysteem:** `uservar`, `streamelements` (Points API v2 met lokaal versleutelde DPAPI JWT) of `none` (gratis) met automatische terugbetaling bij `!giveaway cancel`.
- **🛡️ Uitsluitingen & Criteria:** Groepen (`Bots`), losse accounts, broadcaster-uitsluiting, volger/volgduur, abonnee, VIP & `sbot_multirank`-rangen.
- **💾 Centrale JSON-opslag & Back-ups:** Opgeslagen onder `plugins\sbot_giveaway\data\settings.json` met back-uprotatie (laatste 10) & legacy-migratie.
- **🔄 Dual-Channel GitHub Auto-Updater (alleen Broadcaster):** 24u-controle, `!giveawayUpdate [stable|dev]`, `!giveawayGetUpdate [force] [full] [stable|dev]`, `SHA256SUMS`-verificatie & rollback.

---

## 🚀 Snelstart (1-Klik Import)

1. Kopieer de importstring uit [`import.sb`](../import.sb) → **Streamer.bot** → **Import** → **Ctrl+V** → **Import**.
2. Open **`[Giveaway] - Core - Main Engine`** → **Execute C# Code** → **References** → **Find Refs** → **Save and Compile**.
3. Open **`[Giveaway] - Settings GUI - Open GUI`** via rechtermuisklik → **Test Trigger**, pas instellingen aan en klik op **💾 Opslaan**.
4. Schakel de gewenste commando's in onder **Commands → `[sbot_giveaway] Giveaway`** (`!join`, `!claim`, `!tickets`, `!giveawayrank`, `!giveaway`, `!giveawayUpdate`, `!giveawayGetUpdate`).

Gebruik voor reguliere updates bij voorkeur [`update.sb`](../update.sb) (*Overwrite Existing*) om `settings.json`, commando's en triggers te behouden.

---

## 📄 Licentie

Apache-2.0 — zie [LICENSE](../LICENSE) voor details.
