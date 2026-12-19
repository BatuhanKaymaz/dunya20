# Dünya 2.0

Oyun odaları üzerinden oynanan medeniyet kurma oyunu. Odayı kuran şef olur; üyeler çalıştıkça yıllar ilerler ve kabile yeni çağlara geçer.

- `web/` — site (Next.js, Supabase, LiveKit)
- `docs/superpowers/specs/2026-12-19-oda-tasarimi.md` — güncel tasarım
- `DUNYA20-oyun-tasarim-belgesi.md` — ilk büyük oyun belgesi (yer yer eskidi)

## Bilgisayarda çalıştırma

Docker açık olmalı.

```sh
cd web
npm install
npx supabase start          # yerel veritabanı; adres ve anahtarları yazdırır
cp .env.example .env.local  # değerleri doldur
npm run dev
```

Sesli sohbet için yerel ses sunucusu:

```sh
docker run -d --name dunya20-livekit -p 7880:7880 -p 7881:7881 -p 7882:7882/udp livekit/livekit-server --dev --bind 0.0.0.0 --node-ip 127.0.0.1
```

Testler: `npx vitest run` ve `npx supabase test db`.
Admin hesabı: `node scripts/admin-olustur.mjs`.
