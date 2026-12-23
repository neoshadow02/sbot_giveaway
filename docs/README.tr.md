# 🎁 Streamer.bot Giveaway System (`sbot_giveaway`)

🌐 **Diller:** [🇩🇪 Deutsch](README.de.md) · [🇺🇸 English](README.en.md) · [🇪🇸 Español](README.es.md) · [🇫🇷 Français](README.fr.md) · [🇧🇷 Português (BR)](README.pt-br.md) · **🇹🇷 Türkçe** · [🇳🇱 Nederlands](README.nl.md) · [🇵🇱 Polski](README.pl.md)

![Streamer.bot](https://img.shields.io/badge/Streamer.bot-v1.0.7%2B-blueviolet)
![C#](https://img.shields.io/badge/C%23-7.3%20%2F%20.NET%204.8-blue)
![Diller](https://img.shields.io/badge/Diller-8%20%2B%20custom-brightgreen)
![Version](https://img.shields.io/badge/Version-v2.2.0-0284c7)
![License](https://img.shields.io/badge/License-Apache--2.0-lightgrey)

> 🧩 **İpucu:** Bu eklenti **[Streamer.bot Plugin Center](https://github.com/neoshadow02/sbot_plugin_center)** üzerinden de tek tıkla kurulabilir ve güncel tutulabilir.

**Streamer.bot v1.0.7+** (C# 7.3 / .NET Framework 4.8) için **çok dilli karanlık mod WPF ayar arayüzü (6 sekme)**, ağırlıklı biletler, rol çarpanları, katılım kriterleri ve hariç tutmalar (`sbot_multirank`), çift para birimi (**Streamer.bot User Variables** + **StreamElements API v2**), **`!claim`** kazanan onayı, **8 dil (+ `custom`)**, **çift kanallı GitHub güncelleyici (`Stable` / `Dev` + Geri Alma)**, **Stream Deck** senkronizasyonu ve **Zelda BotW Giveaway Overlay** (`sbot_overlay_zelda`) entegrasyonuna sahip eksiksiz, modüler **Çekiliş Sistemi**.

---

## ✨ Öne Çıkanlar

- **🖥️ Çok Dilli Karanlık Mod WPF Ayar GUI'si (6 Sekme):** İlk açılışta Windows dilinizi otomatik algılar (`de`, `en`, `es`, `fr`, `pt-br`, `tr`, `nl`, `pl`; varsayılan `en`), seçiminizi kaydeder ve `custom` modunda arayüzü İngilizce tutarken sohbette özel metinlerinizi gönderir (sağ tık → *Test Trigger*: `[Giveaway] - Settings GUI - Open GUI`).
- **🎟️ Biletler, Şablonlar ve Rol Çarpanları:** İzleyiciler `1..N` bilet alabilir (`!join [adet]` / `!enter [adet]`), sınırsız şablon (`!giveaway start <template>`), `giveawayPrize` geçersiz kılma ile harici başlatma (ör. `sbot_excel_key_manager` yeniden çekiliş) ve rol çarpanları (`highest` / `stack`).
- **💰 Esnek Para Birimi Sistemi:** `uservar`, `streamelements` (DPAPI şifreli yerel JWT ile Points API v2) veya `none` (ücretsiz), `!giveaway cancel` ile otomatik iade.
- **🛡️ Hariç Tutmalar ve Katılım Kriterleri:** Gruplar (`Bots`), tekil hesaplar, yayıncı hariç tutma, takipçi/takip süresi, abone, VIP ve `sbot_multirank` rütbe gereksinimleri.
- **💾 Merkezi JSON ve Yedekler:** `plugins\sbot_giveaway\data\settings.json` altında son 10 yedek rotasyonu ve legacy aktarım.
- **🔄 Çift Kanallı GitHub Güncelleyici (Sadece Yayıncı):** 24 saatlik kontrol, `!giveawayUpdate [stable|dev]`, `!giveawayGetUpdate [force] [full] [stable|dev]`, `SHA256SUMS` doğrulama ve geri alma.

---

## 🚀 Hızlı Başlangıç (Tek Tıkla İçe Aktarma)

1. [`import.sb`](../import.sb) içeriğini kopyalayın → **Streamer.bot** → **Import** → **Ctrl+V** → **Import**.
2. **`[Giveaway] - Core - Main Engine`** → **Execute C# Code** → **References** → **Find Refs** → **Save and Compile**.
3. **`[Giveaway] - Settings GUI - Open GUI`** → sağ tık → **Test Trigger**, ayarları yapın ve **💾 Kaydet**'e tıklayın.
4. **Commands → `[sbot_giveaway] Giveaway`** altında istediğiniz komutları etkinleştirin (`!join`, `!claim`, `!tickets`, `!giveawayrank`, `!giveaway`, `!giveawayUpdate`, `!giveawayGetUpdate`).

Düzenli güncellemeler için `settings.json`, komutlar ve tetikleyicileri koruyan [`update.sb`](../update.sb) (*Overwrite Existing*) dosyasını kullanın.

---

## 📄 Lisans

Apache-2.0 — ayrıntılar için [LICENSE](../LICENSE).
