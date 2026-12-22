using Dunya20.Oyun;
using Dunya20.Veri;
using Microsoft.AspNetCore.Identity;

namespace Dunya20.Web.Uclar;

public record OdaKurIstegi(string? Ad);
public record KodIstegi(string? Kod);
public record HedefIstegi(string? Hedef);
public record MeslekIstegi(string? Hedef, string? Meslek);
public record SusturIstegi(string? Hedef, bool Sustur);

public static class OdaUclari
{
    static IResult Cevap(Sonuc s) => s.Tamam ? Results.Ok() : Results.Json(new { hata = s.Hata }, statusCode: s.Kod);

    public static void Ekle(WebApplication app)
    {
        var g = app.MapGroup("/api").RequireAuthorization();
        Guid Kim(HttpContext h) => Guid.Parse(h.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);

        g.MapPost("/oda", async (OdaKurIstegi i, HttpContext h, OdaKurallari o) => Cevap(await o.KurAsync(Kim(h), i.Ad)));
        g.MapPost("/oda/katil", async (KodIstegi i, HttpContext h, OdaKurallari o) => Cevap(await o.KatilAsync(Kim(h), i.Kod)));
        g.MapPost("/oda/ayril", async (HttpContext h, OdaKurallari o) => Cevap(await o.AyrilAsync(Kim(h))));
        g.MapGet("/oda", async (HttpContext h, OdaKurallari o) =>
            await o.DurumAsync(Kim(h)) is { } d ? Results.Ok(d) : Results.Json(new { hata = "Bir odada değilsin." }, statusCode: 404));

        var sef = g.MapGroup("/sef");
        sef.MapPost("/meslek", async (MeslekIstegi i, HttpContext h, OdaKurallari o) => Cevap(await o.MeslekVerAsync(Kim(h), i.Hedef, i.Meslek)));
        sef.MapPost("/davet", async (HttpContext h, OdaKurallari o) => Cevap(await o.DavetYenileAsync(Kim(h))));
        sef.MapPost("/sustur", async (SusturIstegi i, HttpContext h, OdaKurallari o) => Cevap(await o.SusturAsync(Kim(h), i.Hedef, i.Sustur)));
        sef.MapPost("/cikar", async (HedefIstegi i, HttpContext h, OdaKurallari o) => Cevap(await o.CikarAsync(Kim(h), i.Hedef)));
        sef.MapPost("/devret", async (HedefIstegi i, HttpContext h, OdaKurallari o) => Cevap(await o.DevretAsync(Kim(h), i.Hedef)));
    }
}
