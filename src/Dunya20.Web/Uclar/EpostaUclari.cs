using System.Text.RegularExpressions;
using Dunya20.Veri;
using Microsoft.AspNetCore.Identity;

namespace Dunya20.Web.Uclar;

public record DogrulaIstegi(string? Id, string? Jeton);
public record SifreEpostaIstegi(string? Eposta);
public record EpostaDegistirIstegi(string? Sifre, string? YeniEposta);
public record SifreEpostaSifirlaIstegi(string? Id, string? Jeton, string? YeniSifre);

public static partial class EpostaUclari
{
    [GeneratedRegex(@"^[^@\s]{1,64}@[^@\s]+\.[^@\s]{2,}$")] private static partial Regex Desen();

    /// <summary>Biçimi geçerliyse küçük harfe çevrilmiş adresi döndürür.</summary>
    public static string? Gecerli(string? ham)
    {
        var e = (ham ?? "").Trim().ToLowerInvariant();
        return e.Length is >= 5 and <= 120 && Desen().IsMatch(e) ? e : null;
    }

    static string Adres(HttpContext h, IConfiguration c) => (c["SiteAdresi"] ?? $"{h.Request.Scheme}://{h.Request.Host}").TrimEnd('/');

    public static async Task DogrulamaYollaAsync(Kullanici k, HttpContext h, IConfiguration c, UserManager<Kullanici> um, IEpostaGondericisi posta, ILogger log)
    {
        try
        {
            var jeton = await um.GenerateEmailConfirmationTokenAsync(k);
            var link = $"{Adres(h, c)}/?eposta=dogrula&id={k.Id}&jeton={Uri.EscapeDataString(jeton)}";
            await posta.GonderAsync(k.Email!, "DÜNYA 2.0: e-posta adresini doğrula",
                $"Merhaba @{k.UserName},\n\nDÜNYA 2.0 hesabının e-posta adresini doğrulamak için bu bağlantıya tıkla:\n{link}\n\nBu e-posta adresini sen kullanmadıysan bu iletiyi görmezden gelebilirsin.");
        }
        catch (Exception e) { log.LogWarning(e, "Doğrulama e-postası gönderilemedi."); }       // e-posta sorunu kaydı engellemesin
    }

    public static void Ekle(WebApplication app)
    {
        var g = app.MapGroup("/api");

        g.MapPost("/eposta/dogrula", async (DogrulaIstegi i, UserManager<Kullanici> um) =>
        {
            var k = Guid.TryParse(i.Id, out _) ? await um.FindByIdAsync(i.Id!) : null;
            var r = k is null || string.IsNullOrEmpty(i.Jeton) ? null : await um.ConfirmEmailAsync(k, i.Jeton);
            return r is { Succeeded: true } ? Results.Ok() : Results.BadRequest(new { hata = "Doğrulama bağlantısı geçersiz ya da süresi dolmuş." });
        }).RequireRateLimiting("kimlik");

        g.MapPost("/eposta/tekrar-gonder", async (HttpContext h, UserManager<Kullanici> um, IConfiguration c, IEpostaGondericisi posta, ILoggerFactory lf) =>
        {
            var k = await um.GetUserAsync(h.User);
            if (k?.Email is null) return Results.BadRequest(new { hata = "Hesabında e-posta adresi yok." });
            if (k.EmailConfirmed) return Results.Conflict(new { hata = "E-posta adresin zaten doğrulanmış." });
            await DogrulamaYollaAsync(k, h, c, um, posta, lf.CreateLogger("Eposta"));
            return Results.Ok();
        }).RequireAuthorization().RequireRateLimiting("kimlik");

        g.MapPost("/eposta/degistir", async (EpostaDegistirIstegi i, HttpContext h, UserManager<Kullanici> um, SignInManager<Kullanici> sm, IConfiguration c, IEpostaGondericisi posta, ILoggerFactory lf) =>
        {
            var k = await um.GetUserAsync(h.User);
            if (k is null) return Results.Unauthorized();
            if ((i.Sifre ?? "").Length > 128 || !await um.CheckPasswordAsync(k, i.Sifre ?? "")) { await um.AccessFailedAsync(k); return Results.Json(new { hata = "Şifre yanlış." }, statusCode: 403); }
            var yeni = Gecerli(i.YeniEposta);
            if (yeni is null) return Results.BadRequest(new { hata = "Geçerli bir e-posta adresi yaz." });
            if (await um.FindByEmailAsync(yeni) is { } var_ && var_.Id != k.Id) return Results.Conflict(new { hata = "Bu e-posta adresiyle zaten bir hesap var." });
            var r = await um.SetEmailAsync(k, yeni);                                        // doğrulanmamış olur; güvenlik damgası değişir
            if (!r.Succeeded) return Results.BadRequest(new { hata = r.Errors.First().Description });
            await sm.SignInWithClaimsAsync(k, isPersistent: true, [new System.Security.Claims.Claim("oturum", k.OturumId.ToString())]);   // oturum düşmesin (güvenlik damgası değişti, çerez yenilenir)
            await DogrulamaYollaAsync(k, h, c, um, posta, lf.CreateLogger("Eposta"));
            return Results.Ok();
        }).RequireAuthorization().RequireRateLimiting("kimlik");

        // adresin kayıtlı olup olmadığını belli etmemek için her zaman aynı cevap
        g.MapPost("/sifre-eposta-iste", async (SifreEpostaIstegi i, HttpContext h, UserManager<Kullanici> um, IConfiguration c, IEpostaGondericisi posta, ILoggerFactory lf) =>
        {
            if (Gecerli(i.Eposta) is { } e && await um.FindByEmailAsync(e) is { EmailConfirmed: true } k)
            {
                try
                {
                    var jeton = await um.GeneratePasswordResetTokenAsync(k);
                    var link = $"{Adres(h, c)}/?sifirla=eposta&id={k.Id}&jeton={Uri.EscapeDataString(jeton)}";
                    await posta.GonderAsync(k.Email!, "DÜNYA 2.0: şifre sıfırlama",
                        $"Merhaba @{k.UserName},\n\nŞifreni sıfırlamak için bu bağlantıya tıkla:\n{link}\n\nBağlantı bir kez kullanılabilir ve kısa süre geçerlidir. Bu isteği sen yapmadıysan bu iletiyi görmezden gel; şifren değişmez.");
                }
                catch (Exception ex) { lf.CreateLogger("Eposta").LogWarning(ex, "Şifre sıfırlama e-postası gönderilemedi."); }
            }
            return Results.Ok(new { mesaj = "Bu adres bir hesaba bağlı ve doğrulanmışsa şifre sıfırlama bağlantısı gönderildi." });
        }).RequireRateLimiting("kimlik");

        g.MapPost("/sifre-eposta-sifirla", async (SifreEpostaSifirlaIstegi i, UserManager<Kullanici> um) =>
        {
            if ((i.YeniSifre ?? "").Length is < 10 or > 128) return Results.BadRequest(new { hata = "Şifre 10 ile 128 karakter arasında olmalı." });
            var k = Guid.TryParse(i.Id, out _) ? await um.FindByIdAsync(i.Id!) : null;
            var r = k is null || string.IsNullOrEmpty(i.Jeton) ? null : await um.ResetPasswordAsync(k, i.Jeton, i.YeniSifre!);
            if (r is not { Succeeded: true }) return Results.BadRequest(new { hata = "Sıfırlama bağlantısı geçersiz ya da süresi dolmuş." });
            await um.ResetAccessFailedCountAsync(k!); await um.SetLockoutEndDateAsync(k!, null);
            return Results.Ok();
        }).RequireRateLimiting("kimlik");
    }
}
