# DÜNYA 2.0 — Oyun Tasarım Belgesi

> Instagram: **dunya20official** · Tür: topluluk oylamalı medeniyet kurma ve rol yapma oyunu · Sürüm: taslak 1.3 (22 Aralık 2026) · Arka yüz: C# · Görünüm: 2D izometrik köy

---

## 1. Konsept

Dünya 2.0, insanlığın hikâyesini **ilk çağdan başlayarak** yeniden yazdığımız kurgusal bir medeniyet simülasyonudur. küçük bir kabile, bir vadinin ağzındaki mağarada, elinde yalnızca ateş ve taşla oyuna başlar. Oyunda **NPC yoktur**: kabilenin halkı, Instagram'dan kayıt olan gerçek insanlardır. Her oyuncu kabilenin bir üyesidir; rol sahipleri öneri getirir, halk oylar, ateş başında yazışır ve sesli mecliste tartışır. Oyuncular izleyici değil, **kurucudur**: her gün mesleğinin görevlerini yapar, köyü büyütür, keşifleri seçer ve medeniyeti çağdan çağa taşır.

**Tek cümleyle:** *Klanlar tarzı köy kurma + her oyuncunun kendi mesleği ve görevleri + kart kararları + Instagram topluluğunun ortak oyu.*

### Çağlar

Her oda **İlk Çağ'dan** başlar ve **kendi hızıyla** ilerler (bkz. 6A). Aynı haritada biri Tunç Çağı'ndayken diğeri hâlâ mağarada olabilir. Sezon yalnızca yeni içeriğin yayınlandığı dönemdir; odaların çağı ve köyü sezon bitince sıfırlanmaz. İlk sürüm İlk Çağ → Cilalı Taş arasını kapsar.

### Tasarım ilkeleri

1. **Her kararın bedeli olsun.** "Doğru" seçenek yoktur, sadece hangi riski kabul ettiğin vardır.
2. **Sonuçlar gecikmeli gelsin.** Bugün aşırı avlanırsan sürü 3 yıl sonra tükenir.
3. **Karakterler gerçek insanlardır.** NPC yok; her ad bir oyuncudur. Çatışmayı oyuncuların rolleri ve çıkarları üretir.
4. **Yön görünür, büyüklük gizli.** Kartlar neyin etkileneceğini gösterir (▲/▼), ne kadar etkileneceğini göstermez.
5. **Tarih topluluğundur.** Kronik, oyuncuların aldığı kararların resmi kaydıdır.

---

## 2. Ana oyun döngüsü

### Günlük döngü (oyuncu)

1. Siteye gir, köye bak.
2. Mesleğinin görevlerinden birini başlat (günde en fazla **2 görev**).
3. Süre dolunca ödülü topla. Kaynak **ortak ambara** girer.
4. Ateş başında yazış, açık öneriye oy ver.

### Haftalık döngü (topluluk)

| Gün | Instagram | Site |
|---|---|---|
| Pazartesi | Reel: "Yeni yıl başladı" + haftanın krizi | Öneri 1 oylaması açılır |
| Çarşamba | Story anketi: Öneri 2 | Öneri 2 oylaması |
| Cuma | Post: "Hangi keşfe yatırım yapalım?" | Keşif oylaması |
| Pazar | Reel: "Yılın sonucu" | Yıl **otomatik** kapanır, rapor ve kronik güncellenir |

**1 gerçek hafta = 1 oyun yılı. Sezon 1 = 10 yıl (10 hafta).** Sezon sonunda sıralama yapılır; köyler ve çağlar devam eder. Bütün odalar aynı takvimi kullanır; test döneminde süre kısaltılır (ör. her gün bir yıl). Instagram paylaşımları isteğe bağlı duyurudur, oyunun işlemesi için gerekmez.

---

## 3. Kaynaklar ve göstergeler

| Gösterge | Başlangıç | Ne işe yarar |
|---|---|---|
| Halk | Kayıtlı oyuncu sayısı | Yaşayan her oyuncu tüketir ve üretir |
| Yiyecek | kişi başı 25 | Her yıl kişi başı 25 tüketilir. Çömlek yoksa artanın %40'ı bozulur |
| Odun | kişi başı 10 | Ateş için yılda kişi başı 8; ayrıca inşaatta kullanılır |
| Taş | 0 | İnşaat ve keşif |
| Barınak | oyuncu sayısı | Halk barınağı aşarsa moral düşer |
| Moral | 70 | 35 altı = huzursuzluk (görev ödülü −%15). 0 = kabile dağılır |
| Keşif puanı | 10 | Taş ustası ve izci görevlerinden birikir |
| Sürü (%) | 100 | Vadideki av hayvanları. Her av görevi biraz tüketir |

Bütün sayılar **başlangıç değeridir**; 20 kişilik testte ölçülüp ayarlanacaktır.

---

## 4. Meslekler ve görevler

Mesleği **odanın şefi verir** (bkz. bölüm 7). Oyuncu kayıtta yalnızca bir **tercih** belirtir. Yeni üye, meslek verilene kadar "çırak"tır ve yalnızca basit toplama yapar. Şef mesleği haftada bir kez değiştirebilir; her değişiklik kronikte görünür.

| Meslek | Görev | Süre | Ödül | Risk / koşul |
|---|---|---|---|---|
| **Avcı** | Küçük av | 1 saat | Yiyecek +8 | Sürü −%0,3 |
| | Büyük av (en az 3 avcı katılır) | 8 saat | Kişi başı yiyecek +20 | Sürü −%1,5 · %10 yaralanma |
| **Toplayıcı** → Çiftçi | Meyve ve kök topla | 1 saat | Yiyecek +7 | Kuraklıkta yarıya iner |
| | Tohum ek (tarım keşfedilince) | 8 saat | Yiyecek +18 | Kuraklıkta −%40 |
| **Oduncu** | Odun topla | 1 saat | Odun +10 | — |
| | Ateş nöbeti | 8 saat | Sönme riskini kaldırır, moral +1 | Günde en az bir nöbetçi gerekir |
| **İnşaatçı** | Çadır ya da ev kur | 4 saat | Barınak +1 | Odun −20 |
| | Bina yükselt | 8 saat | Bina seviyesi +1 | Odun ve taş harcar |
| **Şifacı** | Ot topla | 1 saat | Şifalı ot +3 | — |
| | Yaralı ya da hasta tedavi et | 2 saat | Oyuncu görevine döner | Ot −2 |
| **Taş ustası** | Taş kır | 1 saat | Taş +6 | — |
| | Alet yap | 4 saat | Keşif puanı +2 | Taş −4 |
| **İzci** | Gözcülük | 2 saat | Yaklaşan olay için ipucu | — |
| | Sefer | 8 saat | Yeni bölge, keşif puanı ya da kaynak | %20 eli boş ya da yaralı |

**Görev kuralları**

- Günde en fazla 2 görev; aynı anda yalnızca 1 görev.
- Süreyi **sunucu** tutar; telefonun saatini değiştirmek işe yaramaz.
- Yaralı oyuncu, şifacı tedavi edene kadar (ya da 24 saat) görev yapamaz. Meslekler böylece birbirine muhtaç olur.
- Her meslek başı (avcı başı, şifacı başı…) o meslekten seçilir, günlük hedefi ilan eder. Hedef tutarsa meslek grubuna moral ve rozet.

### Köy ve binalar (Klanlar tarzı)

| Bina | Seviye etkisi |
|---|---|
| Kamp ateşi / mağara | Halk kapasitesi, moral |
| Çadır → kerpiç ev | Barınak |
| Ambar | Saklanabilen yiyecek, bozulmanın azalması |
| Av kulübesi | Av ödülü +%10 / seviye |
| Odunluk | Odun ödülü +%10 / seviye |
| Şifacı çadırı | Tedavi süresi kısalır |
| Taş atölyesi | Keşif puanı +%10 / seviye |
| Gözcü kulesi | Sefer riski azalır, baskında savunma |

En yüksek seviye 3'tür (Sezon 1). Neyin yükseltileceğine halk oy verir, işi inşaatçılar yapar.

---

## 5. Simülasyon modeli (yıl kapanışı)

Üretim artık yüzde sürgülerinden değil, **tamamlanan görevlerden** gelir.

```
ödül       = taban_ödül × (1 + bina_seviyesi × 0.10) × keşif_çarpanı × (huzursuz ? 0.85 : 1)

yiyecek    = stok + yıl içindeki görev ödülleri − yaşayan × 25
odun       = stok + görev ödülleri − inşaat − yaşayan × 8 × (sert kış ? 1.6 : 1)
açlık      = max(0, −yiyecek)          soğuk = max(0, −odun)
kayıp      = yuvarla(açlık / 50 + soğuk / 24)      (yaşayan oyuncuların en fazla %20'si)
sürü       = sürü − av görevlerinin tüketimi + 0.08        [0.15 – 1]
```

### Moral (yıllık)

- Açlık: −12 · Stok rahat: +3 · Stok kıt: −1
- Barınaksız oyuncu oranı × 40 kadar eksi
- Ateş yeterli: +2, yetersiz: −6
- Her kayıp: −2 · İki totem: +1

### Gizli olaylar (sezon başında sunucu zar atar)

| Olay | Yıl | Olasılık | Etki |
|---|---|---|---|
| Sert kış | 3 | %60 | Odun tüketimi +%60 |
| Kuraklık | 6 | %40 | Toplayıcılık −%50 (tarım −%40) |
| Salgın | 8 | %25 | Oyuncuların %25'i hasta olur; şifacılar tedavi eder |

Olasılıklar oyunculara söylenir, sonuçlar söylenmez.

---

## 6. Keşif ağacı (Sezon 1)

| Keşif | Bedel | Ön koşul | Etki |
|---|---|---|---|
| Ateşi korumak | — | — | Başlangıçta biliniyor |
| Taş uçlu mızrak | 15 | — | Av +%30 |
| Şifalı otlar | 15 | — | Şifa +%50 |
| Çömlek | 20 | — | Yiyecek bozulmaz |
| Hayvan evcilleştirme | 30 (köpek varsa 20) | Mızrak | Sürü hızlı toparlanır |
| **Tarım** | 35 (tohum bulunduysa 20) | Çömlek | Toplayıcılık tarıma dönüşür |
| Kerpiç ev | 25 | Tarım | Barınak +%50 |

**Çağ atlama:** Tarım + Hayvan evcilleştirme keşifleri ve 300 gelişim puanı = **Cilalı Taş Çağı** (bkz. 6A).

**Tunç Çağı için taslak:** Maden eritme, tekerlek, dokuma, takas pazarı, sulama kanalı, ilk yazı (işaretler).

Öneriler keşifleri ucuzlatabilir: iz sürücünün keşfi tohum bulursa tarım 20 puana, şifacının kurt yavrusu önerisi kabul edilirse evcilleştirme 20 puana iner.

---

## 6A. Çağlar, gelişim ve görünüm

### Gelişim puanı

| Ne yapınca | Puan |
|---|---|
| Üretim (ambara giren her 100 kaynak) | +1 |
| Yeni keşif | +15 |
| Bina yükseltme | +10 |
| Kazanılan savaş (saldırıda) | +20 |
| Başarılı savunma | +10 |
| Tamamlanan ticaret (günde en fazla 3) | +2 |
| Kaybedilen savaş | −5 |

- Aynı rakipten 7 gün içinde ikinci zafer yarı puan verir.
- Kendinden **alt çağdaki** odaya saldırmak puan vermez ve ganimet yarıya iner (güçlünün zayıfı ezmesi ödüllendirilmez).
- İki odanın anlaşmalı savaş ve ticaretle puan şişirmesi bu sınırlarla zorlaşır.

### Çağ atlama

Puan **ve** gerekli keşifler birlikte aranır; yalnızca savaşarak çağ atlanamaz. Ulaşılan çağ savaş kaybedince **geri gitmez**.

| Çağ | Gereken puan | Gereken keşif | Yayın |
|---|---|---|---|
| 1. İlk Çağ (Yontma Taş) | başlangıç | — | İlk sürüm |
| 2. Cilalı Taş | 300 | Tarım + evcilleştirme | İlk sürüm |
| 3. Tunç | 900 | Maden eritme + tekerlek | Sonra |
| 4. Demir | 2000 | Demir işleme | Sonra |

Puan eşikleri başlangıç tahminidir, testte ayarlanır.

### Her çağda modeller değişir

| Öğe | İlk Çağ | Cilalı Taş | Tunç | Demir |
|---|---|---|---|---|
| Ev | Mağara, deri çadır | Kerpiç ev | Taş temelli ev | Taş ve ahşap ev |
| Ambar | Toprak çukur | Küplü ambar | Büyük ambar | Surlu depo |
| Savunma | Gözcü kayası | Ahşap çit | Kerpiç sur, kule | Taş sur |
| Silah | Sopa, taş | Yay, mızrak | Tunç kılıç | Demir kılıç, kalkan |
| Kıyafet | Post | Dokuma | Deri zırh | Demir zırh |

Kıyafet ve aletler mesleğe göre de ayrışır. Modeller çağ klasörlerinde tutulur (`modeller/cag1/…`); oda çağ atlayınca istemci yeni klasörü yükler ve köy herkesin ekranında dönüşür. Yeni çağ eklemek arka yüzün yapısını değiştirmez.

---

## 7. Halk, roller ve oyuncu karakterleri (NPC yok)

### Halk = kayıtlı oyuncular

- Kabilenin her üyesi, **Instagram'dan kayıt olan gerçek bir kişidir**. Sitede adı Instagram kullanıcı adıdır (ör. @ayse.kaya).
- Halk sayısı = yaşayan oyuncu karakterleri. Sayı küçükse (20 kişilik test) formüller kişi başına çalıştığı için oyun yine döner.
- Her oyuncunun portresi kullanıcı adından otomatik üretilir (saç, ten, boya, tüy; ilk çağ tarzında). v2'de oyuncu portresini düzenleyebilir.
- Kayıt olurken oyuncu istediği mesleği **tercih** olarak belirtir; mesleği **odanın şefi verir** (bkz. bölüm 4).

### Doğum, ölüm ve göç gerçek oyunculara bağlanır

- **Ölüm:** Simülasyon yılda X ölüm hesaplarsa, yaşayan oyunculardan X kişi rastgele seçilir ve **ata ruhu** olur. Ata ruhu o yıl oy veremez ama sohbete katılabilir ("atalar konuşur" kanalı).
- **Doğum:** Ata ruhu ertesi yıl **yeni doğan** olarak döner ve şef ona yeniden meslek verir.
- **Göç:** "Kuzeyden bir grup geldi" gibi olaylar, o hafta Instagram'dan katılan **yeni takipçilerle** doldurulur. Takipçi kazanmak halkın büyümesi demektir.
- Rol sahibi ölürse o rol için hemen seçim yapılır.

### Odalar ve şef: odayı kuran şeftir

- Her topluluk bir **odadır**. Kayıt olan herkes ya **oda kurar** ya da bir **davet koduyla** odaya katılır.
- **Odayı kuran kişi o odanın şefidir.** Oyunun sahibi şef atamaz, oyuna müdahale etmez.
- Bir oyuncu aynı anda tek odada olur. Oda en fazla 30 kişiliktir (başlangıç değeri).
- **Şefin yapabildikleri (yalnızca kendi odasında):**
  - oyunculara meslek vermek ve değiştirmek,
  - savaş, ittifak, ticaret ve kalkan kararlarını yürütmek,
  - eşit oyda son sözü söylemek,
  - davet kodunu yenilemek, sohbette susturmak, oyuncuyu odadan çıkarmak.
- Şef de oy verir; oyu diğer oyuncularınkiyle eşittir.
- **Şef kaybolursa:** 7 gün hiç girmezse şeflik, odada en uzun süredir bulunan aktif oyuncuya geçer. Şef isterse şefliği kendisi devredebilir.
- **Oyun kendi kendine işler:** öneri kartları hazır havuzdan otomatik gelir, oylamalar süresi dolunca kapanır, yıl ve sezon otomatik ilerler.

### Roller (meslek başları, seçimle gelir)

Mesleği şef verir; her mesleğin **başını** o meslekteki oyuncular seçer, kabile bilgesini bütün halk seçer.

| Rol | Görevi | Öneri getirdiği konular | Simülasyon etkisi |
|---|---|---|---|
| **Kabile bilgesi** | Törenler, gelenek, birlik | Tören, totem, yasalar | Şefe danışmanlık eder |
| **Avcı başı** | Av ve savunma | Büyük av, baskın, savaş | İtibarı av görevi ödülünü etkiler |
| **Şifacı** | Sağlık ve su | Salgın, kamp yeri, şifalı otlar | İtibarı şifa etkisini etkiler |
| **Taşçı** | Alet ve keşif | Yeni aletler, deneyler, eğitim | İtibarı keşif puanı ödülünü etkiler |
| **İz sürücü** | Keşif ve göç | Yeni vadiler, gelen gruplar | Riskli keşif önerileri |

- **İtibar (0–100, başlangıç 60):** Rol sahibinin önerisi halktan geçerse +8, reddedilirse −10. Diğer rolleri ilgilendiren kararlar onların itibarını da oynatır (ör. "gençler atölyeye" kararı avcı başının itibarını düşürür).
- İtibar rolün etkisini değiştirir: `etki = 0.85 + itibar / 400` (0.85 ile 1.10 arası).
- **İtibar 0 → görevden alma** ve yeni seçim.
- **Seçim:** her 3 oyun yılında bir ya da görevden almada. Adaylar kendini ateş başında tanıtır, sesli mecliste konuşur, halk oylar.

### Klanlar

Ateş Klanı (gelenek), Mızrak Klanı (güç), Yol Klanı (keşif ve yenilik). Oyuncular klana katılır; klanlar kendi sohbet kanalında örgütlenir ve seçimlerde aday çıkarır.

### Öneri kartları

Kartlar önceden yazılmış bir havuzdan otomatik gelir. Öneriyi oyunda ilgili meslek başının adıyla "gündeme gelen konu" olarak gösteririz; oyuncunun ağzından söylemediği bir söz yazılmaz.

---

## 8. Öneri (kart) sistemi

```json
{
  "id": "mamut",
  "rol": "avci",
  "metin": "Vadide büyük bir mamut sürüsü var. Hepimiz avlanırsak bir kışlık et olur, ama sürü bir daha bu vadiye dönmeyebilir.",
  "sol": { "baslik": "Az avlayın", "etki": {}, "itibar": { "bilge": 4 } },
  "tercih": "sag",
  "sag": { "baslik": "Büyük av", "etki": { "F": 60, "suru": -0.35, "P": -3 }, "itibar": {} },
  "kosul": { "bayrak": null, "en_erken_yil": null }
}
```

### Kart türleri

- **Anlık:** etki hemen uygulanır.
- **Kalıcı:** bir bayrak açar (köpek → av +%10, keşif indirimi).
- **Riskli:** sonucu zar belirler (keşif: %60 tohum + keşif puanı, %40 dört kişi kaybı).
- **Zincir:** önceki karara bağlıdır. Kızıl Kabile geri çevrilirse 4. yıldan sonra baskın kartı gelir; kabul edilirse totem kartı gelir.

### Sezon 1 öneri havuzu (prototipteki 10 öneri)

| Öneren rol | Öneri |
|---|---|
| İz sürücü | Kuzeyden gelen grubu kabul edelim (o haftanın yeni takipçileri) |
| Avcı başı | Mamut sürüsüne büyük av |
| Şifacı | Bulanık su yüzünden kampı taşıyalım |
| Taşçı | Közü saklama deneyi için bütün kuru odun |
| İz sürücü | Güneydeki yeşil vadiye keşif (riskli) |
| Kabile bilgesi | Ölüler için tören |
| Taşçı | Gençler atölyeye mi, ava mı? |
| Şifacı | Kurt yavrusunu besleyelim |
| Avcı başı | Geri çevrilen grup döndü: savaş mı, paylaşmak mı? (zincir) |
| Kabile bilgesi | Tek totem mi, iki totem mi? (zincir) |

---

## 9. Sohbet ve sesli meclis

### Ateş başı (yazılı sohbet)

- **#ateş-başı:** genel kanal. Her yeni öneri açıldığında sistem mesajı düşer ("Yeni öneri: Avcı başı @kaan.kaya").
- **Öneri konuları:** her önerinin kendi konusu; argümanlar orada yazılır, en çok beğenilen 3 argüman sonuç reel'inde okunur.
- **#atalar:** ata ruhu olan oyuncuların kanalı. Oy veremezler ama tavsiye bırakabilirler.
- **Klan kanalları:** yalnızca klan üyeleri.
- Sistem mesajları: kararlar, keşifler, yıl sonu raporu, doğum ve ölümler.

### Sesli ateş başı (sesli meclis)

- **Her pazar akşamı**, yıl kapanmadan önce 30–45 dakikalık sesli meclis.
- Rol sahipleri konuşmacıdır; halk dinler, söz ister (el kaldırma) ve kabile bilgesi söz verir.
- Seçim haftalarında adaylar sesli mecliste konuşur.
- Kayıt alınabilir; en iyi anlar reel'e dönüştürülür (konuşanların izniyle).
- Hafta içi serbest sesli odalar: klanlar için.

### Kurallar ve moderasyon

- Küfür filtresi, mesaj sınırı (yavaş mod), raporlama düğmesi.
- Her odanın moderatörü şefidir; isterse gönüllü "ateş bekçileri" seçer.
- Sesli mecliste konuşmacıyı susturma ve odadan çıkarma yetkisi yalnızca o odanın şefi ve ateş bekçilerindedir.
- Reşit olmayan oyuncular için ayrı kural: sesli odalarda özel mesajlaşma kapalı, kişisel bilgi paylaşımı yasak.

### Rozetler

- **İlk Ocak:** ilk 140 kayıt
- **Mağara Ressamı:** argümanı 25+ beğeni aldı
- **Ateş Bekçisi:** gönüllü moderatör
- **Kâhin:** sert kıştan önce odun biriktirdi
- **Çağ Atlatan:** Cilalı Taş'a geçilen yıl oy verdi
- **Ata:** bir kez ölüp yeniden doğdu

---

## 10. Oylama kuralları

- **Öneri oyları:** yaşayan her oyuncunun bir oyu var, basit çoğunlukla karar verilir. Eşitlikte şef karar verir.
- **Keşif oyu:** puan yetiyorsa en çok oy alan keşif; yetmiyorsa puan biriktirilir.
- **Bina oyu:** hangi binanın yükseltileceği.
- **Instagram story anketi:** yalnızca yönlendirme içindir; bağlayıcı oy sitededir (kişi başı tek oy böyle korunur).
- **Seçimler:** meslek başı adayı o meslekten ve en az 1 yıldır yaşayan bir oyuncu olmalıdır.
- **Ata ruhları** o yıl oy veremez.

---

## 11. Kazanma ve kaybetme

- **Kayıp:** yaşayan oyuncu sayısı sezon başındakinin %40'ının altına inerse ya da Moral = 0 olursa "Kabile dağıldı".
- **Sezon sonu (10. yıl):**

```
puan = yaşayan × 2 + moral × 2 + toplam bina seviyesi × 10 + keşif × 15 + (Cilalı Taş'a geçildiyse 100)
```

Kişisel tablo: tamamlanan görev sayısı, meslek rozetleri, kurtarılan yaralılar.

---

## 11A. Topluluklar arası ilişkiler: savaş, ittifak, ticaret, kalkan

Dünyada **birden fazla topluluk** vardır. Her birinin kendi köyü, ambarı, halkı ve sohbeti olur; hepsi aynı haritada yer alır. Bir oyuncu aynı anda tek topluluğa üyedir.

### Kim yönetir?

Her odanın kararlarını **kendi şefi** yürütür (bkz. bölüm 7). Odaların üstünde oyuna karışan bir yönetici yoktur.

### Savaş

1. Şef saldırı önerir, topluluk oylar (salt çoğunluk).
2. Savaş ilan edilir; saldırıdan önce **12 saat hazırlık** süresi vardır, karşı taraf bildirim alır.
3. Avcılar ve gönüllüler sefere katılır, savunanlar köyde kalır. İzciler yaklaşan sayıyı haber verir.
4. Sonucu sunucu hesaplar: katılan sayısı, alet keşifleri, gözcü kulesi seviyesi ve küçük bir şans payı.
5. Kaybeden **her şeyini değil, belli bir miktarı** kaybeder (aşağıdaki tablo).

#### Savaşı kaybeden ne kaybeder?

| Kaybedilir | Kaybedilmez |
|---|---|
| Ambardaki kaynakların en fazla %20'si (saldıran kaybederse götürdüğü erzak) | Kalan kaynaklar |
| Moral −8 | Binalar ve seviyeleri |
| Gelişim puanı −5 (içinde bulunulan çağın eşiğinin altına inmez) | Ulaşılan çağ ve keşifler |
| Savaşçıların bir kısmı yaralanır | Oyuncular: kimse kalıcı ölmez |

Her kaynaktan kişi başı 10 birimlik **dokunulmaz pay** vardır; ganimet bunun altına inemez. Kaybeden 24 saatlik kalkan alır.

Aynı topluluğa 3 günde en fazla bir kez saldırılabilir.

### Kalkan (savaşmama süresi)

Şef istediği zaman **1, 3 ya da 7 günlük** kalkan açar.

| Kalkan açıkken | Durum |
|---|---|
| Sana saldırılabilir mi? | Hayır |
| Sen saldırabilir misin? | Hayır |
| Ticaret ve ittifak | Serbest |
| Görevler, köy, oylama | Normal devam eder |

- Üzerine sefer yola çıktıktan sonra kalkan açılamaz.
- Kalkan bittikten sonra yenisi için **kalkan süresinin yarısı kadar** beklenir (sürekli saklanmayı önler).
- Yeni topluluk **7 günlük** otomatik kalkanla başlar.
- Savaşı kaybeden **24 saatlik** otomatik kalkan alır; bu bekleme süresine sayılmaz.
- Kalkan erken kaldırılabilir; o durumda da bekleme süresi işler.
- Köyün üstünde kubbe ve kalan süre herkese görünür.

### İttifak

- İki şefin de onayıyla kurulur. En fazla 2 müttefik.
- Müttefikler birbirine saldıramaz, savunmaya yardım gönderebilir, ortak sohbet kanalı açar.
- Bozmak için **24 saat önceden** haber verilir (ani ihanet olmaz). Bozma kroniğe yazılır.
- Kalkandaki topluluk müttefikine savaş yardımı gönderemez.

### Ticaret

- Şef teklif açar: "40 odun veriyorum, 30 yiyecek istiyorum".
- Teklif edilen mal ambardan hemen ayrılır (olmayan mal satılamaz).
- Karşı şef kabul ederse kervan yola çıkar; **4 saatte** ulaşır.
- Teklif 24 saatte kabul edilmezse mal geri döner. Gerçek para kullanılmaz.

---

## 12. Görsel tasarım ve ekranlar

### Karar: önce 2D izometrik, sonra istenirse 3D

| | **2D izometrik (seçilen)** | 3D |
|---|---|---|
| Görünüm | Klanlar / köy kurma oyunları hissi | Daha etkileyici, döndürülebilir |
| Telefonda | Hafif, hızlı açılır | Eski telefonda ısınma ve takılma riski |
| Emek | Az; hazır ücretsiz parçalar | Model, ışık, kamera işi çok daha fazla |
| Teknoloji | **Phaser** (ücretsiz, açık kaynak) | **Three.js** (Sezon 2+) |

Sunucu yalnızca veri gönderir (hangi bina, hangi seviye). Bu yüzden ileride 3D'ye geçmek arka yüzü değiştirmez.

### Ücretsiz görsel kaynakları

| Kaynak | Lisans | Kullanım |
|---|---|---|
| **Kenney** (kenney.nl) | CC0: ticari kullanım serbest, isim vermek zorunlu değil | İzometrik zemin, ağaç, kaya, arayüz; 3D paketleri de var |
| **Quaternius** | CC0 (indirirken paket sayfasından doğrula) | 3D aşaması için |
| Kendi çizimlerimiz | Bize ait | Mağara, deri çadır, mamut: hazır paketler çoğunlukla ortaçağ temalı, ilk çağ parçaları ayrıca çizilmeli |

Klanlar, Clash of Clans gibi oyunlardan yalnızca **tür** ilham alınır; görsel, isim ve arayüz kopyalanmaz.

### Sanat yönü

- Sıcak toprak tonları, yumuşak gölge, üstten çapraz (izometrik) kamera.
- Gece ve gündüz gerçek saate göre; sert kışta kar, kuraklıkta sararan zemin.
- Her mesleğin ayrı kıyafeti ve aleti (mızrak, sepet, balta, tokmak, ot torbası, keski, asa).
- Görev yapan oyuncu, ilgili binanın yanında adıyla görünür.

### Ekranlar

| Ekran | İçerik |
|---|---|
| Giriş / kayıt | Herkes kendi hesabını açar; girmeden oyun görünmez |
| **Köy** (ana ekran) | İzometrik harita, binalar, çalışan oyuncular, üstte kaynaklar. Binaya dokununca bilgi ve yükseltme oyu |
| **Görevim** | Mesleğin, iki görev kartı, geri sayım, "Topla" düğmesi |
| Meclis | Açık öneri, oylama, keşif ağacı |
| Ateş başı | Yazılı sohbet, sesli meclis bağlantısı |
| Kabile | Halk, meslekler, meslek başları, ata ruhları |
| Dünya | KITA III haritası: bütün topluluk köyleri, kalkanlar, yoldaki seferler ve kervanlar |
| Diplomasi | Savaş, ittifak, ticaret teklifleri ve kalkan |
| Kronik | Bütün kararlar |
| **Oda** | Oda kur ya da davet koduyla katıl |
| **Şef paneli** (odayı kuran) | Meslek ver, diplomasi, kalkan, davet kodu, sohbet yönetimi |

---

## 13. Teknik mimari (C# arka yüz)

Temel kural: **tarayıcıya asla güvenilmez.** Oyunu değiştiren her işlem sunucuda doğrulanır.

### 13.1 Teknolojiler (kesin karar)

| Katman | Teknoloji | Ücret |
|---|---|---|
| Arka yüz dili | **C#** | Ücretsiz |
| Çalışma ortamı | **.NET 10 (LTS)** | Ücretsiz, açık kaynak |
| Web / API | **ASP.NET Core** (Web API) | Ücretsiz |
| Gerçek zamanlı | **SignalR** (sohbet, canlı oy, köy güncellemesi) | Ücretsiz |
| Veri erişimi | **Entity Framework Core** + Npgsql, sürümlü göçler | Ücretsiz |
| Veritabanı | **PostgreSQL** (Neon, Frankfurt) | Ücretsiz plan |
| Giriş | **ASP.NET Core Identity** (kullanıcı adı + şifre, çerez) | Ücretsiz |
| Doğrulama | FluentValidation ya da yerleşik doğrulama | Ücretsiz |
| Ön yüz | **TypeScript** + **Phaser** (köy) + HTML/CSS (menüler) | Ücretsiz |
| Barındırma | **Render** (Docker) | Ücretsiz plan |
| Testler | xUnit, Testcontainers, Playwright | Ücretsiz |
| CI | GitHub Actions | Ücretsiz kota |
| Ses | Discord | Ücretsiz |

**Python kullanılmaz.** Oyun motoru olarak Godot seçilmedi: Godot 4'te C# ile yazılan oyunlar şu an web'e aktarılamıyor, oyun ise Instagram'dan bir bağlantıyla açılmalı.

### 13.2 Bütün resim

```
 Telefon / bilgisayar
   TypeScript + Phaser (köy, menüler)
        │ HTTPS + WebSocket (aynı adres, HttpOnly çerez)
        ▼
 ┌─────────────── ASP.NET Core (tek servis, Render) ───────────────┐
 │ statik dosyalar (wwwroot) · API · SignalR Hub                    │
 │ Identity · yetki · hız sınırı · doğrulama                        │
 │ Oyun kuralları: GorevServisi · OyServisi · YilServisi            │
 │ Simülasyon: saf C# kütüphanesi (Dunya.Sim)                       │
 └──────────────────────────────┬───────────────────────────────────┘
                                │ TLS, EF Core
                                ▼
                        PostgreSQL (Neon)
```

Ön yüz ve API aynı servisten yayınlanır: tek link, CORS derdi yok.

### 13.3 Proje yapısı

```
Dunya20.sln
├─ src/Dunya20.Web/        API uçları, SignalR Hub, Identity, wwwroot
├─ src/Dunya20.Oyun/       servisler ve kurallar
├─ src/Dunya20.Sim/        yıl kapanışı ve görev ödülü hesapları (saf C#)
├─ src/Dunya20.Veri/       DbContext, tablolar, göçler
├─ tests/                  birim, veritabanı, uçtan uca
├─ istemci/                TypeScript + Phaser kaynakları
└─ Dockerfile
```

### 13.4 API uçları

| Uç | Kim | İş |
|---|---|---|
| POST `/api/kayit` | Herkes | Hesap aç |
| POST `/api/oda`, `/api/oda/katil` | Oyuncu | Oda kur (kuran şef olur) ya da kodla katıl |
| POST `/api/giris`, `/api/cikis`, `/api/sifre` | Herkes / oturumlu | Giriş, çıkış, şifre değiştirme |
| GET `/api/koy` | Oyuncu | Kaynaklar, binalar, çalışanlar |
| GET `/api/gorevler` | Oyuncu | Mesleğine açık görevler |
| POST `/api/gorev/basla`, `/api/gorev/topla` | Oyuncu | Görev başlat, ödül al |
| POST `/api/tedavi` | Şifacı | Yaralıyı iyileştir |
| POST `/api/oy` | Yaşayan oyuncu | Öneri, keşif, bina, meslek başı oyu |
| POST `/api/mesaj` | Oyuncu | Sohbet (10 saniyede en fazla 3) |
| POST `/api/sef/meslek` | **Odanın şefi** | Meslek ver |
| POST `/api/sef/savas`, `/api/sef/ittifak`, `/api/sef/ticaret`, `/api/sef/kalkan` | **Odanın şefi** | Diğer odalarla etkileşim |
| POST `/api/sef/davet`, `/api/sef/sustur`, `/api/sef/cikar`, `/api/sef/devret` | **Odanın şefi** | Oda yönetimi |

### 13.5 Veritabanı tabloları

| Tablo | İçerik | Kritik kural |
|---|---|---|
| AspNetUsers (Identity) | hesap, şifre özeti | kullanıcı adı benzersiz |
| Oyuncu | meslek, tercih, durum, yaralı_bitis | meslek yalnızca kendi odasının şefince değişir |
| GorevTanimi | meslek, süre, ödül, bedel | ödüller istemciden gelmez |
| Gorev | oyuncu, tanım, başlangıç, bitiş, toplandı | oyuncu başına tek açık görev (benzersiz kısmi indeks) |
| Dunya | yıl, kaynaklar, moral, sürüm numarası | eşzamanlılık denetimi |
| Bina | tür, seviye | en fazla 3 |
| Oneri, Oy | öneri ve oylar | (öneri, oyuncu) birincil anahtar |
| Oda (topluluk) | ad, sef_id, davet_kodu, cag, gelisim_puani, ambar, kalkan_bitis, kalkan_bekleme_bitis | oyuncu tek odaya üye |
| Savas, Ittifak, TicaretTeklifi | taraflar, durum, zamanlar | sonuç bir kez işlenir; mal iki kez harcanamaz |
| Mesaj, Kronik, Denetim | sohbet, tarih, kayıt | denetim silinmez |

### 13.6 Oyun kuralları sunucuda

- **Görev başlatma:** meslek uygun mu, oyuncu yaşıyor ve sağlıklı mı, günlük hak var mı, kaynak yetiyor mu? Hepsi tek transaction içinde.
- **Ödül toplama:** süre sunucu saatiyle dolmuş mu, daha önce toplanmış mı? İkinci istek hiçbir şey vermez.
- **Yıl kapanışı ve oylama sonucu:** süresi dolunca sunucu kendisi işler; transaction + veritabanı kilidi ile aynı yıl iki kez kapanmaz.
- **Şefin yetkisi yalnızca kendi odasında geçer:** sunucu her istekte bunu denetler; bir oda diğerinin ambarını, sohbetini ve planını göremez.
- **Zamanlayıcı gerekmez:** sürelere istek geldiğinde bakılır (savaş ve kervanlar dahil). Sunucu uyusa bile hiçbiri kaybolmaz.

### 13.7 Güvenlik

| Tehdit | Önlem |
|---|---|
| Şifre tahmini | Identity kilitleme (5 hatada 15 dk), ASP.NET Core hız sınırlayıcı |
| Çalınan oturum | HttpOnly + Secure + SameSite çerez, HSTS |
| Sahte istek (CSRF) | Antiforgery jetonu; SignalR için kaynak (Origin) denetimi |
| XSS | Kullanıcı metni HTML olarak basılmaz, sıkı Content-Security-Policy |
| SQL enjeksiyonu | EF Core parametreli sorgular, elle birleştirilen SQL yok |
| Şef taklidi | Her şef işleminde sunucu, isteği yapanın o odanın şefi olduğunu veritabanından kontrol eder |
| Hile (süre, ödül) | Süre ve ödül yalnızca sunucuda hesaplanır |
| Gizli olay sızması | İstemciye ayrı veri modeli (DTO) gider; gizli alanlar içinde yoktur |
| Sırların sızması | Bağlantı dizesi yalnızca Render ortam değişkeninde, git'e girmez |

- Yeniden başlatmada herkesin oturumu düşmesin diye **Data Protection anahtarları veritabanında** saklanır (ücretsiz sunucunun diski kalıcı değildir).
- Oyuncu kullanıcı adı ve şifreyle kendisi kayıt olur. E-posta gerekmez; kayıtta verilen **kurtarma koduyla** şifre sıfırlanır.
- Sahte hesaba karşı: kayıt hız sınırı ve davet kodu; yeni üye ilk 24 saat oy veremez (testte kapalı).
- Gerçek halka açılmadan önce: KVKK aydınlatma metni, 13 yaş sınırı, "bildir" düğmesi. Site sahibi oyuna karışmaz, ancak taciz ya da yasa dışı içerik bildirimlerinde hesabı kapatabilecek bir teknik yetki bulunmalıdır.

### 13.8 Ön yüz sağlamlığı

- Bağlantı koparsa SignalR otomatik yeniden bağlanır, ardından durum baştan çekilir.
- Sunucu onaylamadan "yapıldı" yazılmaz; düğmeler gönderim sırasında kilitlenir.
- Köy çizimi yüklenmese de görev ve oy ekranları çalışır.
- Önce 360 piksel telefon ekranı test edilir.

### 13.9 Ücretsiz planın sınırları (Aralık 2026)

- **Render:** 15 dakika kimse uğramazsa sunucu uyur, uyanması yaklaşık 1 dakika sürer. Ayda 750 saat. Diske yazılan dosya kalmaz. Uzun aradan sonra ilk açan kişi biraz bekler.
- **Render'ın ücretsiz veritabanı kullanılmaz:** 30 gün sonra sona erer.
- **Neon:** 1 GB, süresiz ücretsiz; boşta uyur ve hızlı uyanır. Ara sıra elle yedek (`pg_dump`) alınır.
- **Alan adı gerekmez:** `…onrender.com` adresi yeter.
- **Oyuncu için her şey ücretsiz:** oyunda satın alma yok.

Büyüyünce ilk ücretli adım uyumayan sunucu olur. Planlar değişebileceği için kurulumdan önce fiyat sayfaları yeniden kontrol edilir.

### 13.10 Test ve 20 kişilik deneme

1. Birim testleri: görev ödülleri, yıl kapanışı, moral.
2. Veritabanı testleri: çift ödül, çift oy, çift yıl kapanışı, başka odanın şefinin işlemi reddedilmeli.
3. Uçtan uca: giriş → meslek ver → görev → topla → oy → yıl kapat.
4. 20 oyuncu linkten kendisi kayıt olur; 2 kişi birer oda kurup şef olur, diğerleri davet koduyla 10'ar kişi katılır.
5. 3–5 günlük deneme (her gün bir yıl). Ölçülecekler: kim hangi gün girdi, hangi meslek sıkıcı, kaynaklar bol mu kıt mı.

---

## 14. Yol haritası

| Aşama | İçerik |
|---|---|
| 1. Temel | C# proje, veritabanı, kayıt ve giriş, oda kurma, davet kodu, şef paneli, meslek verme |
| 2. Görevler | Görev başlat / topla, ortak ambar, yıl kapanışı |
| 3. Köy | 2D izometrik harita, binalar ve yükseltme |
| 4. Meclis | Öneri, keşif, sohbet (SignalR), kronik |
| 4A. Diplomasi | İkinci topluluk, ticaret, kalkan, ittifak, savaş |
| 5. Test | Otomatik testler, 20 kişilik deneme, denge ayarı |
| 6. Açılış | KVKK metni, Instagram doğrulaması, herkese açık kayıt |
| Sonra | 3D görünüm, Tunç Çağı |

---

## 15. Açık sorular

1. Günde 2 görev az mı, çok mu?
2. Oyuna uğramayan oyuncu yine yiyecek tüketsin mi? (Öneri: 7 gün girmeyen "seferde" sayılsın, tüketmesin.)
3. Oyuncu meslek değiştirme isteği gönderebilsin mi?
4. Savaş ganimeti %20 ve hazırlık süresi 12 saat uygun mu?

---

## Ek: Prototip ve paylaşım

**Prototip linki:** https://claude.ai/artifact/KGTmAoHc6aanwqPQGAWNf6

### Prototipte olanlar

- İlk açılışta kayıt ekranı: Instagram kullanıcı adı ve uğraş seçimi
- Şef girişi: yalnızca oyunun sahibine görünür; Claude hesabından sahip olduğu anlaşılır
- Dünya küresi (KITA III, sisli kıtalar, buzullar) ve kamp görünümü
- Rol sahiplerinin önerileri, oy verme, sonuç ilanı
- Ateş başı sohbeti ve sesli meclis önizlemesi
- Keşif ağacı, işgücü planı, yıl kapanışı ve simülasyon
- Kabile ekranı: şef, rol sahipleri, bütün halk (yaşayan, ata ruhu, yeni doğan)
- Kronik

### Ziyaretçiler için tanıtım modu

Linkle gelen ve oyunun sahibi olmayan kişi şef yetkilerine sahip değildir. Takılmadan bir sezonu baştan sona oynayabilmesi için "Şefin ilanını gör (tanıtım)" ve "Yılı kapat (tanıtım)" düğmelerini görür. Ekranda, gerçek oyunda bunları yalnızca şefin yapacağı yazar.

### Nasıl paylaşılır

1. Prototipin sayfasını claude.ai'de aç.
2. **Paylaş (Share)** düğmesine bas.
3. Linke sahip herkesin görebileceği seçeneği aç ve linki kopyala; Instagram story, bio ya da DM'de paylaş.
4. Paylaşımı istediğin zaman aynı menüden kapatabilirsin.

### Prototipin sınırları

Prototip eski sürümü gösterir: köy haritası, meslek verme ve görevler henüz onda yoktur.


- Her ziyaretçi kendi kopyasını oynar. Kayıt, oy ve sohbet yalnızca o kişinin tarayıcısında saklanır; oyuncular birbirini görmez.
- Ekrandaki diğer oyuncular, oy dağılımları ve ilk sohbet mesajları örnektir.
- Sesli meclis yalnızca görünüm önizlemesidir; ses bağlantısı yoktur.
- Paylaşırken "bu bir prototip, gerçek site yapım aşamasında" notu düşülmelidir.
- Gerçek giriş, çıkış, ortak oylama ve sohbet için bölüm 13'teki canlı site kurulmalıdır.


---

## Ek: Güncel durum (v1.4 — kod belgeden ileridedir; çelişkide KOD geçerlidir)

Bu belge v1.3'te yazıldı. Sonradan eklenen ve burada başka türlü anlatılmış olabilecek kurallar:

- **Giriş/kayıt:** kullanıcı adı + e-posta (zorunlu, doğrulamalı) + şifre, 13+ onayı. Google/Instagram girişi yok. E-postayla giriş, şifre sıfırlama, e-posta/şifre değiştirme ekranı var.
- **Çağ atlama tarihsizdir:** koşullar sağlanınca çağ hemen atlar; ekranda gün/saat gösterilmez. Sayaçlar (üretim, görev katılımı, gelişim eylemi, ticaret, savaş) yıl sonunda sıfırlanmaz; yalnızca yeni çağa geçince sıfırlanır (o çağın işi). Savaş kaybı çağı engellemez (yenilgi zaten gelişim puanını düşürür). Koşullar: gelişim, keşifler, üretim hedefi, katılım, gelişim eylemi, moral, savaş kaybı sınırı; 1. çağ geçişinden itibaren ticaret + ittifak (komşu kabile varsa), Demir Çağı'ndan itibaren savaş/ordu.
- **Şef:** üretim mesleği alamaz; görev çubuğu yoktur. Diplomasi, toplantı/oylama ve ekip görevi paneliyle yönetir. Üyeler şefe **güvensizlik önergesi** verebilir; şef seçimi (aday olma, oylama) vardır ve her 3 yılda bir dönem seçimi yapılır.
- **Binalar:** halk oylamasıyla seçilir, inşaatçı emriyle yapılır; sur ilk çağdan itibaren vardır ve çağa göre 8 ayrı stile sahiptir; binalara çağa göre taş temel, fener, sütun, cam panel eklenir.
- **Mesleklerde ustalık** (seviye → unvan/yeni görev), **mini oyunlar** (her meslek için; 3 motor: nişan, ritim, toplama; skor en çok %25 bonus).
- **Savaş:** taktik (dengeli/baskın/temkinli), sur savunması, yaralı askerler, kalkan, 3 turluk cephe raporu (iki tarafa bildirim).
- **Yıl sonu raporu** ekranı, **bildirim kutusu** (+ tarayıcı bildirimi), **kabile vitrini ve arama**, çömlek yokken yiyecek bozulması (%40).
- **Sıralama ve sezon:** her 10 yılda sezon biter; kabile sıralaması ve rozetler.
- **Sohbet:** küfür filtresi, ata ruhları için "Atalar" kanalı, oyuncu engelleme, şikâyet.
- **Yönetim:** ayrı yönetici paneli, şikâyet/engel/duyuru, hesap silme (tüm kişisel veriler silinir).
- **Güvenlik/yayın:** oran sınırlama, CSP, üretim açılış denetimi (e-posta, güçlü yönetici şifresi, gerçek LiveKit anahtarı), `docs/yayin-rehberi.md`.
- **Test:** 160+ otomatik test (`dotnet test`); yük testi `tools/yuk-testi.mjs` (20 eşzamanlı oyuncu isteğinde ≈220 istek/sn, p95 ≈135 ms, geliştirme derlemesinde); denge simülasyonu `tools/denge-simulasyonu.py`.

Henüz yok: "Nasıl oynanır" tanıtım turu, çağa özgü ayrı bina modelleri (yalnızca süs/stil farkı), ticaret ve ittifakı hesaba katan denge simülasyonu.

- **Asker ve silah stoğu (v1.5):** Kabilenin bastığı **asker sayısı** ve **silah stoğu** ayrı kaynaklardır (oyuncu olmayan askerler; NPC kuralının bilinçli istisnası). Taş ustası, tunç ustası ve demirci **silah** üretir; **Komutan** (İlk Çağ'dan) silah harcayıp **asker basar** (barışta da). Her asker ordu gücüne +1,5 ekler; savaşta ordu gücü ile aynı oranda asker de kaybedilir. Komutan ve demircinin ustalık seviyesine göre **rütbeleri** vardır (Onbaşı → Çavuş → Yüzbaşı → Albay → General; Çırak → Kalfa → Usta → Başusta → Demir Üstadı). Odadaki kişi sayısı `Sinir` (100) ile sınırlıdır. **Ekibe görev kendiliğinden verilmez:** şef hangi meslek için hangi görevi seçtiyse yalnızca o başlatılır.

- **Çağ modelleri (v1.6):** Köyün görünümü `cag_modelleri` paketindeki 8 çağlık modellerle çizilir (`istemci/public/modeller/cag/`): her çağın ana yapısı (mağara → kulübe → kerpiç ev → uzun ev → antik tapınak → ortaçağ evi → fabrika → modern bina), halkın evi, surları (duvar, kapı, kule; sur seviyesi yükseldikçe duvar yükselir) ve ortak doğa modelleri (meşe, çam, kaya, çalı, çimen, ateş). Her barınak bir ev olarak meydanda görünür; köy halk, çağ ve bina seviyesiyle genişler. Mevsimler zemini ve gökyüzünü boyar, kışın kar yağar. Anlık görevler, yardımlaşma, casus ve belge sistemi bu sürümde eklenmiştir.
