using Microsoft.AspNetCore.SignalR;
using System.Net;
using Microsoft.AspNetCore.SignalR.Client;
using Xunit;

namespace Dunya20.Testler;

[Collection("uygulama")]
public class SohbetTestleri(Uygulama uyg)
{
    /// <summary>İki üyeli bir oda kurar: şef ve üye (kurmuş ve girişli istemcileriyle).</summary>
    async Task<(HttpClient sef, string sefAd, HttpClient uye, string uyeAd)> Oda()
    {
        var (sef, sefAd, _) = await Yardim.Uye(uyg);
        await sef.Gonder("/api/oda", new { ad = "Sohbet odası" });
        var kod = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("davetKodu").GetString();
        var (uye, uyeAd, _) = await Yardim.Uye(uyg);
        await uye.Gonder("/api/oda/katil", new { kod });
        return (sef, sefAd, uye, uyeAd);
    }

    static async Task<T> Bekle<T>(Task<T> is_, int ms = 4000)
    {
        var bitti = await Task.WhenAny(is_, Task.Delay(ms));
        Assert.Same(is_, bitti);
        return await is_;
    }

    [Fact]
    public async Task Yazilan_mesaj_odadaki_herkese_gider_ve_kalicidir()
    {
        var (sef, sefAd, uye, uyeAd) = await Oda();
        var gelen = new TaskCompletionSource<(string ad, string metin)>();
        await using var a = await HubYardim.Bagla(uyg, sefAd);
        await using var b = await HubYardim.Bagla(uyg, uyeAd, (ad, metin) => gelen.TrySetResult((ad, metin)));
        await a.StartAsync(); await b.StartAsync();
        await a.InvokeAsync("Yaz", "Ateşi yaktım");
        var (ad, metin) = await Bekle(gelen.Task);
        Assert.Equal(sefAd, ad); Assert.Equal("Ateşi yaktım", metin);
        var gecmis = await (await uye.GetAsync("/api/mesajlar")).Json();
        Assert.Contains(gecmis.EnumerateArray(), m => m.GetProperty("metin").GetString() == "Ateşi yaktım");
    }

    [Fact]
    public async Task Genel_sohbet_odalar_arasi_herkese_gider_oda_sohbeti_sizmaz_ve_gecmiste_ayri_durur()
    {
        var (x, xAd, _) = await Yardim.Uye(uyg); await x.Gonder("/api/oda", new { ad = "Oda X " + xAd });
        var (y, yAd, _) = await Yardim.Uye(uyg); await y.Gonder("/api/oda", new { ad = "Oda Y " + yAd });             // farklı odalar
        var gelenler = new System.Collections.Concurrent.ConcurrentBag<string>();
        var genel = new TaskCompletionSource<string>();
        await using var hx = await HubYardim.Bagla(uyg, xAd);
        await using var hy = await HubYardim.Bagla(uyg, yAd, (_, metin) => { gelenler.Add(metin); if (metin == "herkese merhaba") genel.TrySetResult(metin); });
        await hx.StartAsync(); await hy.StartAsync();
        await hx.InvokeAsync("YazKanal", "sadece kabilem", "oda");
        await hx.InvokeAsync("YazKanal", "herkese merhaba", "genel");
        Assert.Equal("herkese merhaba", await Bekle(genel.Task));                                                     // başka odadaki oyuncu genel mesajı alır
        await Task.Delay(300);
        Assert.DoesNotContain("sadece kabilem", gelenler);                                                           // kabile mesajı başka odaya gitmez
        var genelGecmis = await (await y.GetAsync("/api/mesajlar/genel")).Json();
        Assert.Contains(genelGecmis.EnumerateArray(), m => m.GetProperty("metin").GetString() == "herkese merhaba" && m.GetProperty("kanal").GetString() == "genel");
        Assert.DoesNotContain(genelGecmis.EnumerateArray(), m => m.GetProperty("metin").GetString() == "sadece kabilem");
        var kabileGecmis = await (await x.GetAsync("/api/mesajlar")).Json();
        Assert.DoesNotContain(kabileGecmis.EnumerateArray(), m => m.GetProperty("metin").GetString() == "herkese merhaba");   // genel mesaj kabile geçmişine karışmaz
        var (odasiz, _, _) = await Yardim.Uye(uyg);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, (await odasiz.GetAsync("/api/mesajlar/genel")).StatusCode);   // odası olmayan göremez
    }

    [Fact]
    public async Task Odasi_olmayan_kisi_sohbete_giremez()
    {
        var (_, ad, _) = await Yardim.Uye(uyg);
        await using var c = await HubYardim.Bagla(uyg, ad);
        var kapandi = new TaskCompletionSource();
        c.Closed += _ => { kapandi.TrySetResult(); return Task.CompletedTask; };
        try { await c.StartAsync(); } catch { return; }
        await Task.WhenAny(kapandi.Task, Task.Delay(4000));
        Assert.Equal(HubConnectionState.Disconnected, c.State);
    }

    [Fact]
    public async Task Susturulan_yazamaz_ve_gecersiz_mesajlar_reddedilir()
    {
        var (sef, _, _, uyeAd) = await Oda();
        await using var b = await HubYardim.Bagla(uyg, uyeAd);
        await b.StartAsync();
        await Assert.ThrowsAsync<HubException>(() => b.InvokeAsync("Yaz", ""));
        await Assert.ThrowsAsync<HubException>(() => b.InvokeAsync("Yaz", new string('x', 501)));
        await sef.Gonder("/api/sef/sustur", new { hedef = uyeAd, sustur = true });
        var hata = await Assert.ThrowsAsync<HubException>(() => b.InvokeAsync("Yaz", "merhaba"));
        Assert.Contains("susturuldun", hata.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task On_saniyede_en_fazla_uc_mesaj()
    {
        var (_, _, _, uyeAd) = await Oda();
        await using var b = await HubYardim.Bagla(uyg, uyeAd);
        await b.StartAsync();
        for (var i = 0; i < 3; i++) await b.InvokeAsync("Yaz", "mesaj " + i);
        var hata = await Assert.ThrowsAsync<HubException>(() => b.InvokeAsync("Yaz", "dördüncü"));
        Assert.Contains("hızlı", hata.Message);
    }

    [Fact]
    public async Task Cikarilan_kisi_artik_mesaj_almaz_ve_yazamaz()
    {
        var (sef, sefAd, _, uyeAd) = await Oda();
        var alinan = new List<string>();
        await using var a = await HubYardim.Bagla(uyg, sefAd);
        await using var b = await HubYardim.Bagla(uyg, uyeAd, (_, m) => { lock (alinan) alinan.Add(m); });
        await a.StartAsync(); await b.StartAsync();
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/cikar", new { hedef = uyeAd })).StatusCode);
        await a.InvokeAsync("Yaz", "çıkardıktan sonra");
        await Task.Delay(1500);
        lock (alinan) Assert.Empty(alinan);
        await Assert.ThrowsAnyAsync<Exception>(() => b.InvokeAsync("Yaz", "hala buradayım"));
    }

    [Fact]
    public async Task Mesajlar_baska_odaya_sizmaz()
    {
        var (_, sefAd, _, _) = await Oda();
        var (_, yabanciAd, _, _) = await Oda();
        var gelen = new List<string>();
        await using var a = await HubYardim.Bagla(uyg, sefAd);
        await using var y = await HubYardim.Bagla(uyg, yabanciAd, (_, m) => { lock (gelen) gelen.Add(m); });
        await a.StartAsync(); await y.StartAsync();
        await a.InvokeAsync("Yaz", "yalnız bizim oda");
        await Task.Delay(1200);
        lock (gelen) Assert.Empty(gelen);
    }

    [Fact]
    public async Task Sef_mesaj_siler_uye_silemez()
    {
        var (sef, sefAd, uye, uyeAd) = await Oda();
        await using var b = await HubYardim.Bagla(uyg, uyeAd);
        await b.StartAsync();
        await b.InvokeAsync("Yaz", "silinecek mesaj");
        var id = (await (await sef.GetAsync("/api/mesajlar")).Json()).EnumerateArray().Last().GetProperty("id").GetInt64();
        Assert.Equal(HttpStatusCode.Forbidden, (await uye.Gonder("/api/sef/mesaj-sil", new { id })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/mesaj-sil", new { id })).StatusCode);
        var gecmis = await (await sef.GetAsync("/api/mesajlar")).Json();
        Assert.Equal(System.Text.Json.JsonValueKind.Null, gecmis.EnumerateArray().Single(m => m.GetProperty("id").GetInt64() == id).GetProperty("metin").ValueKind);
    }
}
