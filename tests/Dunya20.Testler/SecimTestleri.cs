using System.Net;
using System.Text.Json;
using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Dunya20.Testler;

[Collection("uygulama")]
public class SecimTestleri(Uygulama uyg)
{
    record Kabile(HttpClient Sef, string SefAd, HttpClient[] Uyeler, string[] UyeAdlari, int OdaId);

    async Task<Kabile> Kur(int uyeSayisi)
    {
        var (sef, sad, _) = await Yardim.Uye(uyg);
        await sef.Gonder("/api/oda", new { ad = "Seçim " + sad });
        var oda = await (await sef.GetAsync("/api/oda")).Json();
        var uyeler = new List<HttpClient>(); var adlar = new List<string>();
        for (var i = 0; i < uyeSayisi; i++)
        {
            var (u, ad, _) = await Yardim.Uye(uyg);
            await u.Gonder("/api/oda/katil", new { kod = oda.GetProperty("davetKodu").GetString() });
            uyeler.Add(u); adlar.Add(ad);
        }
        return new Kabile(sef, sad, [.. uyeler], [.. adlar], oda.GetProperty("id").GetInt32());
    }

    static async Task<JsonElement> Secim(HttpClient c) => (await (await c.GetAsync("/api/koy")).Json()).GetProperty("secim");
    static async Task<string> SefAdi(HttpClient c) { await c.GetAsync("/api/koy"); return await SefAdiOda(c); }   // köy görüntülenince süresi dolan oylama kapanır
    static async Task<string> SefAdiOda(HttpClient c) => (await (await c.GetAsync("/api/oda")).Json()).GetProperty("uyeler").EnumerateArray().Single(m => m.GetProperty("sef").GetBoolean()).GetProperty("ad").GetString()!;
    static string AdayId(JsonElement s, string ad) => s.GetProperty("secenekler").EnumerateArray().Single(x => x.GetProperty("ad").GetString() == ad).GetProperty("id").GetString()!;

    [Fact]
    public async Task Guvensizlik_onergesi_en_az_uc_uyeli_kabilede_sef_olmayan_uye_acar_tek_acik_secim_olur()
    {
        var kucuk = await Kur(1);
        Assert.Equal(HttpStatusCode.Conflict, (await kucuk.Uyeler[0].Gonder("/api/secim/guven-ac")).StatusCode);       // 2 kişi: yetmez
        var k = await Kur(3);
        Assert.Equal(HttpStatusCode.Forbidden, (await k.Sef.Gonder("/api/secim/guven-ac")).StatusCode);              // şef kendine önerge açamaz
        Assert.Equal(HttpStatusCode.OK, (await k.Uyeler[0].Gonder("/api/secim/guven-ac")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await k.Uyeler[1].Gonder("/api/secim/guven-ac")).StatusCode);         // zaten açık
        var s = await Secim(k.Sef);
        Assert.Equal("guven", s.GetProperty("tip").GetString()); Assert.True(s.GetProperty("acik").GetBoolean());
    }

    [Fact]
    public async Task Guven_oylamasi_gecerse_secim_acilir_adaylar_oylanir_kazanan_sef_olur()
    {
        var k = await Kur(3);
        await k.Uyeler[0].Gonder("/api/secim/guven-ac");
        Assert.Equal(HttpStatusCode.OK, (await k.Uyeler[0].Gonder("/api/secim/oy", new { secim = "evet" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await k.Uyeler[1].Gonder("/api/secim/oy", new { secim = "evet" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await k.Sef.Gonder("/api/secim/oy", new { secim = "hayir" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await k.Sef.Gonder("/api/secim/oy", new { secim = "evet" })).StatusCode);       // bir oy
        uyg.Saat.Advance(TimeSpan.FromHours(25));
        var s = await Secim(k.Sef);                                                                     // süre doldu: önerge geçti, seçim açıldı
        Assert.Equal("secim", s.GetProperty("tip").GetString()); Assert.True(s.GetProperty("acik").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await k.Uyeler[0].Gonder("/api/secim/aday-ol")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await k.Uyeler[0].Gonder("/api/secim/aday-ol")).StatusCode);                    // bir kez
        s = await Secim(k.Sef);
        var aday = AdayId(s, k.UyeAdlari[0]); var mevcut = AdayId(s, k.SefAd);                          // şef kendiliğinden aday sayılır
        Assert.Equal(HttpStatusCode.BadRequest, (await k.Sef.Gonder("/api/secim/oy", new { secim = Guid.NewGuid().ToString() })).StatusCode);   // aday olmayana oy yok
        foreach (var u in new[] { k.Uyeler[0], k.Uyeler[1], k.Uyeler[2] }) Assert.Equal(HttpStatusCode.OK, (await u.Gonder("/api/secim/oy", new { secim = aday })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await k.Sef.Gonder("/api/secim/oy", new { secim = mevcut })).StatusCode);
        uyg.Saat.Advance(TimeSpan.FromHours(25));
        Assert.Equal(k.UyeAdlari[0], await SefAdi(k.Uyeler[1]));                                        // 3 oy 1'e karşı: yeni şef
        var oda = await (await k.Uyeler[1].GetAsync("/api/oda")).Json();
        var eskiSef = oda.GetProperty("uyeler").EnumerateArray().Single(m => m.GetProperty("ad").GetString() == k.SefAd);
        Assert.Equal("cirak", eskiSef.GetProperty("meslek").GetString()); Assert.False(eskiSef.GetProperty("sef").GetBoolean());
        Assert.Equal(HttpStatusCode.Forbidden, (await k.Sef.Gonder("/api/sef/davet")).StatusCode);       // eski şef artık yetkisiz
        Assert.Equal(HttpStatusCode.OK, (await k.Uyeler[0].Gonder("/api/sef/davet")).StatusCode);
    }

    [Fact]
    public async Task Guven_oylamasi_reddedilirse_ya_da_katilim_yetersizse_sef_degismez_ve_yedi_gun_beklenir()
    {
        var k = await Kur(3);
        await k.Uyeler[0].Gonder("/api/secim/guven-ac");
        await k.Uyeler[0].Gonder("/api/secim/oy", new { secim = "evet" }); await k.Uyeler[1].Gonder("/api/secim/oy", new { secim = "hayir" }); await k.Sef.Gonder("/api/secim/oy", new { secim = "hayir" });
        uyg.Saat.Advance(TimeSpan.FromHours(25));
        var s = await Secim(k.Sef);
        Assert.False(s.GetProperty("acik").GetBoolean()); Assert.Equal("guven", s.GetProperty("tip").GetString());       // reddedildi, seçim yok
        Assert.Equal(k.SefAd, await SefAdi(k.Sef));
        Assert.Equal(HttpStatusCode.Conflict, (await k.Uyeler[0].Gonder("/api/secim/guven-ac")).StatusCode);              // 7 gün dolmadı
        uyg.Saat.Advance(TimeSpan.FromDays(7));
        Assert.Equal(HttpStatusCode.OK, (await k.Uyeler[0].Gonder("/api/secim/guven-ac")).StatusCode);
        await k.Uyeler[0].Gonder("/api/secim/oy", new { secim = "evet" });                                               // 4 kişiden yalnız 1 oy: katılım %50'nin altında
        uyg.Saat.Advance(TimeSpan.FromHours(25));
        Assert.False((await Secim(k.Sef)).GetProperty("acik").GetBoolean());
        Assert.Equal(k.SefAd, await SefAdi(k.Sef));
    }

    [Fact]
    public async Task Secimde_oy_cikmazsa_mevcut_sef_kalir_ata_ruhu_oy_ve_adaylik_kullanamaz()
    {
        var k = await Kur(3);
        await k.Uyeler[0].Gonder("/api/secim/guven-ac");
        foreach (var u in k.Uyeler) await u.Gonder("/api/secim/oy", new { secim = "evet" });
        uyg.Saat.Advance(TimeSpan.FromHours(25));
        Assert.Equal("secim", (await Secim(k.Sef)).GetProperty("tip").GetString());
        using (var sc = uyg.Services.CreateScope())
        {
            var db = sc.ServiceProvider.GetRequiredService<DunyaDb>();
            (await db.Oyuncular.SingleAsync(o => o.Kullanici!.UserName == k.UyeAdlari[2])).Durum = "ata"; await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await k.Uyeler[2].Gonder("/api/secim/aday-ol")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await k.Uyeler[2].Gonder("/api/secim/oy", new { secim = AdayId(await Secim(k.Sef), k.SefAd) })).StatusCode);
        uyg.Saat.Advance(TimeSpan.FromHours(25));
        Assert.False((await Secim(k.Sef)).GetProperty("acik").GetBoolean());
        Assert.Equal(k.SefAd, await SefAdi(k.Sef));                                                                       // kimse oy vermedi: şef kalır
    }

    [Fact]
    public async Task Her_ucuncu_yil_kapaninca_donem_secimi_kendiliginden_acilir()
    {
        var k = await Kur(2);
        using (var sc = uyg.Services.CreateScope())
        {
            var db = sc.ServiceProvider.GetRequiredService<DunyaDb>();
            var o = await db.Odalar.SingleAsync(x => x.Id == k.OdaId); o.Yil = 3; o.Yiyecek = 500; o.Odun = 500; await db.SaveChangesAsync();
        }
        await Secim(k.Sef);                                                                                              // yıl sayacı başlar
        uyg.Saat.Advance(TimeSpan.FromHours(170));
        var s = await Secim(k.Sef);                                                                                      // 3. yıl kapandı
        Assert.Equal("secim", s.GetProperty("tip").GetString()); Assert.True(s.GetProperty("acik").GetBoolean());
    }

    [Fact]
    public async Task Secim_uclari_giris_ister_ve_odasiz_oyuncuya_kapali()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await uyg.Istemci().Gonder("/api/secim/guven-ac")).StatusCode);
        var (yalniz, _, _) = await Yardim.Uye(uyg);
        Assert.Equal(HttpStatusCode.NotFound, (await yalniz.Gonder("/api/secim/guven-ac")).StatusCode);
    }
}
