# 🎁 Streamer.bot Giveaway System (`sbot_giveaway`)

🌐 **Języki:** [🇩🇪 Deutsch](README.de.md) · [🇺🇸 English](README.en.md) · [🇪🇸 Español](README.es.md) · [🇫🇷 Français](README.fr.md) · [🇧🇷 Português (BR)](README.pt-br.md) · [🇹🇷 Türkçe](README.tr.md) · [🇳🇱 Nederlands](README.nl.md) · **🇵🇱 Polski**

![Streamer.bot](https://img.shields.io/badge/Streamer.bot-v1.0.7%2B-blueviolet)
![C#](https://img.shields.io/badge/C%23-7.3%20%2F%20.NET%204.8-blue)
![Języki](https://img.shields.io/badge/J%C4%99zyki-8%20%2B%20custom-brightgreen)
![Version](https://img.shields.io/badge/Version-v2.2.0-0284c7)
![License](https://img.shields.io/badge/License-Apache--2.0-lightgrey)

> 🧩 **Wskazówka:** Tę wtyczkę można także zainstalować i aktualizować jednym kliknięciem przez **[Streamer.bot Plugin Center](https://github.com/neoshadow02/sbot_plugin_center)**.

Kompletny, modularny **system losowań (Giveaway) dla Streamer.bot v1.0.7+** (C# 7.3 / .NET Framework 4.8) z **natywnym wielojęzycznym GUI WPF w trybie ciemnym (6 zakładek)**, ważonymi losami, mnożnikami ról, kryteriami udziału i wykluczeniami (`sbot_multirank`), obsługą dwóch walut (**Streamer.bot User Variables** + **StreamElements API v2**), potwierdzaniem wygranej **`!claim`**, **8 językami (+ `custom`)**, **dwukanałowym aktualizatorem GitHub (`Stable` / `Dev` + Rollback)**, synchronizacją **Stream Deck** oraz integracją z **Zelda BotW Giveaway Overlay** (`sbot_overlay_zelda`).

---

## ✨ Najważniejsze funkcje

- **🖥️ Wielojęzyczne GUI WPF w trybie ciemnym (6 zakładek):** Automatycznie uruchamia się w języku systemu Windows (`de`, `en`, `es`, `fr`, `pt-br`, `tr`, `nl`, `pl`; domyślnie `en`), zapisuje wybrany język i w trybie `custom` wyświetla interfejs po angielsku, wysyłając na czat Twoje własne teksty (prawy klik → *Test Trigger* na `[Giveaway] - Settings GUI - Open GUI`).
- **🎟️ Losy, Szablony i Mnożniki Ról:** Widzowie kupują `1..N` losów (`!join [liczba]` / `!enter [liczba]`), nielimitowane szablony (`!giveaway start <template>`), zewnętrzne uruchamianie z nadpisaniem `giveawayPrize` (np. ponowne losowanie z `sbot_excel_key_manager`) i mnożniki ról (`highest` / `stack`).
- **💰 Elastyczny System Walut:** `uservar`, `streamelements` (Points API v2 z lokalnym JWT szyfrowanym DPAPI) lub `none` (darmowe) z automatycznym zwrotem po `!giveaway cancel`.
- **🛡️ Wykluczenia i Kryteria:** Grupy (`Bots`), wybrane konta, wykluczenie streamera, obserwujący/czas obserwacji, subskrybent, VIP i rangi `sbot_multirank`.
- **💾 Centralny Zapis JSON i Kopie Zapasowe:** Zapis w `plugins\sbot_giveaway\data\settings.json` z rotacją 10 ostatnich kopii i migracją legacy.
- **🔄 Dwukanałowy Aktualizator GitHub (tylko Streamer):** Sprawdzanie co 24h, `!giveawayUpdate [stable|dev]`, `!giveawayGetUpdate [force] [full] [stable|dev]`, weryfikacja `SHA256SUMS` i cofanie wersji.

---

## 🚀 Szybki Start (Import 1 Kliknięciem)

1. Skopiuj ciąg importu z [`import.sb`](../import.sb) → **Streamer.bot** → **Import** → **Ctrl+V** → **Import**.
2. Otwórz **`[Giveaway] - Core - Main Engine`** → **Execute C# Code** → **References** → **Find Refs** → **Save and Compile**.
3. Otwórz **`[Giveaway] - Settings GUI - Open GUI`** przez prawy klik → **Test Trigger**, skonfiguruj i kliknij **💾 Zapisz**.
4. Włącz wybrane komendy w **Commands → `[sbot_giveaway] Giveaway`** (`!join`, `!claim`, `!tickets`, `!giveawayrank`, `!giveaway`, `!giveawayUpdate`, `!giveawayGetUpdate`).

Do regularnych aktualizacji używaj [`update.sb`](../update.sb) (*Overwrite Existing*), aby zachować `settings.json`, komendy i wyzwalacze.

---

## 📄 Licencja

Apache-2.0 — szczegóły w [LICENSE](../LICENSE).
