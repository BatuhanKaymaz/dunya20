using System.Net;
using System.Text.RegularExpressions;
using Xunit;

namespace Dunya20.Testler;

[Collection("uygulama")]
public class EpostaTestleri(Uygulama uyg)
{
    static string Yeni(string on) => on + Guid.NewGuid().ToString("N")[..8];
    static (string id, string jeton) Link(string govde)
    {
        var id = Regex.Match(govde, @"[?&]id=([0-9a-fA-F-]{36})").Groups[1].Value;
        var jeton = Uri.UnescapeDataString(Regex.Match(govde, @"[?&]jeton=([^&\s]+)").Groups[1].Value);
        return (id, jeton);
    }
    async Task<(HttpClient c, string ad, string eposta)> Kayitli()
    {
        var ad = Yeni("ep"); var eposta = ad + "@deneme.test"; var c = uyg.Istemci();
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/kayit", new { kullanici = ad, eposta, sifre = Yardim.Sifre, yas = true })).StatusCode);
        (await c.Gonder("/api/giris", new { kullanici = ad, sifre = Yardim.Sifre })).EnsureSuccessStatusCode();
        return (c, ad, eposta);
    }

    [Fact]
    public async Task Kayitta_eposta_zorunlu_gecerli_ve_tekil_olmali()
    {
        var c = uyg.Istemci(); var ad = Yeni("ep");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.Gonder("/api/kayit", new { kullanici = ad, sifre = Yardim.Sifre, yas = true })).StatusCode);                          // e-posta yok
        Assert.Equal(HttpStatusCode.BadRequest, (await c.Gonder("/api/kayit", new { kullanici = ad, eposta = "bozuk-adres", sifre = Yardim.Sifre, yas = true })).StatusCode);   // biçim bozuk
        Assert.Equal(HttpStatusCode.BadRequest, (await c.Gonder("/api/kayit", new { kullanici = ad, eposta = new string('a', 200) + "@x.com", sifre = Yardim.Sifre, yas = true })).StatusCode);
        var eposta = ad + "@deneme.test";
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/kayit", new { kullanici = ad, eposta, sifre = Yardim.Sifre, yas = true })).StatusCode);
        var tekrar = await c.Gonder("/api/kayit", new { kullanici = Yeni("ep"), eposta = eposta.ToUpperInvariant(), sifre = Yardim.Sifre, yas = true });   // büyük/küçük harf fark etmez
        Assert.Equal(HttpStatusCode.Conflict, tekrar.StatusCode); Assert.Contains("e-posta", (await tekrar.Json()).GetProperty("hata").GetString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Kayit_dogrulama_baglantisi_yollar_baglanti_eposta_adresini_dogrular()
    {
        var (c, ad, eposta) = await Kayitli();
        var ben = await (await c.GetAsync("/api/ben")).Json();
        Assert.Equal(eposta, ben.GetProperty("eposta").GetString()); Assert.False(ben.GetProperty("epostaDogrulandi").GetBoolean());
        var posta = uyg.Eposta.Son(eposta); Assert.NotNull(posta);
        var (id, jeton) = Link(posta!.Govde);
        Assert.Equal(HttpStatusCode.BadRequest, (await uyg.Istemci().Gonder("/api/eposta/dogrula", new { id, jeton = "sahte" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await uyg.Istemci().Gonder("/api/eposta/dogrula", new { id, jeton })).StatusCode);                   // girişsiz de çalışır (bağlantıya tıklayan)
        Assert.True((await (await c.GetAsync("/api/ben")).Json()).GetProperty("epostaDogrulandi").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, (await c.Gonder("/api/eposta/tekrar-gonder")).StatusCode);                                    // zaten doğrulanmış
    }

    [Fact]
    public async Task Tekrar_gonder_yeni_baglanti_yollar()
    {
        var (c, _, eposta) = await Kayitli();
        var once = uyg.Eposta.Say(eposta);
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/eposta/tekrar-gonder")).StatusCode);
        Assert.Equal(once + 1, uyg.Eposta.Say(eposta));
        Assert.Equal(HttpStatusCode.Unauthorized, (await uyg.Istemci().Gonder("/api/eposta/tekrar-gonder")).StatusCode);
    }

    [Fact]
    public async Task Giris_kullanici_adi_ya_da_eposta_ile_yapilabilir()
    {
        var (_, ad, eposta) = await Kayitli();
        Assert.Equal(HttpStatusCode.OK, (await uyg.Istemci().Gonder("/api/giris", new { kullanici = eposta, sifre = Yardim.Sifre })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await uyg.Istemci().Gonder("/api/giris", new { kullanici = eposta.ToUpperInvariant(), sifre = Yardim.Sifre })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await uyg.Istemci().Gonder("/api/giris", new { kullanici = eposta, sifre = "yanlis-sifre-123" })).StatusCode);
    }

    [Fact]
    public async Task Sifre_sifirlama_yalniz_dogrulanmis_eposta_icin_baglanti_yollar_adres_sezdirmez()
    {
        var (c, ad, eposta) = await Kayitli();
        var bilinmeyen = Yeni("yok") + "@deneme.test";
        Assert.Equal(HttpStatusCode.OK, (await uyg.Istemci().Gonder("/api/sifre-eposta-iste", new { eposta = bilinmeyen })).StatusCode);      // varlığını belli etmez
        Assert.Null(uyg.Eposta.Son(bilinmeyen));
        var once = uyg.Eposta.Say(eposta);
        Assert.Equal(HttpStatusCode.OK, (await uyg.Istemci().Gonder("/api/sifre-eposta-iste", new { eposta })).StatusCode);                  // doğrulanmamış: yine 200 ama posta yok
        Assert.Equal(once, uyg.Eposta.Say(eposta));
        var (id0, j0) = Link(uyg.Eposta.Son(eposta)!.Govde);
        await uyg.Istemci().Gonder("/api/eposta/dogrula", new { id = id0, jeton = j0 });                                                   // şimdi doğrula
        Assert.Equal(HttpStatusCode.OK, (await uyg.Istemci().Gonder("/api/sifre-eposta-iste", new { eposta })).StatusCode);
        var posta = uyg.Eposta.Son(eposta)!; Assert.Contains("sifirla", posta.Govde);
        var (id, jeton) = Link(posta.Govde);
        Assert.Equal(HttpStatusCode.BadRequest, (await uyg.Istemci().Gonder("/api/sifre-eposta-sifirla", new { id, jeton = "sahte", yeniSifre = "yepyeni-sifre-12" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await uyg.Istemci().Gonder("/api/sifre-eposta-sifirla", new { id, jeton, yeniSifre = "kisa" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await uyg.Istemci().Gonder("/api/sifre-eposta-sifirla", new { id, jeton, yeniSifre = "yepyeni-sifre-12" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await uyg.Istemci().Gonder("/api/giris", new { kullanici = ad, sifre = "yepyeni-sifre-12" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await uyg.Istemci().Gonder("/api/giris", new { kullanici = ad, sifre = Yardim.Sifre })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await uyg.Istemci().Gonder("/api/sifre-eposta-sifirla", new { id, jeton, yeniSifre = "baska-yeni-sifre-12" })).StatusCode);   // bağlantı bir kez kullanılır
    }

    [Fact]
    public async Task Eposta_degistirme_sifre_ister_yeni_adresi_dogrulanmamis_yapar_oturum_surer()
    {
        var (c, ad, eski) = await Kayitli(); var (_, _, baskaEposta) = await Kayitli();
        var yeni = ad + "-yeni@deneme.test";
        Assert.Equal(HttpStatusCode.Forbidden, (await c.Gonder("/api/eposta/degistir", new { sifre = "yanlis-sifre-123", yeniEposta = yeni })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.Gonder("/api/eposta/degistir", new { sifre = Yardim.Sifre, yeniEposta = "bozuk" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.Gonder("/api/eposta/degistir", new { sifre = Yardim.Sifre, yeniEposta = baskaEposta })).StatusCode);   // başkasının adresi
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/eposta/degistir", new { sifre = Yardim.Sifre, yeniEposta = yeni })).StatusCode);
        var ben = await (await c.GetAsync("/api/ben")).Json();                                   // oturum düşmedi
        Assert.Equal(yeni, ben.GetProperty("eposta").GetString()); Assert.False(ben.GetProperty("epostaDogrulandi").GetBoolean());
        Assert.NotNull(uyg.Eposta.Son(yeni));                                                    // yeni adrese doğrulama gitti
        Assert.NotEqual(HttpStatusCode.OK, (await uyg.Istemci().Gonder("/api/giris", new { kullanici = eski, sifre = Yardim.Sifre })).StatusCode);   // eski adresle artık girilmez
        Assert.Equal(HttpStatusCode.OK, (await uyg.Istemci().Gonder("/api/giris", new { kullanici = yeni, sifre = Yardim.Sifre })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await uyg.Istemci().Gonder("/api/eposta/degistir", new { sifre = Yardim.Sifre, yeniEposta = yeni })).StatusCode);   // girişsiz
    }

    [Fact]
    public async Task Sifre_degistirme_eski_sifre_ister()
    {
        var (c, ad, _) = await Kayitli();
        Assert.Equal(HttpStatusCode.BadRequest, (await c.Gonder("/api/sifre", new { eskiSifre = "yanlis-sifre-123", yeniSifre = "yepyeni-sifre-12" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/sifre", new { eskiSifre = Yardim.Sifre, yeniSifre = "yepyeni-sifre-12" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await uyg.Istemci().Gonder("/api/giris", new { kullanici = ad, sifre = "yepyeni-sifre-12" })).StatusCode);
    }
}
