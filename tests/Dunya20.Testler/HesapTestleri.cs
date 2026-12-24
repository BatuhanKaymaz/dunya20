using System.Net;
using Xunit;

namespace Dunya20.Testler;

[Collection("uygulama")]
public class HesapTestleri(Uygulama uyg)
{
    [Fact]
    public async Task Ayni_hesaba_ikinci_giris_oncekini_dusurur_tek_oturum()
    {
        var (c1, ad, _) = await Yardim.Uye(uyg);
        Assert.Equal(HttpStatusCode.OK, (await c1.GetAsync("/api/ben")).StatusCode);
        var c2 = uyg.Istemci();
        Assert.Equal(HttpStatusCode.OK, (await c2.Gonder("/api/giris", new { kullanici = ad, sifre = Yardim.Sifre })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c1.GetAsync("/api/ben")).StatusCode);   // ilk oturum düştü
        Assert.Equal(HttpStatusCode.OK, (await c2.GetAsync("/api/ben")).StatusCode);            // yeni oturum çalışır
    }

    [Fact]
    public async Task Kayit_sonra_giris_sonra_ben()
    {
        var (c, ad, kod) = await Yardim.Uye(uyg);
        Assert.Matches(@"^[A-Z0-9]{4}(-[A-Z0-9]{4}){3}$", kod);
        var ben = await c.GetAsync("/api/ben");
        Assert.Equal(HttpStatusCode.OK, ben.StatusCode);
        Assert.Equal(ad, (await ben.Json()).GetProperty("kullanici").GetString());
    }

    [Fact]
    public async Task Girmeyen_kisi_ben_goremez() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await uyg.Istemci().GetAsync("/api/ben")).StatusCode);

    [Fact]
    public async Task Ayni_ad_buyuk_harfle_de_reddedilir()
    {
        var (_, ad, _) = await Yardim.Uye(uyg);
        var r = await uyg.Istemci().Gonder("/api/kayit", new { kullanici = ad.ToUpperInvariant(), eposta = "baska" + ad + "@deneme.test", sifre = Yardim.Sifre, yas = true });
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
    }

    [Theory]
    [InlineData("ab", "deneme-sifresi-1", true)]
    [InlineData("ayşe", "deneme-sifresi-1", true)]
    [InlineData("admin", "deneme-sifresi-1", true)]
    [InlineData("gecerli_ad", "kisa", true)]
    [InlineData("gecerli_ad", "deneme-sifresi-1", false)]
    public async Task Gecersiz_kayit_reddedilir(string ad, string sifre, bool yas)
    {
        var r = await uyg.Istemci().Gonder("/api/kayit", new { kullanici = ad, eposta = "gecerli@deneme.test", sifre, yas });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Bes_yanlis_giristen_sonra_hesap_kilitlenir()
    {
        var (_, ad, _) = await Yardim.Uye(uyg);
        var c = uyg.Istemci();
        for (var i = 0; i < 4; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await c.Gonder("/api/giris", new { kullanici = ad, sifre = "yanlis-sifre-123" })).StatusCode);
        // 5. hatalı deneme kilidi açar; doğru şifre bile artık kabul edilmez
        Assert.Equal(HttpStatusCode.Locked, (await c.Gonder("/api/giris", new { kullanici = ad, sifre = "yanlis-sifre-123" })).StatusCode);
        Assert.Equal(HttpStatusCode.Locked, (await c.Gonder("/api/giris", new { kullanici = ad, sifre = Yardim.Sifre })).StatusCode);
    }

    [Fact]
    public async Task Kurtarma_kodu_sifirlar_ve_yalniz_bir_kez_gecerlidir()
    {
        var (_, ad, kod) = await Yardim.Uye(uyg);
        var c = uyg.Istemci();
        var r = await c.Gonder("/api/sifre-sifirla", new { kullanici = ad, kurtarmaKodu = kod, yeniSifre = "yeni-sifre-456789" });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var yeniKod = (await r.Json()).GetProperty("kurtarmaKodu").GetString();
        Assert.NotEqual(kod, yeniKod);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.Gonder("/api/giris", new { kullanici = ad, sifre = Yardim.Sifre })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/giris", new { kullanici = ad, sifre = "yeni-sifre-456789" })).StatusCode);
        var tekrar = await c.Gonder("/api/sifre-sifirla", new { kullanici = ad, kurtarmaKodu = kod, yeniSifre = "baska-sifre-1234567" });
        Assert.Equal(HttpStatusCode.Unauthorized, tekrar.StatusCode);
    }

    [Fact]
    public async Task Baska_siteden_gelen_istek_reddedilir()
    {
        var c = uyg.Istemci();
        c.DefaultRequestHeaders.Add("Origin", "https://kotu-site.example");
        Assert.Equal(HttpStatusCode.Forbidden, (await c.Gonder("/api/giris", new { kullanici = "x", sifre = "y" })).StatusCode);
    }

    [Fact]
    public async Task Cikis_oturumu_kapatir()
    {
        var (c, _, _) = await Yardim.Uye(uyg);
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/cikis")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/ben")).StatusCode);
    }

    [Fact]
    public async Task Beni_hatirla_aciksa_kalici_cerez_kapaliysa_oturum_cerezi_verilir()
    {
        var ad = Yardim.Ad();
        Assert.Equal(HttpStatusCode.OK, (await uyg.Istemci().Gonder("/api/kayit", new { kullanici = ad, eposta = ad + "@deneme.test", sifre = Yardim.Sifre, yas = true })).StatusCode);
        var kalici = await uyg.Istemci().Gonder("/api/giris", new { kullanici = ad, sifre = Yardim.Sifre });                            // varsayılan: hatırla
        Assert.Contains("expires=", string.Join(";", kalici.Headers.GetValues("Set-Cookie")), StringComparison.OrdinalIgnoreCase);
        var gecici = await uyg.Istemci().Gonder("/api/giris", new { kullanici = ad, sifre = Yardim.Sifre, hatirla = false });
        var cerez = string.Join(";", gecici.Headers.GetValues("Set-Cookie"));
        Assert.DoesNotContain("expires=", cerez, StringComparison.OrdinalIgnoreCase); Assert.DoesNotContain("max-age", cerez, StringComparison.OrdinalIgnoreCase);
    }
}
