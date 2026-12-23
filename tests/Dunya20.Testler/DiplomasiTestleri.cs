using System.Net;
using System.Text.Json;
using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Dunya20.Testler;

[Collection("uygulama")]
public class DiplomasiTestleri(Uygulama uyg)
{
    async Task<(HttpClient sef, int odaId, string ad)> Kabile()
    {
        var (sef, ad, _) = await Yardim.Uye(uyg);
        await sef.Gonder("/api/oda", new { ad = "Kabile " + ad });
        var oda = await (await sef.GetAsync("/api/oda")).Json();
        return (sef, oda.GetProperty("id").GetInt32(), ad);
    }

    async Task Duzenle(int odaId, Action<Oda> yap)
    {
        using var k = uyg.Services.CreateScope();
        var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
        yap(await db.Odalar.SingleAsync(o => o.Id == odaId));
        await db.SaveChangesAsync();
    }

    static async Task<JsonElement> Oda(HttpClient c) => (await (await c.GetAsync("/api/koy")).Json()).GetProperty("oda");
    static decimal Say(JsonElement e, string ad) => e.GetProperty(ad).GetDecimal();
    static async Task<JsonElement> Dip(HttpClient c) => (await (await c.GetAsync("/api/koy")).Json()).GetProperty("diplomasi");

    [Fact]
    public async Task Komsu_kabilenin_durumu_gorulur_kendi_kabilen_ve_odasiz_gorulmez()
    {
        var (a, aId, _) = await Kabile(); var (b, bId, _) = await Kabile();
        await Duzenle(bId, o => { o.Asker = 23; o.OrduGucu = 47; o.GelisimPuani = 120; });
        var r = await a.GetAsync($"/api/kabile/{bId}/durum");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var v = await r.Json();
        Assert.Equal(bId, v.GetProperty("id").GetInt32());
        Assert.Equal(25, v.GetProperty("asker").GetInt32());                                  // yaklaşık değer (5'e yuvarlanır)
        Assert.Equal(50, v.GetProperty("ordu").GetInt32());                                   // yaklaşık değer (10'a yuvarlanır)
        Assert.Equal(120, v.GetProperty("gelisim").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await a.GetAsync($"/api/kabile/{aId}/durum")).StatusCode);
        var (odasiz, _, _) = await Yardim.Uye(uyg);
        Assert.Equal(HttpStatusCode.NotFound, (await odasiz.GetAsync($"/api/kabile/{bId}/durum")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await a.GetAsync("/api/kabile/99999999/durum")).StatusCode);
    }

    [Fact]
    public async Task Komsular_listesi_baska_kabileleri_gosterir_yalniz_sefe()
    {
        var (a, aId, _) = await Kabile(); var (b, bId, _) = await Kabile();
        var d = await Dip(a);
        var kom = d.GetProperty("komsular").EnumerateArray().ToArray();
        Assert.Contains(kom, k => k.GetProperty("id").GetInt32() == bId);
        Assert.DoesNotContain(kom, k => k.GetProperty("id").GetInt32() == aId);          // kendini listelemez
        var (uye, _, _) = await Yardim.Uye(uyg);                                          // şef olmayan: boş liste
        await uye.Gonder("/api/oda/katil", new { kod = (await (await a.GetAsync("/api/oda")).Json()).GetProperty("davetKodu").GetString() });
        Assert.Equal(0, (await Dip(uye)).GetProperty("komsular").GetArrayLength());
        Assert.Equal(HttpStatusCode.Forbidden, (await uye.Gonder("/api/diplomasi/ittifak", new { hedef = bId })).StatusCode);
    }

    [Fact]
    public async Task Ittifak_teklif_kabul_ve_saldirmazlik()
    {
        var (a, aId, _) = await Kabile(); var (b, bId, _) = await Kabile();
        Assert.Equal(HttpStatusCode.Conflict, (await a.Gonder("/api/diplomasi/ittifak", new { hedef = bId })).StatusCode);   // 3 diplomasi puanı yok
        await Duzenle(aId, o => o.DiplomasiPuani = 10);
        Assert.Equal(HttpStatusCode.OK, (await a.Gonder("/api/diplomasi/ittifak", new { hedef = bId })).StatusCode);
        Assert.Equal(7, Say(await Oda(a), "diplomasi"));
        var gelen = (await Dip(b)).GetProperty("ittifaklar").GetProperty("gelen").EnumerateArray().Single();
        Assert.Equal(HttpStatusCode.Forbidden, (await a.Gonder("/api/diplomasi/ittifak-kabul", new { id = gelen.GetProperty("id").GetInt32() })).StatusCode);   // teklif edenin kabulü yok
        Assert.Equal(HttpStatusCode.OK, (await b.Gonder("/api/diplomasi/ittifak-kabul", new { id = gelen.GetProperty("id").GetInt32() })).StatusCode);
        Assert.Equal("aktif", (await Dip(a)).GetProperty("komsular").EnumerateArray().Single(k => k.GetProperty("id").GetInt32() == bId).GetProperty("ittifak").GetString());
        await Duzenle(aId, o => { o.DiplomasiPuani = 20; o.OrduGucu = 50; });
        Assert.Equal(HttpStatusCode.Conflict, (await a.Gonder("/api/diplomasi/savas", new { hedef = bId })).StatusCode);       // müttefike saldırılmaz
        Assert.Equal(HttpStatusCode.OK, (await a.Gonder("/api/diplomasi/ittifak-bitir", new { id = gelen.GetProperty("id").GetInt32() })).StatusCode);
        Assert.Equal("yok", (await Dip(b)).GetProperty("komsular").EnumerateArray().Single(k => k.GetProperty("id").GetInt32() == aId).GetProperty("ittifak").GetString());
    }

    [Fact]
    public async Task Takas_emanete_alinir_kabulde_el_degistirir_redde_iade_edilir()
    {
        var (a, aId, _) = await Kabile(); var (b, bId, _) = await Kabile();
        await Duzenle(aId, o => { o.Odun = 100; o.Tas = 0; o.DiplomasiPuani = 5; });
        await Duzenle(bId, o => { o.Tas = 30; o.Odun = 0; });
        var teklif = new { hedef = bId, verTur = "odun", verMiktar = 20, isteTur = "tas", isteMiktar = 10 };
        Assert.Equal(HttpStatusCode.OK, (await a.Gonder("/api/diplomasi/takas", teklif)).StatusCode);
        Assert.Equal(80, Say(await Oda(a), "odun"));                                      // emanete alındı
        Assert.Equal(4, Say(await Oda(a), "diplomasi"));                                  // 1 puan harcandı
        var id = (await Dip(b)).GetProperty("takaslar").GetProperty("gelen").EnumerateArray().Single().GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.OK, (await b.Gonder("/api/diplomasi/takas-kabul", new { id })).StatusCode);
        Assert.Equal(20, Say(await Oda(b), "odun")); Assert.Equal(20, Say(await Oda(b), "tas"));
        Assert.Equal(10, Say(await Oda(a), "tas")); Assert.Equal(80, Say(await Oda(a), "odun"));
        Assert.Equal(HttpStatusCode.Conflict, (await b.Gonder("/api/diplomasi/takas-kabul", new { id })).StatusCode);   // bir kez
        using (var k = uyg.Services.CreateScope())                                                           // tamamlanan takas iki tarafın yıllık ticaret sayacına yazılır
        {
            var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
            Assert.Equal(1, (await db.Odalar.SingleAsync(o => o.Id == aId)).YilTakas); Assert.Equal(1, (await db.Odalar.SingleAsync(o => o.Id == bId)).YilTakas);
        }
        // ret → iade
        Assert.Equal(HttpStatusCode.OK, (await a.Gonder("/api/diplomasi/takas", teklif)).StatusCode);
        var id2 = (await Dip(b)).GetProperty("takaslar").GetProperty("gelen").EnumerateArray().Single().GetProperty("id").GetInt32();
        Assert.Equal(60, Say(await Oda(a), "odun"));
        Assert.Equal(HttpStatusCode.OK, (await b.Gonder("/api/diplomasi/takas-reddet", new { id = id2 })).StatusCode);
        Assert.Equal(80, Say(await Oda(a), "odun"));
    }

    [Fact]
    public async Task Takas_karsi_taraf_yetmiyorsa_kabul_edilemez_ve_gecersiz_teklif_reddedilir()
    {
        var (a, aId, _) = await Kabile(); var (b, bId, _) = await Kabile();
        await Duzenle(aId, o => { o.Odun = 100; o.DiplomasiPuani = 5; }); await Duzenle(bId, o => o.Tas = 3);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.Gonder("/api/diplomasi/takas", new { hedef = bId, verTur = "altin", verMiktar = 5, isteTur = "tas", isteMiktar = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.Gonder("/api/diplomasi/takas", new { hedef = bId, verTur = "odun", verMiktar = -5, isteTur = "tas", isteMiktar = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await a.Gonder("/api/diplomasi/takas", new { hedef = bId, verTur = "odun", verMiktar = 500, isteTur = "tas", isteMiktar = 1 })).StatusCode);   // stok yetmiyor
        Assert.Equal(HttpStatusCode.OK, (await a.Gonder("/api/diplomasi/takas", new { hedef = bId, verTur = "odun", verMiktar = 10, isteTur = "tas", isteMiktar = 10 })).StatusCode);
        var id = (await Dip(b)).GetProperty("takaslar").GetProperty("gelen").EnumerateArray().Single().GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.Conflict, (await b.Gonder("/api/diplomasi/takas-kabul", new { id })).StatusCode);   // B'de 10 taş yok
        Assert.Equal(HttpStatusCode.OK, (await a.Gonder("/api/diplomasi/takas-reddet", new { id })).StatusCode);        // teklif eden geri çeker
        Assert.Equal(100, Say(await Oda(a), "odun"));
    }

    [Fact]
    public async Task Savas_guclu_olan_kazanir_ganimet_alir_yenilen_24_saat_kalkan_kazanir()
    {
        var (a, aId, _) = await Kabile(); var (b, bId, _) = await Kabile();
        await Duzenle(aId, o => { o.OrduGucu = 50; o.DiplomasiPuani = 20; o.Yiyecek = 10; o.Odun = 0; });
        await Duzenle(bId, o => { o.OrduGucu = 5; o.Yiyecek = 100; o.Odun = 50; });
        uyg.Zar.Deger = 0.5;
        try
        {
            Assert.Equal(HttpStatusCode.OK, (await a.Gonder("/api/diplomasi/savas", new { hedef = bId })).StatusCode);
            Assert.Equal(30, Say(await Oda(a), "yiyecek")); Assert.Equal(10, Say(await Oda(a), "odun"));        // %20 ganimet
            Assert.Equal(80, Say(await Oda(b), "yiyecek")); Assert.Equal(40, Say(await Oda(b), "odun"));
            Assert.True(Say(await Oda(a), "orduGucu") < 50);                                                     // kayıplar
            Assert.Equal(15, Say(await Oda(a), "diplomasi"));                                                    // 5 puan harcandı
            using (var k = uyg.Services.CreateScope())                                                           // savaş iki tarafın yıllık savaş sayacına yazılır
            {
                var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
                Assert.Equal(1, (await db.Odalar.SingleAsync(o => o.Id == aId)).YilSavasi); Assert.Equal(1, (await db.Odalar.SingleAsync(o => o.Id == bId)).YilSavasi);
            }
            var yine = await a.Gonder("/api/diplomasi/savas", new { hedef = bId });
            Assert.Equal(HttpStatusCode.Conflict, yine.StatusCode);                                              // bekleme/kalkan
            uyg.Saat.Advance(TimeSpan.FromHours(9));
            Assert.Equal(HttpStatusCode.Conflict, (await a.Gonder("/api/diplomasi/savas", new { hedef = bId })).StatusCode);   // B'nin 24 saatlik kalkanı sürüyor
            Assert.True((await Dip(b)).GetProperty("kalkanBitis").ValueKind != JsonValueKind.Null);
            uyg.Saat.Advance(TimeSpan.FromHours(16));
            Assert.Equal(HttpStatusCode.OK, (await a.Gonder("/api/diplomasi/savas", new { hedef = bId })).StatusCode);        // kalkan bitti
        }
        finally { uyg.Zar.Deger = 0.9; }
    }

    [Fact]
    public async Task Savas_raporu_uc_turu_ve_sonucu_iki_tarafa_da_bildirir()
    {
        var (a, aId, _) = await Kabile(); var (b, bId, _) = await Kabile();
        await Duzenle(aId, o => { o.OrduGucu = 50; o.DiplomasiPuani = 20; });
        await Duzenle(bId, o => { o.OrduGucu = 5; });
        uyg.Zar.Deger = 0.5;
        try
        {
            Assert.Equal(HttpStatusCode.OK, (await a.Gonder("/api/diplomasi/savas", new { hedef = bId, taktik = "baskin" })).StatusCode);
            foreach (var c in new[] { a, b })
            {
                var metin = (await (await c.GetAsync("/api/bildirimler")).Json()).GetRawText();
                Assert.Contains("1. tur", metin); Assert.Contains("2. tur", metin); Assert.Contains("3. tur", metin);
            }
        }
        finally { uyg.Zar.Deger = 0.9; }
    }

    [Fact]
    public async Task Savas_kosullari_puan_guc_ve_kendine_saldirma()
    {
        var (a, aId, _) = await Kabile(); var (b, bId, _) = await Kabile();
        Assert.Equal(HttpStatusCode.Conflict, (await a.Gonder("/api/diplomasi/savas", new { hedef = bId })).StatusCode);   // diplomasi puanı yok
        await Duzenle(aId, o => { o.DiplomasiPuani = 20; o.OrduGucu = 0; });
        Assert.Equal(HttpStatusCode.Conflict, (await a.Gonder("/api/diplomasi/savas", new { hedef = bId })).StatusCode);   // ordu gücü yok
        await Duzenle(aId, o => o.OrduGucu = 10);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.Gonder("/api/diplomasi/savas", new { hedef = aId })).StatusCode);  // kendine
        Assert.Equal(HttpStatusCode.NotFound, (await a.Gonder("/api/diplomasi/savas", new { hedef = 99999999 })).StatusCode);
    }

    [Fact]
    public async Task Savas_zayif_saldirgan_yenilirse_kendisi_kaybeder()
    {
        var (a, aId, _) = await Kabile(); var (b, bId, _) = await Kabile();
        await Duzenle(aId, o => { o.OrduGucu = 2; o.DiplomasiPuani = 20; o.Yiyecek = 100; o.GelisimPuani = 100; });
        await Duzenle(bId, o => { o.OrduGucu = 80; o.Yiyecek = 10; });
        uyg.Zar.Deger = 0.5;
        try
        {
            Assert.Equal(HttpStatusCode.OK, (await a.Gonder("/api/diplomasi/savas", new { hedef = bId })).StatusCode);
            Assert.Equal(80, Say(await Oda(a), "yiyecek"));                                                      // saldırgan %20 yiyecek kaybetti
            Assert.Equal(30, Say(await Oda(b), "yiyecek"));
            Assert.True((await Dip(a)).GetProperty("kalkanBitis").ValueKind != JsonValueKind.Null);             // yenilen saldırgan da kalkan alır
            var h = (await (await a.GetAsync("/api/koy")).Json());
            Assert.Equal(75, h.GetProperty("oda").GetProperty("gelisim").GetInt32());                                   // yenilgi gelişimi 25 puan düşürdü
        }
        finally { uyg.Zar.Deger = 0.9; }
    }

    [Fact]
    public async Task Cevaplanmayan_takas_48_saatte_iptal_olur_emanet_iade_edilir()
    {
        var (a, aId, _) = await Kabile(); var (b, bId, _) = await Kabile();
        await Duzenle(aId, o => { o.Odun = 100; o.DiplomasiPuani = 5; });
        await a.Gonder("/api/diplomasi/takas", new { hedef = bId, verTur = "odun", verMiktar = 40, isteTur = "tas", isteMiktar = 5 });
        Assert.Equal(60, Say(await Oda(a), "odun"));
        uyg.Saat.Advance(TimeSpan.FromHours(49));
        Assert.Equal(100, Say(await Oda(a), "odun"));
        Assert.Equal(0, (await Dip(b)).GetProperty("takaslar").GetProperty("gelen").GetArrayLength());
    }

    [Fact]
    public async Task Savasta_yenilen_tarafin_askerleri_yaralanir_sifaci_iyilestirir()
    {
        var (a, aId, _) = await Kabile(); var (b, bId, _) = await Kabile();
        var (asker, askerAd, _) = await Yardim.Uye(uyg);
        await asker.Gonder("/api/oda/katil", new { kod = (await (await b.GetAsync("/api/oda")).Json()).GetProperty("davetKodu").GetString() });
        await b.Gonder("/api/sef/meslek", new { hedef = askerAd, meslek = "asker" });
        await Duzenle(aId, o => { o.OrduGucu = 80; o.DiplomasiPuani = 20; });
        await Duzenle(bId, o => o.OrduGucu = 5);
        uyg.Zar.Deger = 0.5;
        try
        {
            Assert.Equal(HttpStatusCode.OK, (await a.Gonder("/api/diplomasi/savas", new { hedef = bId })).StatusCode);
            var u = (await (await b.GetAsync("/api/koy")).Json()).GetProperty("uyeler").EnumerateArray().Single(x => x.GetProperty("ad").GetString() == askerAd);
            Assert.Equal("hasta", u.GetProperty("durum").GetString());                                           // yaralı asker göreve çıkamaz
            Assert.Equal(HttpStatusCode.Conflict, (await asker.Gonder("/api/gorev/basla", new { kod = "talim" })).StatusCode);
        }
        finally { uyg.Zar.Deger = 0.9; }
    }

    [Fact]
    public async Task Taktik_secimi_saldiri_gucunu_degistirir_gecersiz_taktik_reddedilir()
    {
        var (a, aId, _) = await Kabile(); var (b, bId, _) = await Kabile();
        await Duzenle(aId, o => { o.OrduGucu = 10; o.DiplomasiPuani = 50; o.SonSaldiri = null; });
        await Duzenle(bId, o => { o.OrduGucu = 10; o.Yiyecek = 100; });
        Assert.Equal(HttpStatusCode.BadRequest, (await a.Gonder("/api/diplomasi/savas", new { hedef = bId, taktik = "buyu" })).StatusCode);
        uyg.Zar.Deger = 0.5;
        try
        {
            // dengeli: 10 vs 11 → saldırgan yenilir; baskın: 12 vs 11 → saldırgan kazanır
            Assert.Equal(HttpStatusCode.OK, (await a.Gonder("/api/diplomasi/savas", new { hedef = bId, taktik = "baskin" })).StatusCode);
            Assert.Equal(80, Say(await Oda(b), "yiyecek"));                                                      // B yiyeceğinin %20'sini kaptırdı
        }
        finally { uyg.Zar.Deger = 0.9; }
    }

    [Fact]
    public async Task Sur_savunmayi_guclendirir_seviye_basina_yuzde_15()
    {
        var (a, aId, _) = await Kabile(); var (b, bId, _) = await Kabile();
        await Duzenle(aId, o => { o.OrduGucu = 10; o.DiplomasiPuani = 50; o.Yiyecek = 100; });
        await Duzenle(bId, o => { o.OrduGucu = 10; o.Yiyecek = 100; });
        using (var k = uyg.Services.CreateScope())
        {
            var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
            db.Binalar.Add(new Bina { OdaId = bId, Tur = "sur", Seviye = 2 });          // savunma 10 × 1,1 × 1,3 = 14,3
            await db.SaveChangesAsync();
        }
        uyg.Zar.Deger = 0.5;
        try
        {
            // surlu B'ye baskın saldırı (10 × 1,2 = 12) bile yetmez; surun yokluğunda (11'e karşı 12) kazanırdı
            Assert.Equal(HttpStatusCode.OK, (await a.Gonder("/api/diplomasi/savas", new { hedef = bId, taktik = "baskin" })).StatusCode);
            Assert.Equal(120, Say(await Oda(b), "yiyecek"));                             // surlu B savuşturdu ve saldırganın yiyeceğinin %20'sini aldı
            Assert.Equal(80, Say(await Oda(a), "yiyecek"));                              // yenilen saldırgan %20 kaybetti
        }
        finally { uyg.Zar.Deger = 0.9; }
    }

    [Fact]
    public async Task Kabile_arama_ada_cağa_ve_ittifaka_aciklik_filtresine_gore_listeler_kendini_gostermez()
    {
        var etiket = Guid.NewGuid().ToString("N")[..6];
        var (a, aId, _) = await Kabile();
        var (b, bId, _) = await Kabile(); var (c, cId, _) = await Kabile();
        using (var k = uyg.Services.CreateScope()) { var db = k.ServiceProvider.GetRequiredService<DunyaDb>(); (await db.Odalar.SingleAsync(o => o.Id == bId)).Ad = $"Kuzey Kartalları {etiket}"; (await db.Odalar.SingleAsync(o => o.Id == cId)).Ad = $"Güney Kurtları {etiket}"; (await db.Odalar.SingleAsync(o => o.Id == cId)).Cag = "cag3"; await db.SaveChangesAsync(); }
        Assert.Equal(HttpStatusCode.OK, (await b.Gonder("/api/sef/vitrin", new { aciklama = "Barışçıl tüccarlar", ittifagaAcik = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/sef/vitrin", new { aciklama = "Savaşçılar", ittifagaAcik = false })).StatusCode);
        var liste = (await (await a.GetAsync($"/api/kabileler?ara={etiket}")).Json()).GetProperty("kabileler").EnumerateArray().ToArray();
        Assert.Equal(2, liste.Length);
        Assert.Contains(liste, x => x.GetProperty("ad").GetString()!.StartsWith("Kuzey") && x.GetProperty("aciklama").GetString() == "Barışçıl tüccarlar");
        var kartal = (await (await a.GetAsync($"/api/kabileler?ara=kartalları%20{etiket}")).Json()).GetProperty("kabileler").EnumerateArray().ToArray();
        Assert.Single(kartal);                                                                    // ada göre (büyük/küçük harf fark etmez)
        Assert.Equal(2, ((await (await a.GetAsync($"/api/kabileler?ara={etiket}&cag=cag3")).Json()).GetProperty("kabileler").EnumerateArray().Count()) + 1);   // yalnız cag3 olan 1 kabile
        var acik = (await (await a.GetAsync($"/api/kabileler?ara={etiket}&ittifagaAcik=true")).Json()).GetProperty("kabileler").EnumerateArray().ToArray();
        Assert.Single(acik); Assert.StartsWith("Kuzey", acik[0].GetProperty("ad").GetString());
        Assert.DoesNotContain((await (await a.GetAsync("/api/kabileler")).Json()).GetProperty("kabileler").EnumerateArray(), x => x.GetProperty("id").GetInt32() == aId);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.Gonder("/api/sef/vitrin", new { aciklama = new string('x', 200), ittifagaAcik = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await Yeni(a)).Gonder("/api/sef/vitrin", new { aciklama = "x", ittifagaAcik = true })).StatusCode);   // şef olmayan
        Assert.Equal(HttpStatusCode.Forbidden, (await (await Yeni(a)).GetAsync("/api/kabileler")).StatusCode);
    }

    async Task<HttpClient> Yeni(HttpClient sefIstemci)
    {
        var (uye, _, _) = await Yardim.Uye(uyg);
        await uye.Gonder("/api/oda/katil", new { kod = (await (await sefIstemci.GetAsync("/api/oda")).Json()).GetProperty("davetKodu").GetString() });
        return uye;
    }
}
