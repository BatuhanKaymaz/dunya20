# Dünya 2.0 — İlk sürüm tasarımı

Durum: onay bekliyor · 19 Aralık 2026

Bu belge, `DUNYA20-oyun-tasarim-belgesi.md` ile çeliştiği yerde geçerlidir.

## Amaç
Takipçilerin gerçekten kayıt olup aynı anketi görüp oy verdiği, adminin ayrı bir sayfadan yönettiği ve yetki dağıtabildiği canlı bir site.

## Kapsam
**Var:** kayıt ve giriş, üye onayı, admin sayfası, yetki grupları, anket, oyunu başlatma, üye sayacı.

**Sonraya kalanlar:** sohbet, sesli meclis, kamp ve dünya görüntüsü, simülasyon ve yıl kapanışı, roller ve itibar, keşifler, işgücü.

**Olmayacak:** takas, rol sahibi önerileri (yerine anket).

## Kararlar
- Oyun 0 kişiyle başlar, admin başlatır.
- Web sitesi herkese aynı görünür. Yalnızca adminin ayrı dashboard'u vardır.
- Yetkiler Discord mantığıyla dağıtılır.
- Barındırma Cloudflare, veritabanı ve giriş Supabase.

## Yaklaşımlar
| Yol | Bedeli | Sonuç |
|---|---|---|
| Prototipi büyütmek | Veriler tarayıcıda kalır, yetki ve şifre gerçek olmaz | Elendi |
| Cloudflare + Supabase | Next.js uyarlayıcıyla çalışır, bazı özellikleri eksiktir | **Seçildi** |
| Netlify ya da Vercel Pro | Kredi sınırı ya da aylık ücret | Elendi |

## Sayfalar
| Adres | Kim | İçerik |
|---|---|---|
| `/` | Herkes | Oyun başlamadıysa toplanan kişi sayacı; açık anket; kapanan anketlerin sonuçları |
| `/kayit`, `/giris` | Herkes | Instagram kullanıcı adı ve şifre; kayıtta 13 yaş beyanı |
| `/admin` | Yalnızca admin | Üyeler, yetki grupları, anketler, oyunu başlat |

## Hesaplar ve onay
1. Kullanıcı Instagram adı ve şifreyle kayıt olur (şifre en az 10 karakter).
2. Site tek kullanımlık bir kod gösterir; kullanıcı bunu @dunya20official'a DM atar.
3. Admin ya da yetkili kişi DM'i görüp üyeyi onaylar.
4. Onaylanmamış üye izler, oy veremez.

Admin hesabı kurulumda bir kez oluşturulur; şifresini admin kendisi belirler ve depoya ya da sohbete yazılmaz.

## Yetkiler
Admin grup oluşturur (ör. "Anketçi"), yetkileri işaretler, grubu üyelere verir.

| Yetki | Ne yapar |
|---|---|
| Anket açma | Yeni anket yayınlar |
| Anket kapatma | Açık anketi kapatır ve sonucu yayınlar |
| Üye onaylama | DM kodunu kontrol edip onaylar |

Yetkili kişi bu işleri ana sayfada çıkan ek düğmelerle yapar; `/admin`'e giremez. Grup yönetmek, anket silmek ve oyunu başlatmak yalnızca admindedir.

## Anket
- Soru ve 2–4 seçenek. Aynı anda tek anket açıktır.
- Onaylı her üyenin bir oyu vardır ve değiştirilemez.
- Sonuçlar oy verince ya da anket kapanınca görünür. Kimin ne oy verdiği gösterilmez.

## Güvenlik
- Her yetki kontrolü veritabanında yapılır (RLS ve fonksiyonlar); düğmeyi gizlemek yeterli sayılmaz.
- Gizli anahtar yalnızca sunucuda tutulur.
- Giriş ve kayıtta Cloudflare Turnstile ve hız sınırı.
- Testler: yetkisiz biri anket açamaz, onaysız üye oy veremez, ikinci oy yazılamaz.

## Benim verdiğim kararlar (kontrol et)
1. Girişte e-posta istenmez. Bu yüzden "şifremi unuttum" yoktur; şifreyi admin sıfırlar.
2. Admin girişi yalnızca kullanıcı adı ve şifredir; iki adımlı doğrulama kullanıcı isteğiyle kaldırıldı (19 Aralık 2026).
3. Admin kullanıcı adı `dunya20official` olur; kayıtta başkası alamaz.
4. Kayıtta uğraş seçimi ilk sürümde yoktur.

## Uygulayana bırakılanlar
Tablo adları, klasör yapısı, görsel düzen (prototipin renkleri korunur), yerel geliştirme ve test kurulumu.
