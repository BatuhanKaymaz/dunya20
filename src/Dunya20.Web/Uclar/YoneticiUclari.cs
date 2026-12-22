using Dunya20.Oyun;
using Dunya20.Veri;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dunya20.Web.Uclar;

public record SikayetIstegi(string? Hedef, string? Neden, long? MesajId);
public record SikayetKapatIstegi(int Id, string? Karar);
public record EngelIstegi(string? Hedef, string? Sebep, int Saat);
public record DuyuruIstegi(string? Metin);

/// <summary>Ayarlardan gelen site yöneticisi kullanıcı adları (Yonetici:Adlar). Hesapları açılışta ayarlanan şifreyle oluşturulur; bu adlar kayıt olunamaz.</summary>
public sealed class YoneticiListesi(IConfiguration c)
{
    public IReadOnlySet<string> Adlar { get; } = (c.GetSection("Yonetici:Adlar").Get<string[]>() ?? []).Select(a => KimlikKurallari.Ad(a)).Where(a => a is not null).Select(a => a!).ToHashSet();
    public bool Mi(string? ad) => ad is not null && Adlar.Contains(ad.ToLowerInvariant());
}

public static class YoneticiUclari
{
    static IResult Cevap(Sonuc s) => s.Tamam ? Results.Ok() : Results.Json(new { hata = s.Hata }, statusCode: s.Kod);

    public static void Ekle(WebApplication app)
    {
        Guid Kim(HttpContext h) => Guid.Parse(h.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);

        app.MapGet("/api/duyuru", async (YoneticiKurallari y) => Results.Ok(new { metin = await y.DuyuruAsync() }));
        app.MapPost("/api/sikayet", async (SikayetIstegi i, HttpContext h, YoneticiKurallari y) => Cevap(await y.SikayetEtAsync(Kim(h), i.Hedef, i.Neden, i.MesajId))).RequireAuthorization().RequireRateLimiting("api");

        var g = app.MapGroup("/api/yonetici").RequireAuthorization("Yonetici").RequireRateLimiting("api");
        g.MapGet("/sikayetler", async (YoneticiKurallari y) => Results.Ok(await y.SikayetleriAsync()));
        g.MapPost("/sikayet-kapat", async (SikayetKapatIstegi i, YoneticiKurallari y) => Cevap(await y.SikayetKapatAsync(i.Id, i.Karar)));
        g.MapGet("/engelliler", async (YoneticiKurallari y) => Results.Ok(await y.EngellileriAsync()));
        g.MapPost("/engelle", async (EngelIstegi i, YoneticiKurallari y, YoneticiListesi yl, UserManager<Kullanici> um, SohbetBaglantilari t, ISesYonetimi ses, DunyaDb db) =>
        {
            var k = await um.FindByNameAsync(KimlikKurallari.Ad(i.Hedef) ?? "-");
            int? odaId = k is null ? null : await db.Oyuncular.Where(x => x.Id == k.Id).Select(x => x.OdaId).SingleOrDefaultAsync();
            var s = await y.EngelleAsync(i.Hedef, i.Sebep, i.Saat, yl.Adlar);
            if (s.Tamam && k is not null)
            {
                await um.UpdateSecurityStampAsync(k);                          // açık oturumlar düşer
                await t.KoparAsync(k.Id); if (odaId is { } o) await ses.CikarAsync(o, k.Id);
            }
            return Cevap(s);
        });
        g.MapPost("/engel-kaldir", async (EngelIstegi i, YoneticiKurallari y) => Cevap(await y.EngelKaldirAsync(i.Hedef)));
        g.MapPost("/duyuru", async (DuyuruIstegi i, YoneticiKurallari y) => Cevap(await y.DuyuruKoyAsync(i.Metin)));
    }
}
