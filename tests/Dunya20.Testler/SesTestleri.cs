using System.Net;
using System.Text.Json;
using Xunit;

namespace Dunya20.Testler;

[Collection("uygulama")]
public class SesTestleri(Uygulama uyg)
{
    static JsonElement Govde(string jwt) => JsonDocument.Parse(Convert.FromBase64String(jwt.Split('.')[1].Replace('-', '+').Replace('_', '/').PadRight((jwt.Split('.')[1].Length + 3) / 4 * 4, '='))).RootElement;

    async Task<(HttpClient sef, HttpClient uye, string uyeAd, int odaId)> Oda()
    {
        var (sef, _, _) = await Yardim.Uye(uyg);
        await sef.Gonder("/api/oda", new { ad = "Ses odası" });
        var oda = await (await sef.GetAsync("/api/oda")).Json();
        var (uye, uyeAd, _) = await Yardim.Uye(uyg);
        await uye.Gonder("/api/oda/katil", new { kod = oda.GetProperty("davetKodu").GetString() });
        return (sef, uye, uyeAd, oda.GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task Uye_yalniz_kendi_odasina_ve_kisa_omurlu_jeton_alir()
    {
        var (_, uye, _, odaId) = await Oda();
        var r = await uye.Gonder("/api/ses/jeton");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await r.Json();
        Assert.Equal("ws://ses.test:7880", j.GetProperty("url").GetString());
        var g = Govde(j.GetProperty("jeton").GetString()!);
        Assert.Equal("oda-" + odaId, g.GetProperty("video").GetProperty("room").GetString());
        Assert.True(g.GetProperty("video").GetProperty("canPublish").GetBoolean());
        Assert.True(g.GetProperty("exp").GetInt64() - g.GetProperty("nbf").GetInt64() <= 60);
    }

    [Fact]
    public async Task Susturulan_uyenin_jetonu_konusturmaz()
    {
        var (sef, uye, uyeAd, _) = await Oda();
        await sef.Gonder("/api/sef/sustur", new { hedef = uyeAd, sustur = true });
        var g = Govde((await (await uye.Gonder("/api/ses/jeton")).Json()).GetProperty("jeton").GetString()!);
        Assert.False(g.GetProperty("video").GetProperty("canPublish").GetBoolean());
    }

    [Fact]
    public async Task Odasiz_kisi_jeton_alamaz()
    {
        var (c, _, _) = await Yardim.Uye(uyg);
        Assert.Equal(HttpStatusCode.NotFound, (await c.Gonder("/api/ses/jeton")).StatusCode);
    }

    [Fact]
    public async Task Susturma_ve_cikarma_canli_sese_iletilir()
    {
        var (sef, _, uyeAd, odaId) = await Oda();
        await sef.Gonder("/api/sef/sustur", new { hedef = uyeAd, sustur = true });
        await sef.Gonder("/api/sef/cikar", new { hedef = uyeAd });
        var cagrilar = uyg.Ses.Cagrilar.ToArray();
        Assert.Contains(cagrilar, c => c.StartsWith($"sustur:{odaId}:") && c.EndsWith(":True"));
        Assert.Contains(cagrilar, c => c.StartsWith($"cikar:{odaId}:"));
    }
}
