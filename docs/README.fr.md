# 🎁 Streamer.bot Giveaway System (`sbot_giveaway`)

🌐 **Langues :** [🇩🇪 Deutsch](README.de.md) · [🇺🇸 English](README.en.md) · [🇪🇸 Español](README.es.md) · **🇫🇷 Français** · [🇧🇷 Português (BR)](README.pt-br.md) · [🇹🇷 Türkçe](README.tr.md) · [🇳🇱 Nederlands](README.nl.md) · [🇵🇱 Polski](README.pl.md)

![Streamer.bot](https://img.shields.io/badge/Streamer.bot-v1.0.7%2B-blueviolet)
![C#](https://img.shields.io/badge/C%23-7.3%20%2F%20.NET%204.8-blue)
![Langues](https://img.shields.io/badge/Langues-8%20%2B%20custom-brightgreen)
![Version](https://img.shields.io/badge/Version-v2.2.0-0284c7)
![License](https://img.shields.io/badge/License-Apache--2.0-lightgrey)

> 🧩 **Astuce :** Ce plugin peut également être installé et mis à jour en 1 clic via le **[Streamer.bot Plugin Center](https://github.com/neoshadow02/sbot_plugin_center)**.

Un **système de Giveaway complet et modulaire pour Streamer.bot v1.0.7+** (C# 7.3 / .NET Framework 4.8) avec **interface WPF native en mode sombre multilingue (6 onglets)**, tickets pondérés, multiplicateurs de rôle, critères d'éligibilité et exclusions (`sbot_multirank`), support double devise (**Variables utilisateur Streamer.bot** + **StreamElements API v2**), **confirmation `!claim`**, **8 langues (+ `custom`)**, **mise à jour automatique GitHub Dual-Channel (`Stable` / `Dev` + Rollback)**, synchronisation **Stream Deck / Online Deck** et intégration avec l'overlay **Zelda BotW Giveaway** (`sbot_overlay_zelda`).

---

## ✨ Points forts

- **🖥️ Interface WPF native multilingue en mode sombre (6 onglets) :** Démarre automatiquement dans la langue de votre Windows (`de`, `en`, `es`, `fr`, `pt-br`, `tr`, `nl`, `pl` ; défaut `en`), mémorise votre choix et utilise l'anglais comme base d'interface en mode `custom` pendant que le chat utilise vos textes personnalisés (clic droit → *Test Trigger* sur `[Giveaway] - Settings GUI - Open GUI`).
- **🎟️ Tickets, modèles et multiplicateurs :** Les spectateurs achètent `1..N` tickets (`!join [nombre]` / `!enter [nombre]`) avec rachat optionnel, modèles illimités (`!giveaway start <modèle>`), démarrage externe avec remplacement `giveawayPrize` (ex. re-tirage `sbot_excel_key_manager`) et multiplicateurs de rôle (`highest` / `stack`).
- **💰 Système de devise flexible :** `uservar` (Variable Streamer.bot), `streamelements` (Points API v2 avec JWT local sécurisé dans `data\streamelements_jwt.txt`) ou `none` (gratuit) avec remboursement automatique sur `!giveaway cancel`.
- **🛡️ Exclusions et critères :** Groupes (`Bots`), comptes individuels, exclusion du diffuseur, ancienneté de suivi, abonnés, VIP et rangs `sbot_multirank`.
- **💾 Persistance JSON centralisée et sauvegardes :** Enregistré dans `plugins\sbot_giveaway\data\settings.json` avec rotation de 10 sauvegardes et migration legacy.
- **🔄 Mise à jour automatique GitHub Dual-Channel (Broadcaster uniquement) :** Vérification toutes les 24h, `!giveawayUpdate [stable|dev]`, `!giveawayGetUpdate [force] [full] [stable|dev]`, vérification SHA256SUMS et rollback.

---

## 🚀 Démarrage rapide (Import en 1 clic)

1. Copiez la chaîne d'import depuis [`import.sb`](../import.sb) → **Streamer.bot** → **Import** → **Ctrl+V** → **Import**.
2. Ouvrez **`[Giveaway] - Core - Main Engine`** → **Execute C# Code** → **References** → **Find Refs** → **Save and Compile**.
3. Ouvrez **`[Giveaway] - Settings GUI - Open GUI`** (clic droit → **Test Trigger**), configurez vos paramètres et cliquez sur **💾 Enregistrer**.
4. Activez les commandes souhaitées dans **Commands → `[sbot_giveaway] Giveaway`** (`!join`, `!claim`, `!tickets`, `!giveawayrank`, `!giveaway`, `!giveawayUpdate`, `!giveawayGetUpdate`).

Pour les mises à jour régulières, privilégiez [`update.sb`](../update.sb) (*Overwrite Existing*) afin de conserver `settings.json`, les commandes et les déclencheurs.

---

## 📄 Licence

Apache-2.0 — voir [LICENSE](../LICENSE) pour plus de détails.
