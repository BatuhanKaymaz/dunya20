# C# arka yüz — 1. Temel (Implementation Plan)

**Spec:** `DUNYA20-oyun-tasarim-belgesi.md` (taslak 1.3). Çelişen yerde belge geçer; kullanıcı kararı: siteyi belgeye uydur.
**Yürütme:** tek oturumda, görev görev (executing-plans). Eski `web/` (Next.js + Supabase) ilk C# sürümü çalışana kadar yerinde kalır.

**Goal:** Kayıt, giriş, oda kurma, davet koduyla katılma, şef paneli ve meslek verme: C#/.NET 10 ve PostgreSQL üzerinde.

**Architecture:** `src/Dunya20.Web` (ASP.NET Core minimal API + Identity çerez girişi + statik ön yüz), `src/Dunya20.Veri` (EF Core, tablolar), `src/Dunya20.Oyun` (kurallar: oda, meslek). Ön yüz `istemci/` altında TypeScript + Vite, derlenip `wwwroot`a gider.

**Tech Stack:** .NET 10 (SDK 10.0.405), ASP.NET Core, EF Core + Npgsql, Identity, xUnit, Testcontainers (PostgreSQL), TypeScript, Vite.

## Global Constraints (belgeden)
- Kullanıcı adı + şifre; **e-posta yok**; kayıtta bir kez gösterilen **kurtarma kodu** şifre sıfırlar (13.7).
- Identity kilitleme: 5 hatalı girişte 15 dk. Çerez: HttpOnly, Secure (yayında), SameSite=Lax.
- Oyuncu aynı anda **tek odada**; oda en fazla **30** kişi (7).
- Odayı kuran şeftir; şef yetkisi yalnızca kendi odasında; sunucu her istekte veritabanından denetler (13.6–13.7).
- Meslekler: avcı, toplayıcı, oduncu, inşaatçı, şifacı, taş ustası, izci; yeni üye "çırak". Şef bir oyuncunun mesleğini **haftada bir** değiştirebilir (4); her değişiklik kronikte.
- Şef: meslek verir, davet kodunu yeniler, susturur, çıkarır, şefliği devreder (7).
- Şef 7 gün girmezse şeflik odada en uzun süredir bulunan aktif oyuncuya geçer (sonraki aşama).
- 13 yaş beyanı kayıtta zorunlu; 360 px telefon önce.
- Bağlantı dizesi git'e girmez (yayında ortam değişkeni).

## Review Focus
Başka odanın şefi işlem yapamaz; çıkarılan kişi koda rağmen geri girebilir mi (belge susuyor: **girebilir**, şef yenilemezse aynı kodla); aynı anda iki odaya katılma denemesi; kurtarma kodu ikinci kez kullanılamaz; şef kendini çıkaramaz.

## Görevler
1. **İskelet ve kimlik:** çözüm, projeler, `Oyuncu`/`Oda`/`Kronik` tabloları, Identity (kullanıcı adı), kayıt-giriş-çıkış-şifre-kurtarma uçları. Testler: kayıt+giriş, aynı ad reddi, kilitleme, kurtarma kodu tek kullanımlık.
2. **Odalar:** oda kur (kuran şef), davet koduyla katıl, tek oda kuralı, 30 sınırı, `GET /api/oda`. Testler.
3. **Şef işlemleri:** meslek ver (haftada bir), davet yenile, sustur, çıkar, devret; hepsi yalnızca o odanın şefine. Testler.
4. **Ön yüz:** giriş/kayıt, oda kur/katıl, kabile listesi ve şef paneli; mevcut renk ve karakter görünümü.
5. **Yayın hazırlığı:** Dockerfile, GitHub Actions, README, çalıştırma betikleri.
