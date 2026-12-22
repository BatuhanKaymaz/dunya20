# Yayın rehberi (Render + Neon + LiveKit)

Bu rehber siteyi internete açmak için gerekenleri sıralar. **Hesap açma ve ödeme adımlarını sen yaparsın**; şifreleri ve anahtarları sohbete yazma, doğrudan ilgili sitenin ortam değişkeni alanına gir.

## 1. Hizmetler
| Ne için | Öneri | Not |
|---|---|---|
| Web sunucusu | Render (Web Service, Docker) | Depodaki `Dockerfile` kullanılır; `render.yaml` hazırdır |
| Veritabanı | Neon (PostgreSQL) | Bağlantı adresini kopyala |
| Sesli sohbet | LiveKit Cloud (ya da kendi sunucun) | `wss://...` adresi, API anahtarı ve gizli anahtar |

## 2. Ortam değişkenleri (Render → Environment)
| Değişken | Değer |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `ConnectionStrings__Postgres` | Neon bağlantı cümlesi (`Host=...;Database=...;Username=...;Password=...;SSL Mode=Require`) |
| `Yonetici__Adlar__0` | Yönetici kullanıcı adı (ör. `siteyoneticisi`) — kayıt olunamaz, ilk açılışta oluşturulur |
| `Yonetici__Sifre` | **Güçlü, en az 12 karakterli** şifre (demo şifresi olamaz) |
| `Google__ClientId` / `Google__ClientSecret` | (İsteğe bağlı) Google ile giriş. İkisi birlikte ayarlanmalı; ayarlanmazsa düğme görünmez |
| `LiveKit__Url` | `wss://...` |
| `LiveKit__ApiKey` | LiveKit API anahtarı (`devkey` olamaz) |
| `LiveKit__ApiSecret` | LiveKit gizli anahtarı (en az 32 karakter) |
| `Oyun__YilSaati` | Boş bırak (varsayılan 168 = 1 hafta). Test için `24` (1 gün = 1 yıl) |
| `GuvenilirProxy` | Yayında varsayılan açıktır (gerçek istemci IP'si için); proxy arkasında değilsen `false` yap |

Yayın ortamında demo/zayıf şifre ya da geliştirme anahtarı varsa **uygulama başlamayı reddeder** (`UretimKontrolu`); hata mesajı hangi ayarın düzeltileceğini söyler.

## 2b. Google ile giriş (isteğe bağlı)
1. <https://console.cloud.google.com> → proje oluştur → **APIs & Services → OAuth consent screen**: uygulama adı, destek e-postası, gizlilik politikası bağlantısı (`https://SİTEN/gizlilik.html`). Yayın durumunu **"In production"** yap (yoksa yalnızca eklediğin test kullanıcıları girebilir).
2. **Credentials → Create credentials → OAuth client ID → Web application**.
3. **Authorized redirect URIs**: `https://SİTEN/api/google/donus` (yerel deneme için ayrıca `http://localhost:5080/api/google/donus`).
4. Çıkan **Client ID** ve **Client secret** değerlerini Render ortam değişkenlerine gir (`Google__ClientId`, `Google__ClientSecret`). Gizli anahtarı sohbete ya da depoya yazma.
5. Yalnızca `openid` kapsamı istenir (e-posta/ad alınmaz); Google'ın ek doğrulama süreci gerektirmez.
6. Yerel denemede: `src/Dunya20.Web/appsettings.Local.ornek.json` dosyasını `appsettings.Local.json` olarak kopyala ve iki değeri yaz. Bu dosya `.gitignore`'dadır, depoya girmez. Sunucuyu yeniden başlat; giriş sayfasında "Google ile giriş yap" düğmesi görünür.

## 3. Yayından önce kontrol listesi
- [ ] `istemci/public/gizlilik.html` içindeki **köşeli parantezli** yerleri doldur (yayıncı adı, adres, e-posta, hizmet sağlayıcılar, tarih) ve bir hukuk danışmanına okut.
- [ ] Yönetici şifresini yalnızca Render ortam değişkenine yaz; depoya veya sohbete yazma.
- [ ] Yönetici hesabıyla giriş yapıp "🛠 Yönetici" panelini, bir deneme şikâyeti ve duyuruyu dene.
- [ ] Bir deneme hesabı açıp **Ayarlar → Hesabımı sil** akışını dene.
- [ ] Neon'da otomatik yedeklemenin açık olduğunu doğrula.
- [ ] `Oyun__YilSaati` değerini karar ver (gerçek oyun: 168).
- [ ] Denge: `python tools/denge-simulasyonu.py 120 15` ile çağ ilerleme hızını gözden geçir; gerçek oyuncularla birkaç gün izle.

## 4. Güncelleme
Kod GitHub'a gönderilince Render yeniden derler; veritabanı geçişleri (migration) açılışta kendiliğinden uygulanır. Geri almak için Render'da önceki sürüme dön.
