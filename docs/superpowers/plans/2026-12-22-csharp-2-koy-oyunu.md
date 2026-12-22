# C# — 2. Köy oyunu (yol haritası)

**Spec:** `DUNYA20-oyun-tasarim-belgesi.md` (1.3) + kullanıcı kararı (22 Aralık): oyun tarzı, ekteki gibi Klanlar türü köy görünümü; sohbet ve sesli sohbet geri gelecek; görünüm ve özellikler eski siteyi (gece teması, portreler, çağ temaları) temel alacak. Görseller özgün çizimdir, referans resim kopyalanmaz.

| Aşama | İçerik |
|---|---|
| A | Sohbet (SignalR, kalıcı) ve sesli sohbet (LiveKit jetonu, susturma/çıkarmada sesten düşürme) |
| B | Görevler: tanımlar, günde 2 görev, sunucu süresi, ortak ambar, meslek koşulları, yaralanma |
| C | Yıl kapanışı: belgedeki simülasyon (saf C# kütüphanesi `Dunya20.Sim`), gerçek takvim, gizli olaylar, ata ruhu |
| D | **Köy oyunu (Clash of Clans tarzı):** köy resim değil oynanan bir harita. Boş arsalara bina kurulur, binalar seviye atlar, inşaat ve yükseltme geri sayımla ilerler, kaynaklar toplanır; köy büyüdükçe ekranda gözle görülür şekilde gelişir (çadır → ev, çit, kule). İnşaatı inşaatçılar yapar, yükseltme kararını halk verir. Çizimler özgündür, çağa göre değişir. |
| E | Keşifler, anketler, meclis ekranı |
| F | Diplomasi (kalkan, ticaret, ittifak, savaş) |

**Kullanıcı kararı (22 Aralık, ikinci mesaj):** köy "resim" değil; gelişimin izlendiği, Clash of Clans tarzı bir oyun katmanıdır.

**Kararlar:** Köy çizimi için Phaser yerine önce SVG (hafif, telefonda hızlı, erişilebilir); belge "Phaser" diyor, gerekirse sonra geçilir. Ses için Discord yerine daha önce yapılan LiveKit korunur (kullanıcı "geri ekle" dedi).
