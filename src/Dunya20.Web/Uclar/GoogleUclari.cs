using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Dunya20.Oyun;
using Dunya20.Veri;
using Dunya20.Web.Uclar;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dunya20.Web;

/// <summary>Google'dan yalnızca anonim hesap kimliğini (sub) alır. Test için değiştirilebilir.</summary>
public interface IGoogleOAuth
{
    Task<string?> KimlikAlAsync(string code, string verifier, string redirectUri);
}

public sealed class GoogleOAuth(IHttpClientFactory istemciler, IConfiguration c, TimeProvider saat) : IGoogleOAuth
{
    static byte[]? Coz(string s) { try { s = s.Replace('-', '+').Replace('_', '/'); return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '=')); } catch { return null; } }

    public async Task<string?> KimlikAlAsync(string code, string verifier, string redirectUri)
    {
        var http = istemciler.CreateClient(); http.Timeout = TimeSpan.FromSeconds(10);
        using var yanit = await http.PostAsync("https://oauth2.googleapis.com/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["code"] = code, ["client_id"] = c["Google:ClientId"]!, ["client_secret"] = c["Google:ClientSecret"]!,
            ["redirect_uri"] = redirectUri, ["grant_type"] = "authorization_code", ["code_verifier"] = verifier,
        }));
        if (!yanit.IsSuccessStatusCode) return null;
        using var j = JsonDocument.Parse(await yanit.Content.ReadAsStringAsync());
        if (!j.RootElement.TryGetProperty("id_token", out var idt) || idt.GetString()?.Split('.') is not { Length: 3 } p || Coz(p[1]) is not { } yuk) return null;
        // jeton doğrudan Google'ın jeton uç noktasından TLS ile geldi (Google belgelerine göre imza doğrulaması şart değil); yine de alanları denetliyoruz
        using var d = JsonDocument.Parse(yuk); var r = d.RootElement;
        var iss = r.TryGetProperty("iss", out var i) ? i.GetString() : null;
        if (iss is not ("https://accounts.google.com" or "accounts.google.com")) return null;
        if (!r.TryGetProperty("aud", out var aud) || aud.GetString() != c["Google:ClientId"]) return null;
        if (!r.TryGetProperty("exp", out var exp) || exp.GetInt64() < saat.GetUtcNow().ToUnixTimeSeconds()) return null;
        return r.TryGetProperty("sub", out var sub) ? sub.GetString() : null;
    }
}

public record GoogleKayitIstegi(string? Kullanici, bool Yas, string? Tercih = null);

public static class GoogleUclari
{
    const string DurumCerezi = "dunya20.google", BekleyenCerezi = "dunya20.google-bekleyen";
    static string B64(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    static void CerezKoy(HttpContext h, string ad, string deger, TimeSpan omur) =>
        h.Response.Cookies.Append(ad, deger, new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax, Secure = h.Request.IsHttps, MaxAge = omur, Path = "/" });

    public static void Ekle(WebApplication app)
    {
        var etkin = () => !string.IsNullOrEmpty(app.Configuration["Google:ClientId"]) && !string.IsNullOrEmpty(app.Configuration["Google:ClientSecret"]);
        string Yonlendirme(HttpContext h) => app.Configuration["Google:YonlendirmeAdresi"] ?? $"{h.Request.Scheme}://{h.Request.Host}/api/google/donus";
        var g = app.MapGroup("/api/google");

        g.MapGet("/ayar", () => Results.Ok(new { etkin = etkin() }));

        g.MapGet("/baslat", (HttpContext h, IDataProtectionProvider dp, TimeProvider saat) =>
        {
            if (!etkin()) return Results.Json(new { hata = "Google ile giriş henüz ayarlanmadı." }, statusCode: 503);
            var state = B64(RandomNumberGenerator.GetBytes(24)); var verifier = B64(RandomNumberGenerator.GetBytes(32));
            var challenge = B64(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
            var bitis = saat.GetUtcNow().AddMinutes(10).ToUnixTimeSeconds();
            CerezKoy(h, DurumCerezi, dp.CreateProtector("google-durum").Protect($"{state}|{verifier}|{bitis}"), TimeSpan.FromMinutes(10));
            var q = new Dictionary<string, string>
            {
                ["client_id"] = app.Configuration["Google:ClientId"]!, ["redirect_uri"] = Yonlendirme(h), ["response_type"] = "code", ["scope"] = "openid",
                ["state"] = state, ["code_challenge"] = challenge, ["code_challenge_method"] = "S256", ["prompt"] = "select_account",
            };
            return Results.Redirect("https://accounts.google.com/o/oauth2/v2/auth?" + string.Join("&", q.Select(x => $"{x.Key}={Uri.EscapeDataString(x.Value)}")));
        }).RequireRateLimiting("kimlik");

        g.MapGet("/donus", async (HttpContext h, string? code, string? state, string? error, IDataProtectionProvider dp, IGoogleOAuth google,
            UserManager<Kullanici> um, SignInManager<Kullanici> sm, YoneticiKurallari yk, TimeProvider saat) =>
        {
            if (!etkin()) return Results.Json(new { hata = "Google ile giriş henüz ayarlanmadı." }, statusCode: 503);
            string[]? d = null;
            try { d = dp.CreateProtector("google-durum").Unprotect(h.Request.Cookies[DurumCerezi] ?? "").Split('|'); } catch { }
            h.Response.Cookies.Delete(DurumCerezi);
            if (d is not { Length: 3 } || long.Parse(d[2]) < saat.GetUtcNow().ToUnixTimeSeconds() || state is null
                || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(d[0]), Encoding.UTF8.GetBytes(state)))
                return Results.Json(new { hata = "Giriş oturumu geçersiz ya da süresi dolmuş; yeniden dene." }, statusCode: 400);
            if (!string.IsNullOrEmpty(error)) return Results.Redirect("/");                  // kullanıcı Google ekranında vazgeçti
            if (string.IsNullOrEmpty(code)) return Results.Json(new { hata = "Google kodu eksik." }, statusCode: 400);
            var sub = await google.KimlikAlAsync(code, d[1], Yonlendirme(h));
            if (string.IsNullOrEmpty(sub)) return Results.Json(new { hata = "Google girişi doğrulanamadı." }, statusCode: 400);
            var k = await um.Users.FirstOrDefaultAsync(u => u.GoogleKimligi == sub);
            if (k is not null)
            {
                if (yk.AktifEngel(k)) return Results.Json(new { hata = $"Hesabın engellendi: {k.EngelSebebi}." }, statusCode: 403);
                await sm.SignInAsync(k, isPersistent: true);
                return Results.Redirect("/");
            }
            CerezKoy(h, BekleyenCerezi, dp.CreateProtector("google-bekleyen").Protect($"{sub}|{saat.GetUtcNow().AddMinutes(15).ToUnixTimeSeconds()}"), TimeSpan.FromMinutes(15));
            return Results.Redirect("/?google=kayit");                                         // yeni kullanıcı: kullanıcı adı seçecek
        }).RequireRateLimiting("kimlik");

        g.MapPost("/kayit", async (GoogleKayitIstegi i, HttpContext h, IDataProtectionProvider dp, UserManager<Kullanici> um, SignInManager<Kullanici> sm, DunyaDb db, YoneticiListesi yl, TimeProvider saat) =>
        {
            string[]? d = null;
            try { d = dp.CreateProtector("google-bekleyen").Unprotect(h.Request.Cookies[BekleyenCerezi] ?? "").Split('|'); } catch { }
            if (d is not { Length: 2 } || long.Parse(d[1]) < saat.GetUtcNow().ToUnixTimeSeconds()) return Results.Json(new { hata = "Google girişi zaman aşımına uğradı; yeniden dene." }, statusCode: 400);
            var sub = d[0];
            var ad = KimlikKurallari.Ad(i.Kullanici);
            if (ad is null) return Results.BadRequest(new { hata = "Kullanıcı adı 3–20 karakter olmalı: harf (Türkçe harfsiz), rakam, nokta, alt çizgi." });
            if (KimlikKurallari.Ayrilmis.Contains(ad) || yl.Adlar.Contains(ad)) return Results.BadRequest(new { hata = "Bu ad ayrılmıştır." });
            if (!i.Yas) return Results.BadRequest(new { hata = "13 yaşından büyük olduğunu onaylamalısın." });
            if (i.Tercih is not null && !Meslekler.Gecerli(i.Tercih)) return Results.BadRequest(new { hata = "Geçersiz meslek tercihi." });
            var var_ = await um.Users.FirstOrDefaultAsync(u => u.GoogleKimligi == sub);
            if (var_ is null)
            {
                var_ = new Kullanici { UserName = ad, YasOnay = true, GoogleKimligi = sub };
                var s = await um.CreateAsync(var_);
                if (!s.Succeeded) return s.Errors.Any(e => e.Code.StartsWith("DuplicateUserName")) ? Results.Conflict(new { hata = "Bu kullanıcı adı alınmış." }) : Results.BadRequest(new { hata = s.Errors.First().Description });
                db.Oyuncular.Add(new Oyuncu { Id = var_.Id, Tercih = i.Tercih });
                await db.SaveChangesAsync();
            }
            h.Response.Cookies.Delete(BekleyenCerezi);
            await sm.SignInAsync(var_, isPersistent: true);
            return Results.Ok();
        }).RequireRateLimiting("kimlik");
    }
}
