# 🎁 Streamer.bot Giveaway System (`sbot_giveaway`)

🌐 **Idiomas:** [🇩🇪 Deutsch](README.de.md) · [🇺🇸 English](README.en.md) · **🇪🇸 Español** · [🇫🇷 Français](README.fr.md) · [🇧🇷 Português (BR)](README.pt-br.md) · [🇹🇷 Türkçe](README.tr.md) · [🇳🇱 Nederlands](README.nl.md) · [🇵🇱 Polski](README.pl.md)

![Streamer.bot](https://img.shields.io/badge/Streamer.bot-v1.0.7%2B-blueviolet)
![C#](https://img.shields.io/badge/C%23-7.3%20%2F%20.NET%204.8-blue)
![Idiomas](https://img.shields.io/badge/Idiomas-8%20%2B%20custom-brightgreen)
![Version](https://img.shields.io/badge/Version-v2.2.0-0284c7)
![License](https://img.shields.io/badge/License-Apache--2.0-lightgrey)

> 🧩 **Consejo:** Este plugin también se puede instalar y actualizar con 1 clic mediante el **[Streamer.bot Plugin Center](https://github.com/neoshadow02/sbot_plugin_center)**.

Sistema completo y modular de **Sorteos (Giveaway) para Streamer.bot v1.0.7+** (C# 7.3 / .NET Framework 4.8) con **GUI WPF nativa en modo oscuro multilingüe (6 pestañas)**, boletos ponderados, multiplicadores de rol, criterios de elegibilidad y exclusiones (`sbot_multirank`), soporte dual de moneda (**Variables de usuario de Streamer.bot** + **StreamElements API v2**), **confirmación `!claim`**, **8 idiomas (+ `custom`)**, **Actualizador Dual-Channel de GitHub (`Stable` / `Dev` + Rollback)**, sincronización **Stream Deck / Online Deck** e integración con el overlay **Zelda BotW Giveaway** (`sbot_overlay_zelda`).

---

## ✨ Destacados

- **🖥️ GUI WPF nativa multilingüe en modo oscuro (6 pestañas):** Se inicia automáticamente en el idioma de tu Windows (`de`, `en`, `es`, `fr`, `pt-br`, `tr`, `nl`, `pl`; reserva `en`), guarda tu elección y usa inglés como base de interfaz en modo `custom` mientras el chat usa tus textos personalizados (clic derecho → *Test Trigger* en `[Giveaway] - Settings GUI - Open GUI`).
- **🎟️ Boletos, plantillas y multiplicadores:** Los espectadores compran `1..N` boletos (`!join [cantidad]` / `!enter [cantidad]`) con recarga opcional, plantillas ilimitadas (`!giveaway start <plantilla>`), inicio externo con anulación `giveawayPrize` (p. ej. resorteo de `sbot_excel_key_manager`) y factores de rol (`highest` / `stack`).
- **💰 Sistema de moneda flexible:** `uservar` (Variable de Streamer.bot), `streamelements` (Points API v2 con JWT local seguro en `data\streamelements_jwt.txt`) o `none` (gratis) con reembolso automático en `!giveaway cancel`.
- **🛡️ Exclusiones y criterios:** Grupos (`Bots`), cuentas individuales, exclusión del broadcaster, antigüedad de seguimiento, suscriptores, VIP y rangos de `sbot_multirank`.
- **💾 Persistencia JSON centralizada y copias de seguridad:** Guardado en `plugins\sbot_giveaway\data\settings.json` con rotación de 10 copias y migración legacy.
- **🔄 Actualizador Dual-Channel de GitHub (solo Broadcaster):** Comprobación cada 24h, `!giveawayUpdate [stable|dev]`, `!giveawayGetUpdate [force] [full] [stable|dev]`, verificación SHA256SUMS y rollback.

---

## 🚀 Inicio rápido (Importación en 1 clic)

1. Copia la cadena de importación de [`import.sb`](../import.sb) → **Streamer.bot** → **Import** → **Ctrl+V** → **Import**.
2. Abre **`[Giveaway] - Core - Main Engine`** → **Execute C# Code** → **References** → **Find Refs** → **Save and Compile**.
3. Abre **`[Giveaway] - Settings GUI - Open GUI`** (clic derecho → **Test Trigger**), ajusta tu configuración y pulsa **💾 Guardar**.
4. Activa los comandos deseados en **Commands → `[sbot_giveaway] Giveaway`** (`!join`, `!claim`, `!tickets`, `!giveawayrank`, `!giveaway`, `!giveawayUpdate`, `!giveawayGetUpdate`).

Para actualizaciones regulares utiliza preferiblemente [`update.sb`](../update.sb) (*Overwrite Existing*) para conservar `settings.json`, comandos y triggers.

---

## 📄 Licencia

Apache-2.0 — consulta [LICENSE](../LICENSE) para más detalles.
