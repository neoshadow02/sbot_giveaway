# 🎁 Streamer.bot Giveaway System (`sbot_giveaway`)

🌐 **Idiomas:** [🇩🇪 Deutsch](README.de.md) · [🇺🇸 English](README.en.md) · [🇪🇸 Español](README.es.md) · [🇫🇷 Français](README.fr.md) · **🇧🇷 Português (BR)** · [🇹🇷 Türkçe](README.tr.md) · [🇳🇱 Nederlands](README.nl.md) · [🇵🇱 Polski](README.pl.md)

![Streamer.bot](https://img.shields.io/badge/Streamer.bot-v1.0.7%2B-blueviolet)
![C#](https://img.shields.io/badge/C%23-7.3%20%2F%20.NET%204.8-blue)
![Idiomas](https://img.shields.io/badge/Idiomas-8%20%2B%20custom-brightgreen)
![Version](https://img.shields.io/badge/Version-v2.2.0-0284c7)
![License](https://img.shields.io/badge/License-Apache--2.0-lightgrey)

> 🧩 **Dica:** Este plugin também pode ser instalado e atualizado com 1 clique pelo **[Streamer.bot Plugin Center](https://github.com/neoshadow02/sbot_plugin_center)**.

Um **Sistema de Sorteios (Giveaway) completo e modular para Streamer.bot v1.0.7+** (C# 7.3 / .NET Framework 4.8) com **GUI WPF nativa multilíngue em modo escuro (6 abas)**, bilhetes ponderados, multiplicadores por cargo, critérios de elegibilidade e exclusões (`sbot_multirank`), suporte duplo de moeda (**User Variables do Streamer.bot** + **StreamElements API v2**), confirmação de vencedor **`!claim`**, **8 idiomas (+ `custom`)**, **atualizador GitHub de canal duplo (`Stable` / `Dev` + Rollback)**, sincronização com **Stream Deck** e integração perfeita com o **Overlay de Giveaway Zelda BotW** (`sbot_overlay_zelda`).

---

## ✨ Destaques

- **🖥️ GUI WPF multilíngue em modo escuro (6 abas):** Inicia automaticamente no idioma de exibição do Windows (`de`, `en`, `es`, `fr`, `pt-br`, `tr`, `nl`, `pl`; padrão `en`), salva sua escolha e usa inglês como base da GUI no modo `custom` enquanto o chat usa seus textos personalizados (clique direito → *Test Trigger* em `[Giveaway] - Settings GUI - Open GUI`).
- **🎟️ Bilhetes, Modelos e Multiplicadores:** Espectadores compram `1..N` bilhetes (`!join [qtd]` / `!enter [qtd]`), modelos ilimitados (`!giveaway start <template>`), início externo com substituição `giveawayPrize` (ex.: resorteio do `sbot_excel_key_manager`) e multiplicadores de cargo (`highest` / `stack`).
- **💰 Sistema de Moeda Flexível:** `uservar`, `streamelements` (Points API v2 com JWT criptografado localmente via DPAPI) ou `none` (gratuito) com reembolso automático em `!giveaway cancel`.
- **🛡️ Exclusões e Elegibilidade:** Grupos (`Bots`), contas individuais, exclusão do broadcaster, seguidor/tempo de follow, inscrito, VIP e níveis do `sbot_multirank`.
- **💾 Persistência JSON e Backups:** Salvo em `plugins\sbot_giveaway\data\settings.json` com rotação dos últimos 10 backups e migração legacy.
- **🔄 Atualizador GitHub de canal duplo (apenas Broadcaster):** Verificação a cada 24h, `!giveawayUpdate [stable|dev]`, `!giveawayGetUpdate [force] [full] [stable|dev]`, verificação `SHA256SUMS` e rollback.

---

## 🚀 Início Rápido (Importação em 1 Clique)

1. Copie a string de importação de [`import.sb`](../import.sb) → **Streamer.bot** → **Import** → **Ctrl+V** → **Import**.
2. Abra **`[Giveaway] - Core - Main Engine`** → **Execute C# Code** → **References** → **Find Refs** → **Save and Compile**.
3. Abra **`[Giveaway] - Settings GUI - Open GUI`** via clique direito → **Test Trigger**, configure e clique em **💾 Salvar**.
4. Ative os comandos desejados em **Commands → `[sbot_giveaway] Giveaway`** (`!join`, `!claim`, `!tickets`, `!giveawayrank`, `!giveaway`, `!giveawayUpdate`, `!giveawayGetUpdate`).

Para atualizações regulares, prefira [`update.sb`](../update.sb) (*Overwrite Existing*) para preservar `settings.json`, comandos e triggers.

---

## 📄 Licença

Apache-2.0 — veja [LICENSE](../LICENSE) para detalhes.
