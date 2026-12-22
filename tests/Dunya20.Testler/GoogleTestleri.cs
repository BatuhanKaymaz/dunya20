using System.Net;
using Dunya20.Web;
using Dunya20.Veri;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Dunya20.Testler;

/// <summary>Google'a gerçekten bağlanmadan: kod değişimi sahte (kod "kod-X" → Google kimliği "X").</summary>
public sealed class SahteGoogle : IGoogleOAuth
{
    public Task<string?> KimlikAlAsync(string code, string verifier, string redirectUri) =>
        Task.FromResult<string?>(code.StartsWith("kod-") && verifier.Length >= 43 ? code[4..] : null);
}

public sealed class GoogleUygulamasi : WebApplicationFactory<Program>
{
    readonly Uygulama _temel;
    public GoogleUygulamasi(Uygulama temel) { _temel = temel; }
    protected override void ConfigureWebHost(IWebHostBuilder b)
    {
        b.UseEnvironment("Testing");
        b.UseSetting("ConnectionStrings:Postgres", _temel.Services.GetRequiredService<IConfiguration>()["ConnectionStrings:Postgres"]!);
        b.UseSetting("Migrasyon", "false"); b.UseSetting("HizSiniri:KimlikDakika", "10000"); b.UseSetting("HizSiniri:ApiDakika", "100000");
        b.UseSetting("Yonetici:Adlar:0", "yonetici.test");
        b.UseSetting("Google:ClientId", "test-istemci.apps.googleusercontent.com"); b.UseSetting("Google:ClientSecret", "test-gizli");
        b.UseSetting("Google:YonlendirmeAdresi", "https://oyun.test/api/google/donus");
        b.ConfigureServices(h => { h.AddSingleton<IGoogleOAuth, SahteGoogle>(); h.AddSingleton<TimeProvider>(_temel.Saat); });
    }
}

[Collection("uygulama")]
public class GoogleTestleri(Uygulama uyg)
{
    HttpClient Istemci(GoogleUygulamasi f) => f.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true, AllowAutoRedirect = false });

    static async Task<(string state, string url)> Baslat(HttpClient c)
    {
        var r = await c.GetAsync("/api/google/baslat");
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        var url = r.Headers.Location!.ToString();
        var q = System.Web.HttpUtility.ParseQueryString(new Uri(url).Query);
        return (q["state"]!, url);
    }

    [Fact]
    public async Task Ayar_yoksa_dugme_gizli_baslatma_503()
    {
        var c = uyg.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        Assert.False((await (await c.GetAsync("/api/google/ayar")).Json()).GetProperty("etkin").GetBoolean());
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await c.GetAsync("/api/google/baslat")).StatusCode);
    }

    [Fact]
    public async Task Baslat_google_adresine_yonlendirir_yalniz_openid_ister_PKCE_ve_state_koyar()
    {
        using var f = new GoogleUygulamasi(uyg); var c = Istemci(f);
        Assert.True((await (await c.GetAsync("/api/google/ayar")).Json()).GetProperty("etkin").GetBoolean());
        var (state, url) = await Baslat(c);
        var u = new Uri(url); var q = System.Web.HttpUtility.ParseQueryString(u.Query);
        Assert.Equal("accounts.google.com", u.Host);
        Assert.Equal("test-istemci.apps.googleusercontent.com", q["client_id"]); Assert.Equal("https://oyun.test/api/google/donus", q["redirect_uri"]);
        Assert.Equal("openid", q["scope"]);                                              // e-posta, ad istenmez
        Assert.Equal("code", q["response_type"]); Assert.Equal("S256", q["code_challenge_method"]); Assert.False(string.IsNullOrEmpty(q["code_challenge"]));
        Assert.True(state.Length >= 20);
    }

    [Fact]
    public async Task Donus_yanlis_ya_da_eksik_state_ve_gecersiz_kod_reddedilir()
    {
        using var f = new GoogleUygulamasi(uyg); var c = Istemci(f);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/google/donus?code=kod-x&state=yok")).StatusCode);          // başlatılmamış (çerez yok)
        var (state, _) = await Baslat(c);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync($"/api/google/donus?code=kod-x&state={state}sahte")).StatusCode);   // state uyuşmaz
        var (state2, _) = await Baslat(c);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync($"/api/google/donus?code=gecersiz&state={state2}")).StatusCode);   // Google kodu reddetti
        var (state3, _) = await Baslat(c);
        Assert.Equal(HttpStatusCode.Redirect, (await c.GetAsync($"/api/google/donus?error=access_denied&state={state3}")).StatusCode);   // kullanıcı vazgeçti: ana sayfaya
    }

    [Fact]
    public async Task Yeni_google_kullanicisi_kullanici_adi_secer_sonra_ayni_google_hesabiyla_dogrudan_girer()
    {
        using var f = new GoogleUygulamasi(uyg); var c = Istemci(f);
        var sub = "g" + Guid.NewGuid().ToString("N")[..12]; var ad = "gk" + Guid.NewGuid().ToString("N")[..8];
        var (state, _) = await Baslat(c);
        var don = await c.GetAsync($"/api/google/donus?code=kod-{sub}&state={state}");
        Assert.Equal(HttpStatusCode.Redirect, don.StatusCode); Assert.Contains("google=kayit", don.Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/ben")).StatusCode);                                       // henüz giriş yok
        Assert.Equal(HttpStatusCode.BadRequest, (await c.Gonder("/api/google/kayit", new { kullanici = ad, yas = false })).StatusCode);   // yaş onayı şart
        Assert.Equal(HttpStatusCode.BadRequest, (await c.Gonder("/api/google/kayit", new { kullanici = "Ab", yas = true })).StatusCode);   // geçersiz ad
        Assert.Equal(HttpStatusCode.BadRequest, (await c.Gonder("/api/google/kayit", new { kullanici = "yonetici.test", yas = true })).StatusCode);   // ayrılmış ad
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/google/kayit", new { kullanici = ad, yas = true })).StatusCode);
        Assert.Equal(ad, (await (await c.GetAsync("/api/ben")).Json()).GetProperty("kullanici").GetString());
        // çıkış yapıp aynı Google hesabıyla yeniden: doğrudan girer
        var c2 = Istemci(f); var (s2, _) = await Baslat(c2);
        var d2 = await c2.GetAsync($"/api/google/donus?code=kod-{sub}&state={s2}");
        Assert.Equal(HttpStatusCode.Redirect, d2.StatusCode); Assert.DoesNotContain("google=kayit", d2.Headers.Location!.ToString());
        Assert.Equal(ad, (await (await c2.GetAsync("/api/ben")).Json()).GetProperty("kullanici").GetString());
        // şifresiz hesap şifreyle giriş yapamaz
        Assert.NotEqual(HttpStatusCode.OK, (await uyg.Istemci().Gonder("/api/giris", new { kullanici = ad, sifre = "herhangi-bir-sifre-1" })).StatusCode);
    }

    [Fact]
    public async Task Kullanici_adi_alinmissa_kayit_reddedilir_ve_bekleyen_kimlik_korunur_engelli_hesap_giremez()
    {
        using var f = new GoogleUygulamasi(uyg); var c = Istemci(f);
        var (uyeHesap, aldigi, _) = await Yardim.Uye(uyg);                                // alınmış bir ad
        var sub = "g" + Guid.NewGuid().ToString("N")[..12];
        var (st, _) = await Baslat(c); await c.GetAsync($"/api/google/donus?code=kod-{sub}&state={st}");
        Assert.Equal(HttpStatusCode.Conflict, (await c.Gonder("/api/google/kayit", new { kullanici = aldigi, yas = true })).StatusCode);
        var yeniAd = "gk" + Guid.NewGuid().ToString("N")[..8];
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/google/kayit", new { kullanici = yeniAd, yas = true })).StatusCode);   // aynı bekleyen kimlikle ikinci deneme çalışır
        // engelle → Google ile giriş reddedilir
        using (var k = uyg.Services.CreateScope())
        {
            var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
            var u = await db.Users.SingleAsync(x => x.UserName == yeniAd); u.Engelli = true; u.EngelSebebi = "Deneme"; await db.SaveChangesAsync();
        }
        var c3 = Istemci(f); var (s3, _) = await Baslat(c3);
        Assert.Equal(HttpStatusCode.Forbidden, (await c3.GetAsync($"/api/google/donus?code=kod-{sub}&state={s3}")).StatusCode);
    }

    [Fact]
    public async Task Sifresiz_google_hesabi_kullanici_adini_yazarak_silebilir()
    {
        using var f = new GoogleUygulamasi(uyg); var c = Istemci(f);
        var sub = "g" + Guid.NewGuid().ToString("N")[..12]; var ad = "gk" + Guid.NewGuid().ToString("N")[..8];
        var (st, _) = await Baslat(c); await c.GetAsync($"/api/google/donus?code=kod-{sub}&state={st}");
        await c.Gonder("/api/google/kayit", new { kullanici = ad, yas = true });
        Assert.Equal(HttpStatusCode.Forbidden, (await c.Gonder("/api/hesap-sil", new { sifre = "yanlis" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/hesap-sil", new { sifre = ad })).StatusCode);                           // onay: kendi kullanıcı adını yazar
        using var k = uyg.Services.CreateScope();
        Assert.False(await k.ServiceProvider.GetRequiredService<DunyaDb>().Users.AnyAsync(u => u.UserName == ad));
    }
}
