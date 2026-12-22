using System.Net;
using System.Text.Json;
using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Dunya20.Testler;

[Collection("uygulama")]
public class BinaOylamaTestleri(Uygulama uyg)
{
    async Task<(HttpClient sef, HttpClient uye, string uyeAd, int odaId)> Oda(string uyeMeslek = "insaatci")
    {
        var (sef, _, _) = await Yardim.Uye(uyg);
        await sef.Gonder("/api/oda", new { ad = "Oylama köyü" });
        var oda = await (await sef.GetAsync("/api/oda")).Json();
        var (uye, uyeAd, _) = await Yardim.Uye(uyg);
        await uye.Gonder("/api/oda/katil", new { kod = oda.GetProperty("davetKodu").GetString() });
        await sef.Gonder("/api/sef/meslek", new { hedef = uyeAd, meslek = uyeMeslek });
        return (sef, uye, uyeAd, oda.GetProperty("id").GetInt32());
    }

    static async Task<JsonElement> Oylama(HttpClient c) => (await (await c.GetAsync("/api/koy")).Json()).GetProperty("binaOylamasi");

    [Fact]
    public async Task Oylamayi_sef_ya_da_insaatci_acar_baskasi_acamaz_ve_tek_oylama_olur()
    {
        var (sef, uye, _, _) = await Oda("avci");
        Assert.Equal(HttpStatusCode.Forbidden, (await uye.Gonder("/api/bina-oylama/ac")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/bina-oylama/ac")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await sef.Gonder("/api/bina-oylama/ac")).StatusCode);
        var (sef2, insaatci, _, _) = await Oda("insaatci");
        Assert.Equal(HttpStatusCode.OK, (await insaatci.Gonder("/api/bina-oylama/ac")).StatusCode);
    }

    [Fact]
    public async Task Secenekler_en_ust_seviyedeki_binalari_icermez()
    {
        var (sef, _, _, odaId) = await Oda();
        using (var k = uyg.Services.CreateScope())
        {
            var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
            db.Binalar.Add(new Bina { OdaId = odaId, Tur = "ambar", Seviye = 3 });
            await db.SaveChangesAsync();
        }
        await sef.Gonder("/api/bina-oylama/ac");
        var turler = (await Oylama(sef)).GetProperty("secenekler").EnumerateArray().Select(x => x.GetProperty("tur").GetString()).ToArray();
        Assert.DoesNotContain("ambar", turler);
        Assert.Contains("av_kulubesi", turler);
    }

    [Fact]
    public async Task Herkes_bir_kez_oy_verir_sayilar_oy_verince_gorunur()
    {
        var (sef, uye, _, _) = await Oda();
        await sef.Gonder("/api/bina-oylama/ac");
        Assert.Equal(HttpStatusCode.BadRequest, (await uye.Gonder("/api/bina-oylama/oy", new { tur = "saray" })).StatusCode);
        Assert.All((await Oylama(uye)).GetProperty("secenekler").EnumerateArray(), x => Assert.Equal(JsonValueKind.Null, x.GetProperty("oy").ValueKind));
        Assert.Equal(HttpStatusCode.OK, (await uye.Gonder("/api/bina-oylama/oy", new { tur = "odunluk" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await uye.Gonder("/api/bina-oylama/oy", new { tur = "ambar" })).StatusCode);
        var o = await Oylama(uye);
        Assert.Equal("odunluk", o.GetProperty("benimOyum").GetString());
        Assert.Equal(1, o.GetProperty("secenekler").EnumerateArray().Single(x => x.GetProperty("tur").GetString() == "odunluk").GetProperty("oy").GetInt32());
        var (_, yabanci, _, _) = await Oda();
        Assert.Equal(HttpStatusCode.Conflict, (await yabanci.Gonder("/api/bina-oylama/oy", new { tur = "odunluk" })).StatusCode);   // kendi odasında açık oylama yok
    }

    [Fact]
    public async Task Sure_dolunca_kazanan_emir_olur_ve_insaatciya_gorev_duser()
    {
        var (sef, uye, _, odaId) = await Oda();
        using (var k = uyg.Services.CreateScope())
        {
            var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
            var o = await db.Odalar.SingleAsync(x => x.Id == odaId); o.Odun = 100; o.Tas = 100; await db.SaveChangesAsync();
        }
        await sef.Gonder("/api/bina-oylama/ac");
        await uye.Gonder("/api/bina-oylama/oy", new { tur = "odunluk" });
        await sef.Gonder("/api/bina-oylama/oy", new { tur = "odunluk" });
        Assert.Equal(HttpStatusCode.Conflict, (await uye.Gonder("/api/gorev/basla", new { kod = "bina_yukselt" })).StatusCode);   // süre dolmadı
        uyg.Saat.Advance(TimeSpan.FromHours(25));
        var koy = await (await uye.GetAsync("/api/koy")).Json();
        Assert.False(koy.GetProperty("binaOylamasi").ValueKind != JsonValueKind.Null && koy.GetProperty("binaOylamasi").GetProperty("acik").GetBoolean());
        Assert.Equal("odunluk", koy.GetProperty("oda").GetProperty("yukseltHedefi").GetString());
        Assert.Equal(HttpStatusCode.OK, (await uye.Gonder("/api/gorev/basla", new { kod = "bina_yukselt" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await sef.Gonder("/api/bina-oylama/ac")).StatusCode);   // emir tamamlanmadan yeni oylama yok
    }

    [Fact]
    public async Task Oy_cikmazsa_emir_olmaz_ve_yeni_oylama_acilabilir()
    {
        var (sef, _, _, _) = await Oda();
        await sef.Gonder("/api/bina-oylama/ac");
        uyg.Saat.Advance(TimeSpan.FromHours(25));
        var koy = await (await sef.GetAsync("/api/koy")).Json();
        Assert.Equal(JsonValueKind.Null, koy.GetProperty("oda").GetProperty("yukseltHedefi").ValueKind);
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/bina-oylama/ac")).StatusCode);
    }

    [Fact]
    public async Task Esitlikte_seviyesi_dusuk_bina_kazanir_ve_sef_erken_kapatabilir()
    {
        var (sef, uye, _, odaId) = await Oda();
        using (var k = uyg.Services.CreateScope())
        {
            var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
            db.Binalar.Add(new Bina { OdaId = odaId, Tur = "av_kulubesi", Seviye = 1 });
            await db.SaveChangesAsync();
        }
        await sef.Gonder("/api/bina-oylama/ac");
        await uye.Gonder("/api/bina-oylama/oy", new { tur = "av_kulubesi" });
        await sef.Gonder("/api/bina-oylama/oy", new { tur = "odunluk" });
        Assert.Equal(HttpStatusCode.Forbidden, (await uye.Gonder("/api/bina-oylama/kapat")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/bina-oylama/kapat")).StatusCode);
        Assert.Equal("odunluk", (await (await sef.GetAsync("/api/koy")).Json()).GetProperty("oda").GetProperty("yukseltHedefi").GetString());
    }
}
