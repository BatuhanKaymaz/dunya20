# Dünya 2.0

Oyun odaları üzerinden oynanan medeniyet kurma oyunu. Odayı kuran şef olur; oyuncular mesleklerinin görevlerini yapar, köy büyür, çağlar ilerler.
Tasarım: [DUNYA20-oyun-tasarim-belgesi.md](DUNYA20-oyun-tasarim-belgesi.md) (güncel olan bu belge).

## Yapı

| Klasör | İçerik |
|---|---|
| `src/Dunya20.Web` | ASP.NET Core API, giriş (Identity), statik ön yüz (`wwwroot`) |
| `src/Dunya20.Oyun` | Oyun kuralları (oda, şef, meslek) |
| `src/Dunya20.Veri` | EF Core tabloları ve göçler (PostgreSQL) |
| `tests/Dunya20.Testler` | xUnit testleri; gerçek PostgreSQL kapsayıcısı kullanır |
| `istemci/` | TypeScript ön yüz (Vite), `wwwroot`a derlenir |
| `web/` | **Eski** Next.js + Supabase denemesi; C# sürümü bunun yerini aldı |

## Bilgisayarda çalıştırma (Docker açık olmalı)

```sh
docker run -d --name dunya20-pg -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=dunya20 -p 54330:5432 postgres:17
(cd istemci && npm ci && npm run build)
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/Dunya20.Web --urls http://localhost:5080
```

Testler: `dotnet test` (kapsayıcıyı kendisi açar). Ön yüz: `cd istemci && npm run build`.

## Yayın (Render + Neon)

1. Neon'da PostgreSQL oluştur (Frankfurt); bağlantı dizesini al.
2. Render'da bu depodan **Docker** servisi aç; ortam değişkeni: `ConnectionStrings__Postgres` = Neon dizesi.
3. Gizli değerler yalnızca Render panelinde durur, git'e girmez. Göçler uygulama açılırken kendiliğinden uygulanır.
