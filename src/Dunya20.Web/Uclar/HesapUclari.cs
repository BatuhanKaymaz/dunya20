using Dunya20.Oyun;
using Dunya20.Veri;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dunya20.Web.Uclar;

public record KayitIstegi(string? Kullanici, string? Sifre, bool Yas, string? Tercih = null);
public record GirisIstegi(string? Kullanici, string? Sifre);
public record SifreIstegi(string? EskiSifre, string? YeniSifre);
public record SifirlaIstegi(string? Kullanici, string? KurtarmaKodu, string? YeniSifre);

public static class HesapUclari
{
    public static void Ekle(WebApplication app)
    {
        var g = app.MapGroup("/api");
        g.MapPost("/kayit", Kayit).RequireRateLimiting("kayit");
        g.MapPost("/giris", Giris).RequireRateLimiting("kimlik");
        g.MapPost("/cikis", Cikis);
        g.MapPost("/sifre", SifreDegistir).RequireAuthorization().RequireRateLimiting("kimlik");
        g.MapPost("/sifre-sifirla", Sifirla).RequireRateLimiting("kimlik");
        g.MapGet("/ben", Ben).RequireAuthorization();
    }

    static async Task<IResult> Kayit(KayitIstegi i, UserManager<Kullanici> um, DunyaDb db, YoneticiListesi yl)
    {
        var ad = KimlikKurallari.Ad(i.Kullanici);
        if (ad is null) return Results.BadRequest(new { hata = "Kullanıcı adı 3–20 karakter olmalı: harf (Türkçe harfsiz), rakam, nokta, alt çizgi." });
        if (KimlikKurallari.Ayrilmis.Contains(ad) || yl.Adlar.Contains(ad)) return Results.BadRequest(new { hata = "Bu ad ayrılmıştır." });
        if ((i.Sifre ?? "").Length is < 10 or > 128) return Results.BadRequest(new { hata = "Şifre 10 ile 128 karakter arasında olmalı." });
        if (i.Tercih is not null && !Meslekler.Gecerli(i.Tercih)) return Results.BadRequest(new { hata = "Geçersiz meslek tercihi." });
        if (!i.Yas) return Results.BadRequest(new { hata = "13 yaşından büyük olduğunu onaylamalısın." });

        var kod = KimlikKurallari.YeniKurtarmaKodu();
        var k = new Kullanici { UserName = ad, YasOnay = true };
        k.KurtarmaOzeti = um.PasswordHasher.HashPassword(k, KimlikKurallari.KodOzetiGirdisi(kod));
        var sonuc = await um.CreateAsync(k, i.Sifre!);
        if (!sonuc.Succeeded)
            return sonuc.Errors.Any(e => e.Code.StartsWith("DuplicateUserName"))
                ? Results.Conflict(new { hata = "Bu kullanıcı adı alınmış." })
                : Results.BadRequest(new { hata = sonuc.Errors.First().Description });
        db.Oyuncular.Add(new Oyuncu { Id = k.Id, Tercih = i.Tercih });
        await db.SaveChangesAsync();
        return Results.Ok(new { kurtarmaKodu = kod });
    }

    static async Task<IResult> Giris(GirisIstegi i, UserManager<Kullanici> um, SignInManager<Kullanici> sm, YoneticiKurallari yk)
    {
        var ad = KimlikKurallari.Ad(i.Kullanici);
        var k = ad is null || (i.Sifre ?? "").Length > 128 ? null : await um.FindByNameAsync(ad);
        if (k is null) return Results.Json(new { hata = "Kullanıcı adı ya da şifre yanlış." }, statusCode: 401);
        var r = await sm.CheckPasswordSignInAsync(k, i.Sifre ?? "", lockoutOnFailure: true);
        if (r.IsLockedOut) return Results.Json(new { hata = "Çok fazla hatalı deneme. 15 dakika sonra yeniden dene." }, statusCode: 423);
        if (!r.Succeeded) return Results.Json(new { hata = "Kullanıcı adı ya da şifre yanlış." }, statusCode: 401);
        if (yk.AktifEngel(k))                                                       // şifre doğru: engel bilgisi yalnızca hesabın sahibine söylenir
            return Results.Json(new { hata = $"Hesabın engellendi: {k.EngelSebebi}." + (k.EngelBitis is { } b ? $" Engel {b:dd.MM.yyyy HH:mm} (UTC) tarihinde kalkar." : " Engel süresiz.") }, statusCode: 403);
        await sm.SignInAsync(k, isPersistent: true);
        return Results.Ok();
    }

    static async Task<IResult> Cikis(SignInManager<Kullanici> sm) { await sm.SignOutAsync(); return Results.Ok(); }

    static async Task<IResult> SifreDegistir(SifreIstegi i, HttpContext http, UserManager<Kullanici> um)
    {
        if ((i.YeniSifre ?? "").Length is < 10 or > 128 || (i.EskiSifre ?? "").Length > 128) return Results.BadRequest(new { hata = "Şifre 10 ile 128 karakter arasında olmalı." });
        var k = await um.GetUserAsync(http.User);
        var r = k is null ? null : await um.ChangePasswordAsync(k, i.EskiSifre ?? "", i.YeniSifre!);
        return r is { Succeeded: true } ? Results.Ok() : Results.BadRequest(new { hata = "Eski şifre yanlış." });
    }

    static async Task<IResult> Sifirla(SifirlaIstegi i, UserManager<Kullanici> um)
    {
        var ad = KimlikKurallari.Ad(i.Kullanici);
        var k = ad is null ? null : await um.FindByNameAsync(ad);
        var girdi = KimlikKurallari.KodOzetiGirdisi(i.KurtarmaKodu);
        var dogru = k?.KurtarmaOzeti is not null
            && um.PasswordHasher.VerifyHashedPassword(k, k.KurtarmaOzeti, girdi) != PasswordVerificationResult.Failed;
        if (!dogru) return Results.Json(new { hata = "Kullanıcı adı ya da kurtarma kodu yanlış." }, statusCode: 401);
        if ((i.YeniSifre ?? "").Length is < 10 or > 128) return Results.BadRequest(new { hata = "Şifre 10 ile 128 karakter arasında olmalı." });

        var jeton = await um.GeneratePasswordResetTokenAsync(k!);
        var r = await um.ResetPasswordAsync(k!, jeton, i.YeniSifre!);
        if (!r.Succeeded) return Results.BadRequest(new { hata = r.Errors.First().Description });
        var yeni = KimlikKurallari.YeniKurtarmaKodu();                       // eski kod bir daha kullanılamaz
        k!.KurtarmaOzeti = um.PasswordHasher.HashPassword(k, KimlikKurallari.KodOzetiGirdisi(yeni));
        await um.UpdateAsync(k);
        await um.ResetAccessFailedCountAsync(k);
        await um.SetLockoutEndDateAsync(k, null);
        await um.UpdateSecurityStampAsync(k);                                // açık oturumlar düşer
        return Results.Ok(new { kurtarmaKodu = yeni });
    }

    static async Task<IResult> Ben(HttpContext http, UserManager<Kullanici> um, DunyaDb db, YoneticiListesi yl)
    {
        var id = Guid.Parse(um.GetUserId(http.User)!);
        var o = await db.Oyuncular.Where(x => x.Id == id).Select(x => new { x.OdaId, x.Meslek, x.Durum, x.Tercih }).SingleAsync();
        return Results.Ok(new { kullanici = http.User.Identity!.Name, odaId = o.OdaId, o.Meslek, o.Durum, o.Tercih, yonetici = yl.Mi(http.User.Identity.Name) });
    }
}
