using System.Net;
using System.Text.Json;
using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Dunya20.Testler;

[Collection("uygulama")]
public class BildirimTestleri(Uygulama uyg)
{
    static async Task<JsonElement> Liste(HttpClient c) => await (await c.GetAsync("/api/bildirimler")).Json();
    static async Task<int> Sayi(HttpClient c) => (await (await c.GetAsync("/api/koy")).Json()).GetProperty("bildirimSayisi").GetInt32();

    async Task<(HttpClient sef, int odaId)> Kabile()
    {
        var (sef, ad, _) = await Yardim.Uye(uyg);
        await sef.Gonder("/api/oda", new { ad = "Bildirim " + ad });
        return (sef, (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task Ittifak_teklifi_karsi_kabilenin_sefine_bildirim_dusurur_okununca_sayac_sifirlanir()
    {
        var (a, aId) = await Kabile(); var (b, bId) = await Kabile();
        using (var k = uyg.Services.CreateScope()) { var db = k.ServiceProvider.GetRequiredService<DunyaDb>(); (await db.Odalar.SingleAsync(o => o.Id == aId)).DiplomasiPuani = 10; await db.SaveChangesAsync(); }
        Assert.Equal(0, await Sayi(b));
        Assert.Equal(HttpStatusCode.OK, (await a.Gonder("/api/diplomasi/ittifak", new { hedef = bId })).StatusCode);
        Assert.Equal(1, await Sayi(b));
        var l = await Liste(b);
        Assert.Equal(1, l.GetProperty("okunmamis").GetInt32());
        var b0 = l.GetProperty("liste").EnumerateArray().First();
        Assert.Equal("ittifak", b0.GetProperty("tur").GetString()); Assert.Contains("ittifak", b0.GetProperty("metin").GetString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, (await Liste(a)).GetProperty("okunmamis").GetInt32());                       // teklifi yapanın değil, alanın bildirimi
        Assert.Equal(HttpStatusCode.OK, (await b.Gonder("/api/bildirimler/oku")).StatusCode);
        Assert.Equal(0, await Sayi(b)); Assert.Equal(1, (await Liste(b)).GetProperty("liste").GetArrayLength());   // okundu ama listede kalır
    }

    [Fact]
    public async Task Bitmis_gorev_icin_bir_kez_bildirim_gelir_ve_ekip_gorevi_uyeye_bildirim_dusurur()
    {
        var (sef, ad, _) = await Yardim.Uye(uyg);
        await sef.Gonder("/api/oda", new { ad = "Gorev bildirimi " + ad });
        var kod = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("davetKodu").GetString();
        var (uye, uad, _) = await Yardim.Uye(uyg);
        await uye.Gonder("/api/oda/katil", new { kod });
        await sef.Gonder("/api/sef/meslek", new { hedef = uad, meslek = "avci" });
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/ekip-gorevi", new { secimler = new Dictionary<string, string> { ["avci"] = "kucuk_av" } })).StatusCode);
        var gelen = (await Liste(uye)).GetProperty("liste").EnumerateArray().Select(x => x.GetProperty("tur").GetString()).ToArray();
        Assert.Contains("gorev", gelen);                                                           // şef görev verdi
        await uye.Gonder("/api/bildirimler/oku");
        uyg.Saat.Advance(TimeSpan.FromHours(1.1));
        Assert.Equal(1, await Sayi(uye));                                                          // görev bitti
        Assert.Equal(1, await Sayi(uye));                                                          // tekrar bakınca yenisi eklenmez
        Assert.Contains("hazır", (await Liste(uye)).GetProperty("liste").EnumerateArray().First().GetProperty("metin").GetString());
    }

    [Fact]
    public async Task Yeni_oylama_acilinca_oda_uyelerine_bildirim_gider_acana_gitmez()
    {
        var (sef, ad, _) = await Yardim.Uye(uyg);
        await sef.Gonder("/api/oda", new { ad = "Oylama bildirimi " + ad });
        var kod = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("davetKodu").GetString();
        var (uye, _, _) = await Yardim.Uye(uyg);
        await uye.Gonder("/api/oda/katil", new { kod });
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/bina-oylama/ac")).StatusCode);
        Assert.Equal(1, await Sayi(uye)); Assert.Equal(0, await Sayi(sef));
    }

    [Fact]
    public async Task Bildirimler_giris_ister_ve_baskasinin_bildirimi_gorunmez()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await uyg.Istemci().GetAsync("/api/bildirimler")).StatusCode);
        var (a, aId) = await Kabile(); var (b, bId) = await Kabile();
        using (var k = uyg.Services.CreateScope()) { var db = k.ServiceProvider.GetRequiredService<DunyaDb>(); (await db.Odalar.SingleAsync(o => o.Id == aId)).DiplomasiPuani = 10; await db.SaveChangesAsync(); }
        await a.Gonder("/api/diplomasi/ittifak", new { hedef = bId });
        var (c, _) = await Kabile();
        Assert.Equal(0, (await Liste(c)).GetProperty("liste").GetArrayLength());
    }
}
