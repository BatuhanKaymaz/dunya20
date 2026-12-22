using System.Net;
using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Dunya20.Testler;

[Collection("uygulama")]
public class SiralamaTestleri(Uygulama uyg)
{
    async Task<(HttpClient sef, int odaId, string ad)> Kabile(Action<Oda>? duzenle = null)
    {
        var (sef, ad, _) = await Yardim.Uye(uyg);
        await sef.Gonder("/api/oda", new { ad = "Sıra " + ad });
        var id = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("id").GetInt32();
        if (duzenle is not null) using (var k = uyg.Services.CreateScope()) { var db = k.ServiceProvider.GetRequiredService<DunyaDb>(); duzenle(await db.Odalar.SingleAsync(o => o.Id == id)); await db.SaveChangesAsync(); }
        return (sef, id, ad);
    }

    [Fact]
    public async Task Siralama_cag_ve_gelisime_gore_puanlar_kendi_sirani_verir()
    {
        var (guclu, gId, _) = await Kabile(o => { o.Cag = "cag5"; o.GelisimPuani = 5000; });                 // çok güçlü
        var (zayif, zId, _) = await Kabile();
        var r = await (await zayif.GetAsync("/api/siralama")).Json();
        var liste = r.GetProperty("liste").EnumerateArray().ToArray();
        Assert.True(liste.Length >= 2 && liste.Length <= 20);
        Assert.Equal(gId, liste[0].GetProperty("id").GetInt32());                                            // en yüksek puanlı en üstte
        for (var i = 1; i < liste.Length; i++) Assert.True(liste[i - 1].GetProperty("puan").GetInt32() >= liste[i].GetProperty("puan").GetInt32());
        var ben = r.GetProperty("ben");
        Assert.True(ben.GetProperty("sira").GetInt32() > 1); Assert.True(ben.GetProperty("toplam").GetInt32() >= 2); Assert.True(ben.GetProperty("puan").GetInt32() >= 1000);   // 1. çağ = en az 1000
        var gr = await (await guclu.GetAsync("/api/siralama")).Json();
        Assert.Equal(1, gr.GetProperty("ben").GetProperty("sira").GetInt32());
        Assert.Equal(HttpStatusCode.Unauthorized, (await uyg.Istemci().GetAsync("/api/siralama")).StatusCode);
    }

    [Fact]
    public async Task Onuncu_yil_kapaninca_sezon_biter_uyelere_rozet_verilir_yeni_sezon_baslar()
    {
        var (sef, odaId, sad) = await Kabile(o => { o.Yil = 10; o.Yiyecek = 500; o.Odun = 500; o.Cag = "cag4"; o.GelisimPuani = 3000; });
        Assert.Empty((await (await sef.GetAsync("/api/rozetlerim")).Json()).EnumerateArray());
        Assert.Equal(1, (await (await sef.GetAsync("/api/koy")).Json()).GetProperty("oda").GetProperty("sezon").GetInt32());
        uyg.Saat.Advance(TimeSpan.FromHours(170));
        var k = await (await sef.GetAsync("/api/koy")).Json();
        Assert.Equal(11, k.GetProperty("oda").GetProperty("yil").GetInt32());
        Assert.Equal(2, k.GetProperty("oda").GetProperty("sezon").GetInt32());                               // sezon 1 bitti
        var rozetler = (await (await sef.GetAsync("/api/rozetlerim")).Json()).EnumerateArray().ToArray();
        Assert.Single(rozetler);
        Assert.Equal(1, rozetler[0].GetProperty("sezon").GetInt32()); Assert.True(rozetler[0].GetProperty("sira").GetInt32() >= 1);
        Assert.Contains(new[] { "altin", "gumus", "bronz", "katilim" }, t => t == rozetler[0].GetProperty("tur").GetString());
        var kronik = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("kronik").EnumerateArray().Select(x => x.GetProperty("metin").GetString()).ToArray();
        Assert.Contains(kronik, m => m!.Contains("Sezon 1 bitti"));
        var bildirimler = (await (await sef.GetAsync("/api/bildirimler")).Json()).GetProperty("liste").EnumerateArray().Select(x => x.GetProperty("tur").GetString()).ToArray();
        Assert.Contains("sezon", bildirimler);
    }
}
