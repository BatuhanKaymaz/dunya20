using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;
using Dunya20.Oyun;

namespace Dunya20.Web.Uclar;

public record GorevIstegi(string? Kod);
public record KesifIstegi(string? Kod);
public record BinaIstegi(string? Tur);
public record MiniIstegi(int Skor);
public record HedefOdaIstegi(int Hedef);
public record SavasIstegi(int Hedef, string? Taktik);
public record VitrinIstegi(string? Aciklama, bool IttifagaAcik);
public record SecimOyIstegi(string? Secim);
public record AnlikBaslatIstegi(string? Kod);
public record IstekIstegi(string? Tur, decimal? Miktar);
public record AnlikBitirIstegi(Guid Token, int Skor);
public record OyuncuEngelIstegi(string? Hedef, bool Engelle);
public record KimlikIstegi(int Id);
public record TakasIstegi(int Hedef, string? VerTur, decimal VerMiktar, string? IsteTur, decimal IsteMiktar);
public record EkipIstegi(Dictionary<string, string>? Secimler);
public record OrtakGorevIstegi(string? Tur, int Hedef);

public static class KoyUclari
{
    static IResult Cevap(Sonuc s) => s.Tamam ? Results.Ok() : Results.Json(new { hata = s.Hata }, statusCode: s.Kod);

    public static void Ekle(WebApplication app)
    {
        var g = app.MapGroup("/api").RequireAuthorization().RequireRateLimiting("api");
        Guid Kim(HttpContext h) => Guid.Parse(h.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);

        g.MapGet("/koy", async (HttpContext h, KoyKurallari k) =>
            await k.KoyAsync(Kim(h)) is { } d ? Results.Ok(d) : Results.Json(new { hata = "Bir odada değilsin." }, statusCode: 404));
        g.MapPost("/gorev/basla", async (GorevIstegi i, HttpContext h, KoyKurallari k) => Cevap(await k.BaslatAsync(Kim(h), i.Kod)));
        g.MapPost("/gorev/topla", async (HttpContext h, KoyKurallari k) => Cevap(await k.ToplaAsync(Kim(h))));
        g.MapPost("/secim/guven-ac", async (HttpContext h, SecimKurallari s) => Cevap(await s.GuvenAcAsync(Kim(h))));
        g.MapPost("/istek", async (IstekIstegi i, HttpContext h, YardimKurallari y, SohbetBaglantilari t) =>
        {
            var (s, kimler, metin) = await y.IsteAsync(Kim(h), i.Tur, i.Miktar);
            if (s.Tamam && kimler is { Count: > 0 }) await t.CanliAsync(kimler, metin!);
            return Cevap(s);
        });
        g.MapPost("/istek/sure", async (HttpContext h, YardimKurallari y, SohbetBaglantilari t) =>
        {
            var (s, kimler, metin) = await y.SureIsteAsync(Kim(h));
            if (s.Tamam && kimler is { Count: > 0 }) await t.CanliAsync(kimler, metin!);
            return Cevap(s);
        });
        g.MapPost("/anlik/basla", async (AnlikBaslatIstegi i, HttpContext h, AnlikGorevKurallari a) =>
        {
            var (s, veri) = await a.BaslatAsync(Kim(h), i.Kod);
            return s.Tamam ? Results.Ok(veri) : Results.Json(new { hata = s.Hata }, statusCode: s.Kod);
        });
        g.MapPost("/anlik/bitir", async (AnlikBitirIstegi i, HttpContext h, AnlikGorevKurallari a) =>
        {
            var (s, veri) = await a.BitirAsync(Kim(h), i.Token, i.Skor);
            return s.Tamam ? Results.Ok(veri) : Results.Json(new { hata = s.Hata }, statusCode: s.Kod);
        });
        g.MapPost("/secim/ac", async (HttpContext h, SecimKurallari s) => Cevap(await s.SecimAcAsync(Kim(h))));
        g.MapPost("/secim/aday-ol", async (HttpContext h, SecimKurallari s) => Cevap(await s.AdayOlAsync(Kim(h))));
        g.MapPost("/secim/oy", async (SecimOyIstegi i, HttpContext h, SecimKurallari s) => Cevap(await s.OyAsync(Kim(h), i.Secim)));
        g.MapPost("/oyuncu-engel", async (OyuncuEngelIstegi i, HttpContext h, DunyaDb db) =>
        {
            var kim = Kim(h);
            var hedef = await db.Users.Where(u => u.NormalizedUserName == (i.Hedef ?? "").Trim().TrimStart('@').ToUpperInvariant()).Select(u => (Guid?)u.Id).FirstOrDefaultAsync();
            if (hedef is null) return Results.Json(new { hata = "Böyle bir oyuncu yok." }, statusCode: 404);
            if (hedef == kim) return Results.BadRequest(new { hata = "Kendini engelleyemezsin." });
            var var_ = await db.OyuncuEngelleri.SingleOrDefaultAsync(e => e.Engelleyen == kim && e.Engellenen == hedef);
            if (i.Engelle && var_ is null)
            {
                if (await db.OyuncuEngelleri.CountAsync(e => e.Engelleyen == kim) >= 200) return Results.Json(new { hata = "En çok 200 oyuncu engellenebilir." }, statusCode: 409);
                db.OyuncuEngelleri.Add(new OyuncuEngeli { Engelleyen = kim, Engellenen = hedef.Value });
            }
            else if (!i.Engelle && var_ is not null) db.OyuncuEngelleri.Remove(var_);
            await db.SaveChangesAsync();
            return Results.Ok();
        });
        g.MapGet("/engellediklerim", async (HttpContext h, DunyaDb db) =>
        {
            var kim = Kim(h);
            return Results.Ok(await db.OyuncuEngelleri.AsNoTracking().Where(e => e.Engelleyen == kim).Join(db.Users, e => e.Engellenen, u => u.Id, (e, u) => u.UserName).OrderBy(x => x).ToListAsync());
        });
        g.MapGet("/siralama", async (HttpContext h, DunyaDb db) =>
        {
            var kim = Kim(h);
            var odaId = await db.Oyuncular.Where(x => x.Id == kim).Select(x => x.OdaId).SingleAsync();
            var puanlar = await Siralama.PuanlarAsync(db);
            var sirali = puanlar.OrderByDescending(x => x.Value).ThenBy(x => x.Key).ToList();
            var ilk = sirali.Take(20).ToList();
            var ad = await db.Odalar.AsNoTracking().Where(o => ilk.Select(x => x.Key).Contains(o.Id)).Select(o => new { o.Id, o.Ad, o.Cag, o.Sezon }).ToDictionaryAsync(o => o.Id);
            object? ben = null;
            if (odaId is { } id && puanlar.TryGetValue(id, out var p)) ben = new { sira = 1 + sirali.Count(x => x.Value > p), toplam = sirali.Count, puan = p, odaId = id };
            return Results.Ok(new { liste = ilk.Select((x, i) => new { sira = i + 1, id = x.Key, ad = ad[x.Key].Ad, cag = ad[x.Key].Cag, puan = x.Value }), ben });
        });
        g.MapGet("/rozetlerim", async (HttpContext h, DunyaDb db) =>
        {
            var kim = Kim(h);
            return Results.Ok(await db.Rozetler.AsNoTracking().Where(r => r.OyuncuId == kim).OrderByDescending(r => r.Sezon).Select(r => new { r.Sezon, r.Sira, r.Puan, r.Tur, kabile = r.KabileAdi }).ToListAsync());
        });
        g.MapGet("/yil-raporu", async (HttpContext h, DunyaDb db) =>
        {
            var kim = Kim(h);
            var odaId = await db.Oyuncular.Where(x => x.Id == kim).Select(x => x.OdaId).SingleAsync();
            var r = odaId is null ? null : await db.YilRaporlari.AsNoTracking().Where(x => x.OdaId == odaId).OrderByDescending(x => x.Yil).FirstOrDefaultAsync();
            return r is null ? Results.Json(new { hata = "Henüz yıl raporu yok." }, statusCode: 404)
                : Results.Ok(new { yil = r.Yil, uretim = r.Uretim, yiyecekTuketim = r.YiyecekTuketim, odunTuketim = r.OdunTuketim, bozulan = r.Bozulan, olen = r.Olen, dogan = r.Dogan, moralOnce = r.MoralOnce, moralSonra = r.MoralSonra, kitlik = r.Kitlik, olaylar = r.Olaylar, cagNotu = r.CagNotu });
        });
        g.MapGet("/bildirimler", async (HttpContext h, DunyaDb db) =>
        {
            var kim = Kim(h);
            var liste = await db.Bildirimler.AsNoTracking().Where(b => b.OyuncuId == kim).OrderByDescending(b => b.Id).Take(30)
                .Select(b => new { b.Id, b.Tur, b.Metin, b.Zaman, b.Okundu }).ToListAsync();
            return Results.Ok(new { okunmamis = await db.Bildirimler.CountAsync(b => b.OyuncuId == kim && !b.Okundu), liste });
        });
        g.MapPost("/bildirimler/oku", async (HttpContext h, DunyaDb db, TimeProvider saat) =>
        {
            var kim = Kim(h);
            await db.Bildirimler.Where(b => b.OyuncuId == kim && !b.Okundu).ExecuteUpdateAsync(s => s.SetProperty(b => b.Okundu, true));
            await Bildirimler.TemizleAsync(db, kim, saat.GetUtcNow());
            return Results.Ok();
        });
        g.MapPost("/gorev/mini", async (MiniIstegi i, HttpContext h, KoyKurallari k) => Cevap(await k.MiniAsync(Kim(h), i.Skor)));
        g.MapPost("/sef/toplanti", async (HttpContext h, KoyKurallari k) => Cevap(await k.ToplantiAsync(Kim(h))));
        g.MapPost("/sef/ortak-gorev", async (OrtakGorevIstegi i, HttpContext h, KoyKurallari k) => Cevap(await k.OrtakGoreviVerAsync(Kim(h), i.Tur, i.Hedef)));
        g.MapPost("/sef/ortak-gorev/iptal", async (HttpContext h, KoyKurallari k) => Cevap(await k.OrtakGoreviIptalAsync(Kim(h))));
        g.MapPost("/sef/ekip-gorevi", async (EkipIstegi i, HttpContext h, KoyKurallari k) => Cevap(await k.EkipGoreviAsync(Kim(h), i.Secimler)));
        g.MapPost("/diplomasi/ittifak", async (HedefOdaIstegi i, HttpContext h, DiplomasiKurallari d) => Cevap(await d.IttifakTeklifAsync(Kim(h), i.Hedef)));
        g.MapPost("/diplomasi/ittifak-kabul", async (KimlikIstegi i, HttpContext h, DiplomasiKurallari d) => Cevap(await d.IttifakKabulAsync(Kim(h), i.Id)));
        g.MapPost("/diplomasi/ittifak-bitir", async (KimlikIstegi i, HttpContext h, DiplomasiKurallari d) => Cevap(await d.IttifakBitirAsync(Kim(h), i.Id)));
        g.MapPost("/diplomasi/takas", async (TakasIstegi i, HttpContext h, DiplomasiKurallari d) => Cevap(await d.TakasTeklifAsync(Kim(h), i.Hedef, i.VerTur, i.VerMiktar, i.IsteTur, i.IsteMiktar)));
        g.MapPost("/diplomasi/takas-kabul", async (KimlikIstegi i, HttpContext h, DiplomasiKurallari d) => Cevap(await d.TakasKabulAsync(Kim(h), i.Id)));
        g.MapPost("/diplomasi/takas-reddet", async (KimlikIstegi i, HttpContext h, DiplomasiKurallari d) => Cevap(await d.TakasReddetAsync(Kim(h), i.Id)));
        g.MapPost("/sef/vitrin", async (VitrinIstegi i, HttpContext h, DiplomasiKurallari d) => Cevap(await d.VitrinAsync(Kim(h), i.Aciklama, i.IttifagaAcik)));
        g.MapGet("/kabile/{id:int}/durum", async (int id, HttpContext h, DiplomasiKurallari d) =>
        {
            var (s, veri) = await d.KabileDurumAsync(Kim(h), id);
            return s.Tamam ? Results.Ok(veri) : Results.Json(new { hata = s.Hata }, statusCode: s.Kod);
        });
        g.MapGet("/kabileler", async (HttpContext h, DiplomasiKurallari d, string? ara, string? cag, bool? ittifagaAcik, int? sayfa) =>
        {
            var (s, veri) = await d.KabileAraAsync(Kim(h), ara, cag, ittifagaAcik, sayfa ?? 1);
            return s.Tamam ? Results.Ok(veri) : Results.Json(new { hata = s.Hata }, statusCode: s.Kod);
        });
        g.MapPost("/diplomasi/savas", async (SavasIstegi i, HttpContext h, DiplomasiKurallari d) => Cevap(await d.SavasAsync(Kim(h), i.Hedef, i.Taktik)));
        g.MapPost("/kesif-oylama/ac", async (HttpContext h, BinaOylamaKurallari b) => Cevap(await b.AcAsync(Kim(h), "kesif")));
        g.MapPost("/kesif-oylama/oy", async (BinaIstegi i, HttpContext h, BinaOylamaKurallari b) => Cevap(await b.OyAsync(Kim(h), i.Tur, "kesif")));
        g.MapPost("/kesif-oylama/kapat", async (HttpContext h, BinaOylamaKurallari b) => Cevap(await b.KapatAsync(Kim(h), "kesif")));
        g.MapPost("/bina-oylama/ac", async (HttpContext h, BinaOylamaKurallari b) => Cevap(await b.AcAsync(Kim(h))));
        g.MapPost("/bina-oylama/oy", async (BinaIstegi i, HttpContext h, BinaOylamaKurallari b) => Cevap(await b.OyAsync(Kim(h), i.Tur)));
        g.MapPost("/bina-oylama/dogrudan", async (BinaIstegi i, HttpContext h, BinaOylamaKurallari b) => Cevap(await b.DogrudanAsync(Kim(h), i.Tur)));
        g.MapPost("/bina-oylama/kapat", async (HttpContext h, BinaOylamaKurallari b) => Cevap(await b.KapatAsync(Kim(h))));
    }
}
