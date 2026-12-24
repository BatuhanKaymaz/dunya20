using Dunya20.Oyun;
using Microsoft.EntityFrameworkCore;
using Dunya20.Veri;
using Microsoft.AspNetCore.Identity;

namespace Dunya20.Web.Uclar;

public record OdaKurIstegi(string? Ad);
public record KodIstegi(string? Kod);
public record HedefIstegi(string? Hedef);
public record MeslekIstegi(string? Hedef, string? Meslek);
public record MeslegimIstegi(string? Meslek);
public record BelgeIstegi(string? Tur);
public record SusturIstegi(string? Hedef, bool Sustur);
public record MesajSilIstegi(long Id);

public static class OdaUclari
{
    static IResult Cevap(Sonuc s) => s.Tamam ? Results.Ok() : Results.Json(new { hata = s.Hata }, statusCode: s.Kod);

    public static void Ekle(WebApplication app)
    {
        var g = app.MapGroup("/api").RequireAuthorization().RequireRateLimiting("api");
        Guid Kim(HttpContext h) => Guid.Parse(h.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);

        // yönetici hesabı oyuna katılamaz: yalnızca site yönetimi içindir
        var yoneticiOyuna = Results.Json(new { hata = "Yönetici hesabı oyuna katılamaz; yalnızca site yönetimi içindir." }, statusCode: 403);
        g.MapPost("/oda", async (OdaKurIstegi i, HttpContext h, OdaKurallari o, YoneticiListesi yl) => yl.Mi(h.User.Identity?.Name) ? yoneticiOyuna : Cevap(await o.KurAsync(Kim(h), i.Ad)));
        g.MapPost("/oda/meslek-evrim", async (MeslegimIstegi i, HttpContext h, OdaKurallari o) => Cevap(await o.MeslekEvrimiAsync(Kim(h), i.Meslek)));
        g.MapPost("/oda/meslek", async (MeslegimIstegi i, HttpContext h, OdaKurallari o) => Cevap(await o.MesleginiSecAsync(Kim(h), i.Meslek)));
        g.MapPost("/oda/katil", async (KodIstegi i, HttpContext h, OdaKurallari o, YoneticiListesi yl) => yl.Mi(h.User.Identity?.Name) ? yoneticiOyuna : Cevap(await o.KatilAsync(Kim(h), i.Kod)));
        g.MapPost("/oda/ayril", async (HttpContext h, OdaKurallari o, SohbetBaglantilari t, ISesYonetimi ses, DunyaDb db) =>
        {
            var kim = Kim(h);
            var odaId = await db.Oyuncular.Where(x => x.Id == kim).Select(x => x.OdaId).SingleAsync();
            var s = await o.AyrilAsync(kim);
            if (s.Tamam) { await t.KoparAsync(kim); if (odaId is { } id) await ses.CikarAsync(id, kim); }
            return Cevap(s);
        });
        g.MapGet("/oda/eski", async (HttpContext h, OdaKurallari o) =>
            await o.EskiOdaAsync(Kim(h)) is { } e ? Results.Ok(e) : Results.Json(new { hata = "Eski oda yok." }, statusCode: 404));
        g.MapPost("/oda/geri", async (HttpContext h, OdaKurallari o, YoneticiListesi yl) => yl.Mi(h.User.Identity?.Name) ? yoneticiOyuna : Cevap(await o.GeriDonAsync(Kim(h))));
        g.MapGet("/mesajlar/genel", async (HttpContext h, SohbetKurallari k) =>
            await k.SonGenelMesajlarAsync(Kim(h)) is { } l ? Results.Ok(l) : Results.Json(new { hata = "Bir odada değilsin." }, statusCode: 404));
        g.MapGet("/mesajlar", async (HttpContext h, SohbetKurallari k) =>
            await k.SonMesajlarAsync(Kim(h)) is { } l ? Results.Ok(l) : Results.Json(new { hata = "Bir odada değilsin." }, statusCode: 404));
        g.MapGet("/oda", async (HttpContext h, OdaKurallari o) =>
            await o.DurumAsync(Kim(h)) is { } d ? Results.Ok(d) : Results.Json(new { hata = "Bir odada değilsin." }, statusCode: 404));

        g.MapPost("/ses/jeton", async (HttpContext h, DunyaDb db, IConfiguration c) =>
        {
            if (string.IsNullOrEmpty(c["LiveKit:Url"])) return Results.Json(new { hata = "Sesli sohbet henüz ayarlanmadı." }, statusCode: 503);
            var kim = Kim(h);
            var o = await db.Oyuncular.Where(x => x.Id == kim).Select(x => new { x.OdaId, x.Susturuldu }).SingleAsync();
            if (o.OdaId is not { } odaId) return Results.Json(new { hata = "Bir odada değilsin." }, statusCode: 404);
            var ad = await db.Users.Where(u => u.Id == kim).Select(u => u.UserName!).SingleAsync();
            return Results.Ok(new { url = c["LiveKit:Url"], jeton = SesAyari.Jeton(c, odaId, kim, ad, o.Susturuldu) });
        });

        var sef = g.MapGroup("/sef");
        sef.MapPost("/belge", async (BelgeIstegi i, HttpContext h, OdaKurallari o) => Cevap(await o.BelgeKullanAsync(Kim(h), i.Tur)));
        sef.MapPost("/meslek", async (MeslekIstegi i, HttpContext h, OdaKurallari o) => Cevap(await o.MeslekVerAsync(Kim(h), i.Hedef, i.Meslek)));
        sef.MapPost("/davet", async (HttpContext h, OdaKurallari o) => Cevap(await o.DavetYenileAsync(Kim(h))));
        sef.MapPost("/sustur", async (SusturIstegi i, HttpContext h, OdaKurallari o, ISesYonetimi ses) =>
        {
            var s = await o.SusturAsync(Kim(h), i.Hedef, i.Sustur);
            if (s.Hedef is { } hedef) await ses.SusturAsync(s.OdaId!.Value, hedef, i.Sustur);
            return Cevap(s);
        });
        sef.MapPost("/cikar", async (HedefIstegi i, HttpContext h, OdaKurallari o, SohbetBaglantilari t, ISesYonetimi ses) =>
        {
            var s = await o.CikarAsync(Kim(h), i.Hedef);
            if (s.Hedef is { } hedef) { await t.KoparAsync(hedef); await ses.CikarAsync(s.OdaId!.Value, hedef); }
            return Cevap(s);
        });
        sef.MapPost("/mesaj-sil", async (MesajSilIstegi i, HttpContext h, SohbetKurallari k) => Cevap(await k.SilAsync(Kim(h), i.Id)));
        sef.MapPost("/devret", async (HedefIstegi i, HttpContext h, OdaKurallari o) => Cevap(await o.DevretAsync(Kim(h), i.Hedef)));
    }
}
