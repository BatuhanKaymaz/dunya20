# Dünya 2.0 — Oyun odaları tasarımı

Durum: onaylandı · 19 Aralık 2026

Bu belge, `2026-12-19-ilk-surum-design.md` belgesinin yerini alır. Büyük oyun tasarım belgesiyle çeliştiği yerde bu belge geçerlidir.

## Amaç
Herkes kendi oyun odasını kurabilsin, arkadaşlarını toplasın ve kendi kabilesini birlikte yönetsin. Site sahibi oyunu yönetmez, yalnızca siteyi düzenler.

## Temel fikir
- **Oda = bir kabile.** Her odanın kendi üyeleri, şefi, anketleri, sohbeti, sesli meclisi ve oyun durumu vardır.
- **Odayı kuran otomatik olarak şef olur.** Ayrıca onay gerekmez.
- **Şef yetki dağıtır** (Discord mantığı). Yetkiler yalnızca o odada geçerlidir.
- **Oyunu oyuncular oynar.** Başlatmak, anket açmak, yılı ilerletmek odanın işidir.
- **Site admini** oyuna karışmaz.

## Roller
| Kim | Ne yapar |
|---|---|
| Ziyaretçi | Açık odaların listesini görür |
| Üye | Oda kurar ya da odaya katılır, oy verir, yazışır, sesli meclise girer |
| Yetkili | Şefin verdiği yetkileri kendi odasında kullanır |
| Şef | Odanın her şeyi: ayarlar, yetkiler, oyunu başlatma, odayı silme |
| Site admini | Ana sayfa yazıları, duyurular, oda kuralları metni, şikâyetler |

### Oda yetkileri
Anket açma · anket kapatma · üye kabul etme · mesaj silme · susturma (yazı ve ses) · odadan çıkarma.

Yetki gruplarını ve oyunu yalnızca şef yönetir. Yetkili kişi şefe ya da başka yetkiliye işlem yapamaz.

## Oda
- **Açık oda:** listede görünür, isteyen katılır.
- **Davetli oda:** listede görünmez, davet kodu ya da linkiyle girilir.
- Şef isterse katılanları onaylayabilir.
- Şef ayrılırken şefliği başka bir üyeye devreder ya da odayı siler.

## Ekranlar
```
ANA SAYFA                          ODA
┌──────────────────────┐          ┌─────────────────────────────┐
│ DÜNYA 2.0     Giriş  │          │ ← Odalar   Mağara Halkı  ⚙ │
├──────────────────────┤          ├───────┬─────────────────────┤
│ [ + Oda kur ]        │          │ Oyun  │  açık anket         │
│ Davet kodu: [     ]  │          │ Sohbet│  oy ver             │
│                      │          │ Ses   │                     │
│ Mağara Halkı   12 👤 │          │ Kabile│  şef ⭐ yetkililer  │
│ Kuzey Kabilesi  4 👤 │          │       │  üyeler             │
└──────────────────────┘          └───────┴─────────────────────┘
```
**Güncelleme (kullanıcı kararı):** Odada sekme ve yan menü yoktur; anket, sesli sohbet, yazılı sohbet ve üyeler aynı ekranda durur (geniş ekranda üç sütun, telefonda alt alta).

Telefonda soldaki menü alta iner. ⚙ (oda ayarları ve yetkiler) yalnızca şefe görünür.

## Aşamalar
| Aşama | İçerik |
|---|---|
| **1** | Oda kurma ve katılma, şef, yetki grupları, anket, yazılı sohbet, oyunu başlatma, şikâyet, site admin sayfası |
| **2** | Sesli meclis (LiveKit) |
| **3** | Oyunun kendisi: yıl döngüsü, yiyecek, ateş, barınak, keşifler, kamp görüntüsü (büyük belgedeki kurallar, her odaya ayrı) |

## Yaklaşımlar
| Yol | Bedeli | Sonuç |
|---|---|---|
| Mevcut kodun üstüne oda eklemek | Giriş, hız sınırı ve anket mantığı korunur; yetkiler odaya göre yeniden yazılır | **Önerilen** |
| Sıfırdan yazmak | Çalışan kısımlar boşa gider | Elendi |
| Odaları Discord'da tutmak | Ses hazır gelir ama oyun siteden kopar | Elendi: odalar sitede isteniyor |

## Güvenlik
- Her yetki kontrolü veritabanında, odaya göre yapılır: bir odanın şefi başka odaya dokunamaz.
- Mesajlar hız sınırlıdır (10 saniyede 3 mesaj, en fazla 500 karakter).
- Sesli meclis kayda alınmaz.

## Benim verdiğim kararlar (kontrol et)
1. **Site admini şikâyet edilen odayı kapatabilir ve kullanıcıyı engelleyebilir.** Herkes oda kurabildiği ve 13 yaş üstü herkes sese girebildiği için, taciz olduğunda müdahale edecek biri gerekir. Admin oyunu yönetmez, yalnızca şikâyetlere bakar.
2. **Kayıt e-posta ve şifreyledir, kullanıcı adını kişi kendi seçer** (kullanıcı kararı). Instagram DM onayı yoktur. Şifre e-postayla yenilenir. E-posta doğrulaması, e-posta servisi açılınca yayında etkinleştirilir.
3. Bir kişi en fazla 3 oda kurabilir, birden fazla odaya katılabilir.
4. Bir odada en fazla 100 üye olur.
5. Görünüm aynı renklerle, yukarıdaki oda düzeniyle yapılır.

## Sonraya kalan hesaplar
Supabase, Cloudflare ve (2. aşamada) LiveKit. Yerleri kodda boş bırakılır.

## Oyun döngüsü (kullanıcı onayı, 19 Aralık 2026)
Her üye 24 saatte 5 iş yapar (avlan, topla, odun, barınak, alet, şifa). Gelişim çubuğu (yaşayan üye başına 4 iş) dolunca yıl kendiliğinden kapanır. Keşfi şef ya da anket açma yetkisi olan seçer. Kayıplar ata ruhu olur ve ertesi yıl döner; şef ölmez. Sezon sonu ve kabilenin dağılması henüz yoktur.
