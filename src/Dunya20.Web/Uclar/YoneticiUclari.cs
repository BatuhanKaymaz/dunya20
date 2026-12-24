using Dunya20.Oyun;
using Dunya20.Veri;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dunya20.Web.Uclar;

public record SikayetIstegi(string? Hedef, string? Neden, long? MesajId);
public record SikayetKapatIstegi(int Id, string? Karar);
public record EngelIstegi(string? Hedef, string? Sebep, int Saat);
public record DuyuruIstegi(string? Metin);
public record BildirimGonderIstegi(string? Kime, string? Ad, string? Metin);
public record HesapSilIstegi(string? Sifre);
public record EpostaTestIstegi(string? Kime);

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

        app.MapPost("/api/hesap-sil", async (HesapSilIstegi i, HttpContext h, UserManager<Kullanici> um, SignInManager<Kullanici> sm, YoneticiKurallari y, YoneticiListesi yl, SohbetBaglantilari t, ISesYonetimi ses, DunyaDb db) =>
        {
            var k = await um.GetUserAsync(h.User);
            if (k is null) return Results.Unauthorized();
            if (yl.Mi(k.UserName)) return Results.BadRequest(new { hata = "Yönetici hesabı buradan silinemez." });
            if ((i.Sifre ?? "").Length > 128 || !await um.CheckPasswordAsync(k, i.Sifre ?? ""))
            {
                await um.AccessFailedAsync(k);                                      // yanlış şifre girişteki gibi sayılır (kilitlenme)
                return Results.Json(new { hata = "Şifre yanlış." }, statusCode: 403);
            }
            int? odaId = await db.Oyuncular.Where(x => x.Id == k.Id).Select(x => x.OdaId).SingleOrDefaultAsync();
            var s = await y.HesapSilAsync(k.Id);
            if (!s.Tamam) return Cevap(s);
            await t.KoparAsync(k.Id); if (odaId is { } o) await ses.CikarAsync(o, k.Id);
            await sm.SignOutAsync();
            var sil = await um.DeleteAsync(k);
            return sil.Succeeded ? Results.Ok() : Results.Json(new { hata = "Hesap silinemedi." }, statusCode: 500);
        }).RequireAuthorization().RequireRateLimiting("kimlik");

        var g = app.MapGroup("/api/yonetici").RequireAuthorization("Yonetici").RequireRateLimiting("api");
        // e-posta ayarı: hangi sunucu kullanılıyor (şifre gösterilmez) ve test iletisi
        g.MapGet("/eposta-durum", (IConfiguration c, IEpostaGondericisi p) => Results.Ok(new { smtp = p is SmtpEposta, sunucu = c["Eposta:Sunucu"], port = c["Eposta:Port"] ?? "587", gonderen = c["Eposta:Gonderen"], siteAdresi = c["SiteAdresi"] }));
        g.MapPost("/eposta-test", async (EpostaTestIstegi i, IEpostaGondericisi p, IConfiguration c) =>
        {
            var kime = EpostaUclari.Gecerli(i.Kime);
            if (kime is null) return Results.BadRequest(new { hata = "Geçerli bir e-posta adresi yaz." });
            if (p is not SmtpEposta) return Results.BadRequest(new { hata = "E-posta sunucusu ayarlı değil (Eposta__Sunucu). Ayar yapılana kadar e-postalar gönderilmez." });
            try { await p.GonderAsync(kime, "DÜNYA 2.0: e-posta testi", "Bu bir test iletisidir. Bunu görüyorsan DÜNYA 2.0 e-posta ayarları doğru çalışıyor."); return Results.Ok(new { gonderildi = true }); }
            catch (Exception e) { return Results.BadRequest(new { hata = "Gönderilemedi: " + (e.InnerException?.Message ?? e.Message) }); }
        });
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
        // canlı bildirim: herkese, bir kabileye ya da tek oyuncuya; zil listesine yazılır ve bağlı olanlara anında düşer
        g.MapPost("/bildirim", async (BildirimGonderIstegi i, DunyaDb db, UserManager<Kullanici> um, SohbetBaglantilari t, TimeProvider saat) =>
        {
            var metin = (i.Metin ?? "").Trim();
            if (metin.Length is < 2 or > 190) return Results.BadRequest(new { hata = "Mesaj 2 ile 190 karakter arasında olmalı." });
            List<Guid>? kimler;
            switch (i.Kime)
            {
                case "herkes": kimler = null; break;
                case "oyuncu":
                    if (await um.FindByNameAsync(KimlikKurallari.Ad(i.Ad) ?? "-") is not { } k) return Results.NotFound(new { hata = "Böyle bir oyuncu yok." });
                    kimler = [k.Id]; break;
                case "kabile":
                    var ad = (i.Ad ?? "").Trim();
                    var oda = await db.Odalar.Where(o => EF.Functions.ILike(o.Ad, ad)).Select(o => (int?)o.Id).FirstOrDefaultAsync();
                    if (oda is null) return Results.NotFound(new { hata = "Böyle bir kabile yok." });
                    kimler = await db.Oyuncular.Where(x => x.OdaId == oda).Select(x => x.Id).ToListAsync(); break;
                default: return Results.BadRequest(new { hata = "Geçersiz hedef (herkes, kabile ya da oyuncu)." });
            }
            var hedefler = kimler ?? await db.Oyuncular.Select(x => x.Id).ToListAsync();
            var simdi = saat.GetUtcNow();
            foreach (var id in hedefler) Bildirimler.Ekle(db, id, "yonetici", "📣 " + metin, simdi);
            await db.SaveChangesAsync();
            await t.CanliAsync(kimler, "📣 " + metin);
            return Results.Ok(new { gonderilen = hedefler.Count });
        });
        g.MapPost("/duyuru", async (DuyuruIstegi i, YoneticiKurallari y) => Cevap(await y.DuyuruKoyAsync(i.Metin)));
    }
}
