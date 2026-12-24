using System.Net;
using System.Text.Json;
using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Dunya20.Testler;

[Collection("uygulama")]
public class GorevTestleri(Uygulama uyg)
{
    /// <summary>Odada şef + istenen mesleğe sahip bir üye. Şef meslek edinemez; üretim görevlerini üye yapar.
    /// Başlangıç ambarı kişi başıdır: 2 kişi için 50 yiyecek, 20 odun, 10 keşif puanı.</summary>
    async Task<(HttpClient c, string ad, int odaId, HttpClient sef)> Koy(string meslek)
    {
        var (sef, _, _) = await Yardim.Uye(uyg);
        await sef.Gonder("/api/oda", new { ad = "Görev köyü" });
        var oda = await (await sef.GetAsync("/api/oda")).Json();
        var (c, ad, _) = await Yardim.Uye(uyg);
        await c.Gonder("/api/oda/katil", new { kod = oda.GetProperty("davetKodu").GetString() });
        if (meslek != "cirak") Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/meslek", new { hedef = ad, meslek })).StatusCode);
        return (c, ad, oda.GetProperty("id").GetInt32(), sef);
    }

    /// <summary>Şef oylamayı açar, üye (ve şef) oy verir, süre dolunca kazanan emir olur.</summary>
    async Task BinaSec(HttpClient sef, HttpClient uye, string tur)
    {
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/bina-oylama/ac")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await uye.Gonder("/api/bina-oylama/oy", new { tur })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/bina-oylama/oy", new { tur })).StatusCode);
        uyg.Saat.Advance(TimeSpan.FromHours(25));
        await uye.GetAsync("/api/koy");                                            // süre dolunca oylama kendiliğinden kapanır
    }

    async Task Duzenle(int odaId, Action<Oda> yap)
    {
        using var k = uyg.Services.CreateScope();
        var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
        yap(await db.Odalar.SingleAsync(o => o.Id == odaId));
        await db.SaveChangesAsync();
    }

    /// <summary>Çağ atlama için bütün yıllık koşulları sağlar (testler tek bir koşulu bozarak sınar). Yıl sonundan önce çağrılır; sayaçlar yıl kapanınca sıfırlanır.</summary>
    async Task CagHazirla(int odaId)
    {
        using (var kk = uyg.Services.CreateScope())                                      // bir müttefik kabile (yoksa kurulur)
        {
            var db0 = kk.ServiceProvider.GetRequiredService<DunyaDb>();
            if (!await db0.Ittifaklar.AnyAsync(x => x.Durum == "aktif" && (x.OdaA == odaId || x.OdaB == odaId)))
            {
                var (c2, ad2, _) = await Yardim.Uye(uyg);
                await c2.Gonder("/api/oda", new { ad = "Müttefik " + ad2 });
                var digerId = (await (await c2.GetAsync("/api/oda")).Json()).GetProperty("id").GetInt32();
                db0.Ittifaklar.Add(new Ittifak { OdaA = odaId, OdaB = digerId, Durum = "aktif", Zaman = DateTimeOffset.UtcNow });
                await db0.SaveChangesAsync();
            }
        }
        using var k = uyg.Services.CreateScope();
        var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
        var o = await db.Odalar.SingleAsync(x => x.Id == odaId);
        o.YilUretimi = 100000; o.YilGelisimEylemi = 10; o.YilTakas = 10; o.YilSavasi = 10; o.YilSavasKaybi = 0; o.CagYili = 10; o.Moral = Math.Max(o.Moral, 80);
        foreach (var p in await db.Oyuncular.Where(x => x.OdaId == odaId && x.Id != o.SefId).ToListAsync()) p.YilGorev = 100;
        await db.SaveChangesAsync();
    }

    static readonly object AvciSecimi = new { secimler = new Dictionary<string, string> { ["avci"] = "kucuk_av" } };
    static async Task<JsonElement> Koyum(HttpClient c) => (await (await c.GetAsync("/api/koy")).Json()).GetProperty("oda");
    static decimal Say(JsonElement e, string ad) => e.GetProperty(ad).GetDecimal();

    [Fact]
    public async Task Koy_baslangic_degerleri_ve_cirak_yalniz_meyve_toplar()
    {
        var (c, ad, _, sef) = await Koy("avci");
        var k = await Koyum(c);
        Assert.Equal(50, Say(k, "yiyecek")); Assert.Equal(20, Say(k, "odun")); Assert.Equal(10, Say(k, "kesifPuani")); Assert.Equal("cag1", k.GetProperty("cag").GetString());
        var (cirak, _, _, _) = await Koy("cirak");                          // meslek verilmemiş çırak
        Assert.Equal(HttpStatusCode.Forbidden, (await cirak.Gonder("/api/gorev/basla", new { kod = "kucuk_av" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cirak.Gonder("/api/gorev/basla", new { kod = "meyve" })).StatusCode);
    }

    [Fact]
    public async Task Katalogdan_kalkmis_kodlu_acik_gorev_koy_ekranini_bozmaz()
    {
        var (c, ad, odaId, sef) = await Koy("avci");
        using (var k = uyg.Services.CreateScope())   // eski sürümden kalma, artık tanımsız bir görev
        {
            var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
            var uid = (await db.Users.SingleAsync(u => u.UserName == ad)).Id;
            var simdi = uyg.Saat.GetUtcNow();
            db.Gorevler.Add(new Gorev { OyuncuId = uid, OdaId = odaId, Kod = "danisma", Baslangic = simdi, Bitis = simdi.AddHours(1) });
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/koy")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await sef.GetAsync("/api/koy")).StatusCode);
    }

    [Fact]
    public async Task Gorev_suresi_dolmadan_toplanamaz_dolunca_ambara_girer()
    {
        var (c, _, _, sef) = await Koy("avci");
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/gorev/basla", new { kod = "kucuk_av" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.Gonder("/api/gorev/topla")).StatusCode);
        uyg.Saat.Advance(TimeSpan.FromMinutes(59));
        Assert.Equal(HttpStatusCode.Conflict, (await c.Gonder("/api/gorev/topla")).StatusCode);
        uyg.Saat.Advance(TimeSpan.FromMinutes(2));
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/gorev/topla")).StatusCode);
        Assert.Equal(58, Say(await Koyum(c), "yiyecek"));                    // 50 + 8
        Assert.Equal(HttpStatusCode.Conflict, (await c.Gonder("/api/gorev/topla")).StatusCode);   // ikinci toplama bir şey vermez
        Assert.Equal(58, Say(await Koyum(c), "yiyecek"));
    }

    [Fact]
    public async Task Gunde_en_fazla_iki_gorev_ve_ayni_anda_tek_gorev()
    {
        var (c, _, _, sef) = await Koy("oduncu");
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/gorev/basla", new { kod = "odun_topla" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.Gonder("/api/gorev/basla", new { kod = "odun_topla" })).StatusCode);   // açık görev var
        uyg.Saat.Advance(TimeSpan.FromHours(1)); await c.Gonder("/api/gorev/topla");
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/gorev/basla", new { kod = "odun_topla" })).StatusCode);
        uyg.Saat.Advance(TimeSpan.FromHours(1)); await c.Gonder("/api/gorev/topla");
        var uc = await c.Gonder("/api/gorev/basla", new { kod = "odun_topla" });
        Assert.Equal(HttpStatusCode.Conflict, uc.StatusCode);
        Assert.Contains("hak", (await uc.Json()).GetProperty("hata").GetString());
        uyg.Saat.Advance(TimeSpan.FromHours(24));
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/gorev/basla", new { kod = "odun_topla" })).StatusCode);
    }

    [Fact]
    public async Task Bedeli_karsilanmayan_gorev_baslamaz_ve_baslayinca_bedel_duser()
    {
        var (c, _, odaId, sef) = await Koy("insaatci");
        await Duzenle(odaId, o => o.Odun = 5);
        var r = await c.Gonder("/api/gorev/basla", new { kod = "cadir_kur" });
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("Odun", (await r.Json()).GetProperty("hata").GetString());
        await Duzenle(odaId, o => o.Odun = 30);
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/gorev/basla", new { kod = "cadir_kur" })).StatusCode);
        Assert.Equal(10, Say(await Koyum(c), "odun"));
        var barinak = Say(await Koyum(c), "barinak");
        uyg.Saat.Advance(TimeSpan.FromHours(4)); await c.Gonder("/api/gorev/topla");
        Assert.Equal(barinak + 1, Say(await Koyum(c), "barinak"));
    }

    [Fact]
    public async Task Bina_yukseltme_halk_oylamasiyla_secilen_binayi_ilerletir()
    {
        var (c, ad, odaId, sef) = await Koy("insaatci");
        await Duzenle(odaId, o => { o.Odun = 100; o.Tas = 100; });
        var r = await c.Gonder("/api/gorev/basla", new { kod = "bina_yukselt" });
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);                       // emir yok
        Assert.Contains("oylama", (await r.Json()).GetProperty("hata").GetString());
        await BinaSec(sef, c, "av_kulubesi");
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/gorev/basla", new { kod = "bina_yukselt" })).StatusCode);
        uyg.Saat.Advance(TimeSpan.FromHours(8)); await c.Gonder("/api/gorev/topla");
        var koy = await (await c.GetAsync("/api/koy")).Json();
        Assert.Contains(koy.GetProperty("binalar").EnumerateArray(), b => b.GetProperty("tur").GetString() == "av_kulubesi" && b.GetProperty("seviye").GetInt32() == 1);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, koy.GetProperty("oda").GetProperty("yukseltHedefi").ValueKind);   // emir tamamlandı, yenisi için yeni oylama gerekir
    }

    [Fact]
    public async Task Bina_seviyesi_odulu_arttirir()
    {
        var (c, _, odaId, sef) = await Koy("avci");
        await Duzenle(odaId, o => o.Yiyecek = 60);                              // eşiğin (kişi başı 25) üstünde: acil çağrı yok
        using (var k = uyg.Services.CreateScope())
        {
            var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
            db.Binalar.Add(new Bina { OdaId = odaId, Tur = "av_kulubesi", Seviye = 2 });
            await db.SaveChangesAsync();
        }
        await c.Gonder("/api/gorev/basla", new { kod = "kucuk_av" });
        uyg.Saat.Advance(TimeSpan.FromHours(1)); await c.Gonder("/api/gorev/topla");
        Assert.Equal(69.6m, Say(await Koyum(c), "yiyecek"));                   // 8 × (1 + 2 × 0,10) × sürü 1
    }

    [Fact]
    public async Task Kesif_halk_oylamasiyla_secilir_puan_ve_on_kosul_ister_gelisim_verir()
    {
        var (c, _, odaId, sef) = await Koy("tasusta");
        Assert.Equal(HttpStatusCode.Conflict, (await c.Gonder("/api/kesif-oylama/ac")).StatusCode);                          // 10 puan: hiçbir keşfe yetmez
        await Duzenle(odaId, o => o.KesifPuani = 100);
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/kesif-oylama/ac")).StatusCode);                                // taş ustası açabilir
        Assert.Equal(HttpStatusCode.Conflict, (await sef.Gonder("/api/kesif-oylama/ac")).StatusCode);                        // zaten açık
        Assert.Equal(HttpStatusCode.BadRequest, (await c.Gonder("/api/kesif-oylama/oy", new { tur = "tarim" })).StatusCode); // ön koşul (çömlek) yok: seçenekte değil
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/kesif-oylama/oy", new { tur = "comlek" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/kesif-oylama/oy", new { tur = "comlek" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await sef.Gonder("/api/kesif-oylama/oy", new { tur = "comlek" })).StatusCode);   // bir oy
        uyg.Saat.Advance(TimeSpan.FromHours(25));
        var k = await Koyum(c);
        Assert.Equal(80, Say(k, "kesifPuani"));
        Assert.Equal(15, k.GetProperty("gelisim").GetInt32());
        Assert.Contains("comlek", k.GetProperty("kesifler").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/kesif-oylama/ac")).StatusCode);                              // şimdi tarım seçilebilir
        var sec = (await (await sef.GetAsync("/api/koy")).Json()).GetProperty("kesifOylamasi").GetProperty("secenekler").EnumerateArray().Select(x => x.GetProperty("tur").GetString()).ToArray();
        Assert.Contains("tarim", sec); Assert.DoesNotContain("comlek", sec);
    }

    [Fact]
    public async Task Kesif_oylamasini_yalniz_sef_ya_da_tas_ustasi_acar()
    {
        var (c, _, odaId, _) = await Koy("avci");
        await Duzenle(odaId, o => o.KesifPuani = 100);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.Gonder("/api/kesif-oylama/ac")).StatusCode);
    }

    [Fact]
    public async Task Sartlar_saglaninca_cag_kendiliginden_atlanir_tarih_beklenmez()
    {
        var (c, _, odaId, sef) = await Koy("oduncu");
        await Duzenle(odaId, o => { o.Kesifler = ["mizrak", "comlek", "evcil", "tarim"]; o.GelisimPuani = 299; o.UretimSayaci = 0; });
        await Koyum(c);
        await c.Gonder("/api/gorev/basla", new { kod = "odun_topla" });
        uyg.Saat.Advance(TimeSpan.FromHours(1)); await c.Gonder("/api/gorev/topla");   // üretim + görev katkısı → 300 puan
        var k = await Koyum(c);
        Assert.Equal(300, k.GetProperty("gelisim").GetInt32());
        Assert.Equal("cag1", k.GetProperty("cag").GetString());                       // gelişim tamam ama ticaret, ittifak, katılım… yok: atlamaz
        await CagHazirla(odaId);                                                       // diğer koşullar da sağlanır
        Assert.Equal("cag2", (await Koyum(c)).GetProperty("cag").GetString());        // hemen, bir sonraki bakışta: yıl sonu ya da tarih beklenmez
        var kronik = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("kronik").EnumerateArray().Select(x => x.GetProperty("metin").GetString()).ToArray();
        Assert.Contains(kronik, m => m!.Contains("yeni bir çağa geçti"));
    }

    [Fact]
    public async Task Sefer_sansa_baglidir_ve_gorev_tarim_kesfi_ister()
    {
        var (c, _, odaId, sef) = await Koy("izci");
        uyg.Zar.Deger = 0.1;   // %20 başarısızlık
        await c.Gonder("/api/gorev/basla", new { kod = "sefer" });
        uyg.Saat.Advance(TimeSpan.FromHours(8));
        var puan = Say(await Koyum(c), "kesifPuani");
        await c.Gonder("/api/gorev/topla");
        Assert.Equal(puan, Say(await Koyum(c), "kesifPuani"));
        uyg.Saat.Advance(TimeSpan.FromHours(24));
        uyg.Zar.Deger = 0.9;
        await c.Gonder("/api/gorev/basla", new { kod = "sefer" });
        uyg.Saat.Advance(TimeSpan.FromHours(8)); await c.Gonder("/api/gorev/topla");
        Assert.Equal(puan + 4, Say(await Koyum(c), "kesifPuani"));

        var (ciftci, _, _, _) = await Koy("toplayici");
        Assert.Equal(HttpStatusCode.Conflict, (await ciftci.Gonder("/api/gorev/basla", new { kod = "tohum_ek" })).StatusCode);
    }

    [Fact]
    public async Task Meslekler_cagla_acilir_sef_henuz_acilmamis_meslegi_veremez()
    {
        var (c, ad, odaId, sef) = await Koy("avci");
        var r = await sef.Gonder("/api/sef/meslek", new { hedef = ad, meslek = "ciftci" });
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("çağ", (await r.Json()).GetProperty("hata").GetString());
        var cag1 = (await (await c.GetAsync("/api/koy")).Json()).GetProperty("meslekler").EnumerateArray().Select(m => m.GetProperty("kod").GetString()).ToArray();
        Assert.DoesNotContain("ciftci", cag1); Assert.Contains("asker", cag1);

        await Duzenle(odaId, o => { o.Cag = "cag2"; });
        using (var k = uyg.Services.CreateScope())   // meslek değişim beklemesini aş
        {
            var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
            foreach (var oy in db.Oyuncular.Where(x => x.OdaId == odaId)) oy.MeslekDegisimi = null;
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/meslek", new { hedef = ad, meslek = "ciftci" })).StatusCode);
        var cag2 = (await (await c.GetAsync("/api/koy")).Json()).GetProperty("meslekler").EnumerateArray().Select(m => m.GetProperty("kod").GetString()).ToArray();
        Assert.Contains("ciftci", cag2); Assert.Contains("comlekci", cag2); Assert.Contains("dokumaci", cag2);
    }

    [Fact]
    public async Task Yeni_cag_meslekleri_kendi_gorevlerine_sahiptir()
    {
        var (c, ad, odaId, sef) = await Koy("avci");
        await Duzenle(odaId, o => { o.Cag = "cag2"; o.Odun = 50; o.Ot = 5; o.Kesifler = ["comlek", "tarim", "mizrak", "evcil"]; });
        using (var k = uyg.Services.CreateScope())
        {
            var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
            foreach (var oy in db.Oyuncular.Where(x => x.OdaId == odaId)) oy.MeslekDegisimi = null;
            await db.SaveChangesAsync();
        }
        await sef.Gonder("/api/sef/meslek", new { hedef = ad, meslek = "ciftci" });
        var gorevler = (await (await c.GetAsync("/api/koy")).Json()).GetProperty("gorevler").EnumerateArray().Select(g => g.GetProperty("kod").GetString()).ToArray();
        Assert.Equal(new[] { "tarla_sur", "hasat" }, gorevler.Take(2));
        Assert.DoesNotContain("kucuk_av", gorevler);
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/gorev/basla", new { kod = "hasat" })).StatusCode);
        uyg.Saat.Advance(TimeSpan.FromHours(8)); await c.Gonder("/api/gorev/topla");
        Assert.Equal(80, Say(await Koyum(c), "yiyecek"));                        // 50 + 30
    }

    [Fact]
    public async Task Sef_uretim_meslegi_edinemez_sef_ve_elciler_diplomasiyle_ilgilenir()
    {
        var (c, ad, _, sef) = await Koy("avci");
        var sefAd = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("sef").GetString();
        var r = await sef.Gonder("/api/sef/meslek", new { hedef = sefAd, meslek = "avci" });
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("diplomasi", (await r.Json()).GetProperty("hata").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await sef.Gonder("/api/gorev/basla", new { kod = "kucuk_av" })).StatusCode);
        var gorevler = (await (await sef.GetAsync("/api/koy")).Json()).GetProperty("gorevler").EnumerateArray().Select(g => g.GetProperty("kod").GetString()).ToArray();
        Assert.Empty(gorevler);                                                      // şefin görev çubuğu yoktur
        Assert.Equal(HttpStatusCode.NotFound, (await sef.Gonder("/api/gorev/basla", new { kod = "danisma" })).StatusCode);
        var uyeler = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("uyeler").EnumerateArray();
        Assert.Contains(uyeler, u => u.GetProperty("sef").GetBoolean() && u.GetProperty("meslek").GetString() == "sef");
    }

    [Fact]
    public async Task Sef_diplomasi_puanini_oylama_acinca_ve_toplanti_yapinca_otomatik_kazanir_elci_gorevle()
    {
        var (elci, _, odaId, sef) = await Koy("elci");
        Assert.Equal(new[] { "elcilik", "elci_muzakere" }, (await (await elci.GetAsync("/api/koy")).Json()).GetProperty("gorevler").EnumerateArray().Select(g => g.GetProperty("kod").GetString()).Take(2).ToArray());
        Assert.Equal(0, Say(await Koyum(sef), "diplomasi"));
        Assert.Equal(HttpStatusCode.Forbidden, (await elci.Gonder("/api/sef/toplanti")).StatusCode);
        await sef.Gonder("/api/bina-oylama/ac");                                    // oylamayı şef açınca danışma kurulu sayılır
        Assert.Equal(2, Say(await Koyum(sef), "diplomasi"));
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/toplanti")).StatusCode);
        Assert.Equal(8, Say(await Koyum(sef), "diplomasi"));                        // + müzakere toplantısı
        var tekrar = await sef.Gonder("/api/sef/toplanti");
        Assert.Equal(HttpStatusCode.Conflict, tekrar.StatusCode);
        Assert.Contains("beklenmeli", (await tekrar.Json()).GetProperty("hata").GetString());
        uyg.Saat.Advance(TimeSpan.FromHours(9));
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/toplanti")).StatusCode);
        await elci.Gonder("/api/gorev/basla", new { kod = "elcilik" });
        uyg.Saat.Advance(TimeSpan.FromHours(4)); await elci.Gonder("/api/gorev/topla");
        Assert.Equal(17, Say(await Koyum(sef), "diplomasi"));                       // 8 + 6 + 3
    }

    [Fact]
    public async Task Sef_tum_ekibe_gorev_verir_yedi_saat_arayla_ve_yalniz_sef()
    {
        var (avci, _, odaId, sef) = await Koy("avci");
        Assert.Equal(HttpStatusCode.Forbidden, (await avci.Gonder("/api/sef/ekip-gorevi")).StatusCode);
        var once = await Koyum(sef);
        Assert.True(once.GetProperty("ekipEmriHazir").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, (await sef.Gonder("/api/sef/ekip-gorevi")).StatusCode);   // şef görev seçmediyse kendiliğinden görev verilmez
        Assert.Equal(JsonValueKind.Null, (await (await avci.GetAsync("/api/koy")).Json()).GetProperty("acikGorev").ValueKind);
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/ekip-gorevi", AvciSecimi)).StatusCode);
        var k = await (await avci.GetAsync("/api/koy")).Json();
        Assert.Equal("kucuk_av", k.GetProperty("acikGorev").GetProperty("kod").GetString());   // mesleğinin ilk görevi başladı
        Assert.False((await Koyum(sef)).GetProperty("ekipEmriHazir").GetBoolean());
        var tekrar = await sef.Gonder("/api/sef/ekip-gorevi");
        Assert.Equal(HttpStatusCode.Conflict, tekrar.StatusCode);
        Assert.Contains("beklenmeli", (await tekrar.Json()).GetProperty("hata").GetString());
        uyg.Saat.Advance(TimeSpan.FromHours(7).Add(TimeSpan.FromMinutes(1)));
        await avci.Gonder("/api/gorev/topla");
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/ekip-gorevi", AvciSecimi)).StatusCode);   // 7 saat sonra yeniden
    }

    // ---------- üye deneyimi: ustalık, köy ihtiyaçları, katkı, mini oyun ----------
    async Task Yap(HttpClient c, string kod, double saat)
    {
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/gorev/basla", new { kod })).StatusCode);
        uyg.Saat.Advance(TimeSpan.FromHours(saat + 0.1));
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/gorev/topla")).StatusCode);
        uyg.Saat.Advance(TimeSpan.FromHours(25));                                   // günlük hak yenilensin
    }

    [Fact]
    public async Task Ustalik_gorev_yaptikca_artar_seviye_unvan_ve_yeni_gorev_acar()
    {
        var (c, _, _, _) = await Koy("avci");
        var ilk = (await (await c.GetAsync("/api/koy")).Json()).GetProperty("ben").GetProperty("ustalik");
        Assert.Equal(1, ilk.GetProperty("seviye").GetInt32()); Assert.Equal("Çırak Avcı", ilk.GetProperty("unvan").GetString());
        for (var i = 0; i < 5; i++) await Yap(c, "kucuk_av", 1);                      // 5 puan: 2. seviye
        var son = (await (await c.GetAsync("/api/koy")).Json()).GetProperty("ben").GetProperty("ustalik");
        Assert.Equal(2, son.GetProperty("seviye").GetInt32()); Assert.Equal("Yetenekli Avcı", son.GetProperty("unvan").GetString());
        var buyuk = (await (await c.GetAsync("/api/koy")).Json()).GetProperty("gorevler").EnumerateArray().Single(g => g.GetProperty("kod").GetString() == "buyuk_av");
        Assert.NotEqual(JsonValueKind.Null, buyuk.GetProperty("kilit").ValueKind);   // 3. seviye ve mızrak keşfi gerekir
        Assert.Equal(HttpStatusCode.Conflict, (await c.Gonder("/api/gorev/basla", new { kod = "buyuk_av" })).StatusCode);
    }

    [Fact]
    public async Task Ustalik_seviye_gerektiren_gorev_seviyeyle_acilir()
    {
        var (c, ad, odaId, _) = await Koy("avci");
        using (var k = uyg.Services.CreateScope())
        {
            var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
            (await db.Oyuncular.SingleAsync(o => o.Kullanici!.UserName == ad)).Ustalik = 30;       // 4. seviye
            (await db.Odalar.SingleAsync(o => o.Id == odaId)).Kesifler = ["mizrak"];
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/gorev/basla", new { kod = "buyuk_av" })).StatusCode);
    }

    [Fact]
    public async Task Yiyecek_azalinca_acil_cagri_cikar_ve_ilgili_gorev_cift_odul_verir()
    {
        var (c, _, odaId, _) = await Koy("avci");
        Assert.Empty((await (await c.GetAsync("/api/koy")).Json()).GetProperty("cagrilar").EnumerateArray());
        await Duzenle(odaId, o => o.Yiyecek = 10);
        var kk = await (await c.GetAsync("/api/koy")).Json();
        Assert.Equal("yiyecek", kk.GetProperty("cagrilar").EnumerateArray().Single().GetProperty("tur").GetString());
        Assert.True(kk.GetProperty("gorevler").EnumerateArray().Single(g => g.GetProperty("kod").GetString() == "kucuk_av").GetProperty("cagri").GetBoolean());
        await c.Gonder("/api/gorev/basla", new { kod = "kucuk_av" });
        uyg.Saat.Advance(TimeSpan.FromHours(1.1)); await c.Gonder("/api/gorev/topla");
        Assert.InRange(Say(await Koyum(c), "yiyecek"), 25m, 27m);                     // 10 + 8×2 (çağrı çarpanı)
    }

    [Fact]
    public async Task Katki_listesi_son_yedi_gunun_tamamlanan_gorevlerini_sayar()
    {
        var (c, ad, _, sef) = await Koy("avci");
        await Yap(c, "kucuk_av", 1);
        uyg.Saat.Advance(TimeSpan.FromDays(0));
        var liste = (await (await sef.GetAsync("/api/koy")).Json()).GetProperty("katki").EnumerateArray().ToArray();
        Assert.Equal(ad, liste.Single().GetProperty("ad").GetString()); Assert.Equal(1, liste.Single().GetProperty("sayi").GetInt32());
        uyg.Saat.Advance(TimeSpan.FromDays(8));
        Assert.Empty((await (await sef.GetAsync("/api/koy")).Json()).GetProperty("katki").EnumerateArray());
    }

    [Fact]
    public async Task Mini_oyun_skoru_bonus_verir_bir_kez_ve_yalniz_destekleyen_meslekte()
    {
        var (c, _, _, _) = await Koy("avci");
        Assert.Equal(HttpStatusCode.Conflict, (await c.Gonder("/api/gorev/mini", new { skor = 100 })).StatusCode);   // açık görev yok
        await c.Gonder("/api/gorev/basla", new { kod = "kucuk_av" });
        Assert.Equal(HttpStatusCode.Conflict, (await c.Gonder("/api/gorev/mini", new { skor = 100 })).StatusCode);     // görevden hemen sonra: mini oyun oynanamayacak kadar erken
        uyg.Saat.Advance(TimeSpan.FromSeconds(12));
        Assert.Equal(HttpStatusCode.BadRequest, (await c.Gonder("/api/gorev/mini", new { skor = 101 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/gorev/mini", new { skor = 100 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.Gonder("/api/gorev/mini", new { skor = 100 })).StatusCode);     // ikinci kez yok
        uyg.Saat.Advance(TimeSpan.FromHours(1.1)); await c.Gonder("/api/gorev/topla");
        Assert.InRange(Say(await Koyum(c), "yiyecek"), 59.5m, 60.5m);                 // 50 + 8×1,25
        var (s, _, _, _) = await Koy("sifaci");
        await s.Gonder("/api/gorev/basla", new { kod = "ot_topla" });
        uyg.Saat.Advance(TimeSpan.FromSeconds(12));
        Assert.Equal(HttpStatusCode.OK, (await s.Gonder("/api/gorev/mini", new { skor = 50 })).StatusCode);            // şifacının da mini oyunu var
    }

    [Fact]
    public void Her_meslegin_bir_mini_oyunu_vardir()
    {
        var eksik = Dunya20.Veri.Meslekler.Katalog.Select(m => m.Kod).Where(k => !Dunya20.Oyun.MiniOyunlar.Turler.ContainsKey(k)).ToList();
        Assert.True(eksik.Count == 0, "Mini oyunu olmayan meslekler: " + string.Join(", ", eksik));
        Assert.All(Dunya20.Oyun.MiniOyunlar.Turler.Values, t => Assert.Contains(t, new[] { "nisan", "ritim", "toplama" }));
    }

    [Fact]
    public async Task Meslek_degisince_eski_mesleginin_acik_gorevi_toplanir_ama_yeni_mesleke_ustalik_yazmaz()
    {
        var (c, ad, _, _) = await Koy("avci");
        await c.Gonder("/api/gorev/basla", new { kod = "kucuk_av" });
        using (var k = uyg.Services.CreateScope())          // şef mesleği değiştirmiş gibi
        {
            var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
            (await db.Oyuncular.SingleAsync(o => o.Kullanici!.UserName == ad)).Meslek = "oduncu";
            await db.SaveChangesAsync();
        }
        uyg.Saat.Advance(TimeSpan.FromHours(1.1));
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/gorev/topla")).StatusCode);     // başlattığı iş yine de tamamlanır
        var u = (await (await c.GetAsync("/api/koy")).Json()).GetProperty("ben").GetProperty("ustalik");
        Assert.Equal(0, u.GetProperty("puan").GetInt32());                                     // avcı puanı oduncuya geçmez
    }

    // ---------- güvenlik ve tutarlılık denetimi ----------
    async Task<int> AcikGorevSayisi(string ad)
    {
        using var k = uyg.Services.CreateScope();
        var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
        return await db.Gorevler.CountAsync(g => !g.Toplandi && db.Users.Any(u => u.Id == g.OyuncuId && u.UserName == ad));
    }

    [Fact]
    public async Task Odadan_atilan_ya_da_ayrilanin_acik_gorevi_silinir_eski_odaya_odul_yazamaz()
    {
        var (c, ad, odaId, sef) = await Koy("avci");
        await c.Gonder("/api/gorev/basla", new { kod = "kucuk_av" });
        Assert.Equal(1, await AcikGorevSayisi(ad));
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/cikar", new { hedef = ad })).StatusCode);
        Assert.Equal(0, await AcikGorevSayisi(ad));
        uyg.Saat.Advance(TimeSpan.FromHours(2));
        Assert.NotEqual(HttpStatusCode.OK, (await c.Gonder("/api/gorev/topla")).StatusCode);
        Assert.Equal(50, Say(await Koyum(sef), "yiyecek"));                           // atılan kişi ambara bir şey ekleyemedi

        var (c2, ad2, _, _) = await Koy("oduncu");                                      // gönüllü ayrılma da aynı
        await c2.Gonder("/api/gorev/basla", new { kod = "odun_topla" });
        Assert.Equal(HttpStatusCode.OK, (await c2.Gonder("/api/oda/ayril")).StatusCode);
        Assert.Equal(0, await AcikGorevSayisi(ad2));
    }

    [Fact]
    public async Task Toplama_odaya_uye_olmayan_kisiyi_reddeder_satir_kalmis_olsa_bile()
    {
        var (c, ad, odaId, sef) = await Koy("avci");
        await c.Gonder("/api/gorev/basla", new { kod = "kucuk_av" });
        using (var k = uyg.Services.CreateScope())             // eski veriden kalmış gibi: üyelik yok, görev satırı var
        {
            var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
            (await db.Oyuncular.SingleAsync(o => o.Kullanici!.UserName == ad)).OdaId = null;
            await db.SaveChangesAsync();
        }
        uyg.Saat.Advance(TimeSpan.FromHours(2));
        Assert.NotEqual(HttpStatusCode.OK, (await c.Gonder("/api/gorev/topla")).StatusCode);
        Assert.Equal(50, Say(await Koyum(sef), "yiyecek"));
    }

    [Fact]
    public async Task Cok_buyuk_govde_ve_cok_uzun_sifre_reddedilir()
    {
        var (c, _, _, sef) = await Koy("avci");
        var dev = new StringContent("{\"secimler\":{\"a\":\"" + new string('x', 200_000) + "\"}}", System.Text.Encoding.UTF8, "application/json");
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await sef.PostAsync("/api/sef/ekip-gorevi", dev)).StatusCode);
        var uzun = await c.Gonder("/api/sifre", new { eskiSifre = "x", yeniSifre = new string('a', 500) });
        Assert.Equal(HttpStatusCode.BadRequest, uzun.StatusCode);
        var cok = Enumerable.Range(0, 60).ToDictionary(i => "meslek" + i, _ => "kucuk_av");
        Assert.Equal(HttpStatusCode.BadRequest, (await sef.Gonder("/api/sef/ekip-gorevi", new { secimler = cok })).StatusCode);
    }

    [Fact]
    public async Task Sefin_verdigi_gorev_isaretlenir_kendi_sectigi_isaretlenmez()
    {
        var (c, _, _, sef) = await Koy("avci");
        await c.Gonder("/api/gorev/basla", new { kod = "kucuk_av" });
        Assert.False((await (await c.GetAsync("/api/koy")).Json()).GetProperty("acikGorev").GetProperty("sefVerdi").GetBoolean());
        uyg.Saat.Advance(TimeSpan.FromHours(1.1)); await c.Gonder("/api/gorev/topla");
        uyg.Saat.Advance(TimeSpan.FromHours(25));
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/ekip-gorevi", AvciSecimi)).StatusCode);
        Assert.True((await (await c.GetAsync("/api/koy")).Json()).GetProperty("acikGorev").GetProperty("sefVerdi").GetBoolean());
    }

    // ---------- yıl kapanışı ----------
    [Fact]
    public async Task Yil_dolunca_kisi_basi_yiyecek_ve_odun_tuketilir_yil_ilerler_rapor_yazilir()
    {
        var (c, _, odaId, sef) = await Koy("avci");
        await Duzenle(odaId, o => { o.Yiyecek = 100; o.Odun = 30; o.Barinak = 2; o.Kesifler = ["comlek"]; });
        await Koyum(c);                                                              // yıl sayacı başlar
        uyg.Saat.Advance(TimeSpan.FromHours(100));
        var once = await Koyum(c);
        Assert.Equal(1, once.GetProperty("yil").GetInt32()); Assert.Equal(100, Say(once, "yiyecek"));   // yıl henüz dolmadı
        uyg.Saat.Advance(TimeSpan.FromHours(70));
        var sonra = await Koyum(c);
        Assert.Equal(2, sonra.GetProperty("yil").GetInt32());
        Assert.Equal(50, Say(sonra, "yiyecek"));                                      // 100 − 2 kişi × 25
        Assert.Equal(14, Say(sonra, "odun"));                                         // 30 − 2 kişi × 8
        Assert.Equal(75, Say(sonra, "moral"));                                        // 70 + 3 (stok rahat) + 2 (ateş yeterli); barınak yeter
        var kronik = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("kronik").EnumerateArray().Select(k => k.GetProperty("metin").GetString()).ToArray();
        Assert.Contains(kronik, m => m!.Contains("1. yıl kapandı"));
    }

    [Fact]
    public async Task Kitlikta_yiyecek_sifirlanir_ve_moral_duser()
    {
        var (c, _, odaId, _) = await Koy("avci");
        await Duzenle(odaId, o => { o.Yiyecek = 10; o.Odun = 5; o.Moral = 70; o.Barinak = 2; });
        await Koyum(c);
        uyg.Saat.Advance(TimeSpan.FromHours(170));
        var k = await Koyum(c);
        Assert.Equal(0, Say(k, "yiyecek"));
        Assert.Equal(50, Say(k, "moral"));                                            // 70 − 12 (açlık) − 6 (ateş yetersiz) − 2 (bir kayıp)
    }

    [Fact]
    public async Task Gecikmis_yillar_ziyaret_edilince_hepsi_islenir()
    {
        var (c, _, odaId, _) = await Koy("avci");
        await Duzenle(odaId, o => { o.Yiyecek = 1000; o.Odun = 1000; o.Kesifler = ["comlek"]; });
        await Koyum(c);
        uyg.Saat.Advance(TimeSpan.FromDays(25));                                      // oturum çerezi 30 gün; 25 gün = 3 gecikmiş yıl
        var k = await Koyum(c);
        Assert.Equal(4, k.GetProperty("yil").GetInt32());                             // 1 + 3 gecikmiş yıl
        Assert.Equal(1000 - 3 * 50, Say(k, "yiyecek"));
    }

    // ---------- ölüm, ata ruhu, doğum, gizli olaylar ----------
    static async Task<JsonElement[]> Uyeler(HttpClient c) => (await (await c.GetAsync("/api/koy")).Json()).GetProperty("uyeler").EnumerateArray().ToArray();
    static string Durumu(JsonElement[] l, string ad) => l.Single(u => u.GetProperty("ad").GetString() == ad).GetProperty("durum").GetString()!;

    [Fact]
    public async Task Kitlik_olum_getirir_ata_ruhu_gorev_yapamaz_ertesi_yil_yeni_doguan_doner()
    {
        var (c, ad, odaId, sef) = await Koy("avci");
        await Duzenle(odaId, o => { o.Yiyecek = 0; o.Odun = 100; });
        await Koyum(c);
        uyg.Saat.Advance(TimeSpan.FromHours(170));
        await Koyum(c);                                                                // yıl kapanır: 50 açlık / 50 = 1 kayıp
        var l = await Uyeler(sef);
        Assert.Equal("ata", Durumu(l, ad));
        Assert.Equal("yasiyor", l.Single(u => u.GetProperty("meslek").GetString() == "sef").GetProperty("durum").GetString());   // şef ölmez
        var r = await c.Gonder("/api/gorev/basla", new { kod = "kucuk_av" });
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode); Assert.Contains("Ata", (await r.Json()).GetProperty("hata").GetString());
        await Duzenle(odaId, o => { o.Yiyecek = 500; o.Odun = 500; });
        uyg.Saat.Advance(TimeSpan.FromHours(170));
        await Koyum(c);                                                                // ertesi yıl doğum
        l = await Uyeler(sef);
        Assert.Equal("yasiyor", Durumu(l, ad));
        Assert.Equal("cirak", l.Single(u => u.GetProperty("ad").GetString() == ad).GetProperty("meslek").GetString());   // şef yeniden meslek verir
    }

    [Fact]
    public async Task Ata_ruhu_oy_veremez()
    {
        var (c, ad, odaId, sef) = await Koy("avci");
        await sef.Gonder("/api/bina-oylama/ac");
        using (var k = uyg.Services.CreateScope())
        {
            var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
            (await db.Oyuncular.SingleAsync(o => o.Kullanici!.UserName == ad)).Durum = "ata";
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await c.Gonder("/api/bina-oylama/oy", new { tur = "ambar" })).StatusCode);
        // sohbet SignalR üzerinden; SohbetKurallari durum denetlemez, yani ata ruhu yazabilir (SohbetTestleri kapsar)
    }

    [Fact]
    public async Task Gizli_olay_sert_kis_3_yilinda_odun_tuketimini_artirir_ve_olasilik_gorunur()
    {
        var (c, _, odaId, _) = await Koy("avci");
        uyg.Zar.Deger = 0.0;                                                           // her olay çıksın
        try
        {
            await Duzenle(odaId, o => { o.Yil = 3; o.Odun = 100; o.Yiyecek = 500; });
            var ilk = await (await c.GetAsync("/api/koy")).Json();
            var olasi = ilk.GetProperty("olasiliklar").EnumerateArray().Select(x => x.GetProperty("ad").GetString()).ToArray();
            Assert.Contains("Sert kış", olasi);                                          // olasılık söylenir
            Assert.False(ilk.GetProperty("oda").TryGetProperty("sertKis", out _));       // sonuç söylenmez
            uyg.Saat.Advance(TimeSpan.FromHours(170));
            var k = await Koyum(c);
            Assert.Equal(4, k.GetProperty("yil").GetInt32());
            Assert.Equal(100 - 25.6m, Say(k, "odun"));                                    // 2 kişi × 8 × 1,6
        }
        finally { uyg.Zar.Deger = 0.9; }
    }

    [Fact]
    public async Task Salgin_8_yilinda_hasta_yapar_sifaci_tedavi_eder_tedavisiz_hasta_olur()
    {
        var (sifaci, sad, odaId, sef) = await Koy("sifaci");
        var (uye, uad, _) = await Yardim.Uye(uyg);
        var oda = await (await sef.GetAsync("/api/oda")).Json();
        await uye.Gonder("/api/oda/katil", new { kod = oda.GetProperty("davetKodu").GetString() });
        await sef.Gonder("/api/sef/meslek", new { hedef = uad, meslek = "avci" });
        uyg.Zar.Deger = 0.0;
        try
        {
            await Duzenle(odaId, o => { o.Yil = 8; o.Yiyecek = 900; o.Odun = 900; o.Barinak = 3; });
            await Koyum(sef);
            uyg.Saat.Advance(TimeSpan.FromHours(170));
            await Koyum(sef);
            var l = await Uyeler(sef);
            var hasta = l.Where(u => u.GetProperty("durum").GetString() == "hasta").ToArray();
            Assert.Single(hasta);                                                          // 2 üyenin %25'i = 1 kişi (yukarı yuvarlanır)
            var hastaAd = hasta[0].GetProperty("ad").GetString()!;
            var hastaIstemci = hastaAd == uad ? uye : sifaci;
            Assert.Equal(HttpStatusCode.Conflict, (await hastaIstemci.Gonder("/api/gorev/basla", new { kod = hastaAd == uad ? "kucuk_av" : "ot_topla" })).StatusCode);
            if (hastaAd == uad)                                                            // şifacı "yara sar" görevini yapınca hasta iyileşir
            {
                await sifaci.Gonder("/api/gorev/basla", new { kod = "yara_sar" });
                await Duzenle(odaId, o => o.Ot = 50);
                uyg.Saat.Advance(TimeSpan.FromHours(4.1)); Assert.Equal(HttpStatusCode.OK, (await sifaci.Gonder("/api/gorev/topla")).StatusCode);
                Assert.Equal("yasiyor", Durumu(await Uyeler(sef), uad));
            }
        }
        finally { uyg.Zar.Deger = 0.9; }
    }

    // ---------- çağlar ve ileri meslekler ----------
    [Fact]
    public async Task Cag_esigi_ve_kesif_tamsa_Tunc_Cagina_gecilir_yeni_meslekler_acilir()
    {
        var (c, _, odaId, sef) = await Koy("cirak");
        await Duzenle(odaId, o => { o.Cag = "cag2"; o.GelisimPuani = 650; o.Kesifler = ["tarim", "evcil", "comlek", "mizrak", "kerpic", "maden"]; });
        var once = await sef.Gonder("/api/sef/meslek", new { hedef = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("uyeler").EnumerateArray().Single(u => !u.GetProperty("sef").GetBoolean()).GetProperty("ad").GetString(), meslek = "madenci" });
        Assert.Equal(HttpStatusCode.Conflict, once.StatusCode); Assert.Contains("henüz açılmadı", (await once.Json()).GetProperty("hata").GetString());
        await Duzenle(odaId, o => { o.GelisimPuani = 700; o.Kesifler = [.. o.Kesifler, "tunc"]; });
        await CagHazirla(odaId);
        var k = await Koyum(c);                                                       // şartlar sağlandı: çağ kendiliğinden atlar
        Assert.Equal("cag3", k.GetProperty("cag").GetString());
        Assert.Equal("Tunç Çağı", k.GetProperty("cagAdi").GetString());
        var ad = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("uyeler").EnumerateArray().Single(u => !u.GetProperty("sef").GetBoolean()).GetProperty("ad").GetString();
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/meslek", new { hedef = ad, meslek = "tuccar" })).StatusCode);
        var gorevler = (await (await c.GetAsync("/api/koy")).Json()).GetProperty("gorevler").EnumerateArray().Select(g => g.GetProperty("kod").GetString()).ToArray();
        Assert.Equal(new[] { "pazar_kur", "kervan_hazirla", "uzak_ticaret" }, gorevler);
        await c.Gonder("/api/gorev/basla", new { kod = "pazar_kur" });
        uyg.Saat.Advance(TimeSpan.FromHours(2.1)); await c.Gonder("/api/gorev/topla");
        Assert.Equal(4, Say(await Koyum(c), "hazine"));                              // tüccar hazine kazanır
    }

    [Fact]
    public async Task Cag_esigi_tamam_ama_kesif_eksikse_cag_atlanmaz()
    {
        var (c, _, odaId, _) = await Koy("avci");
        await Duzenle(odaId, o => { o.Cag = "cag2"; o.GelisimPuani = 900; o.Kesifler = ["tarim", "evcil"]; });   // tunç keşfi yok
        await CagHazirla(odaId);
        Assert.Equal("cag2", (await Koyum(c)).GetProperty("cag").GetString());      // keşif eksik: şartlar sağlanmıyor
    }

    [Fact]
    public async Task Gunumuz_mesleklerinden_doktor_hastalari_iyilestirir()
    {
        var (c, ad, odaId, sef) = await Koy("cirak");
        var (hasta, hastaAd, _) = await Yardim.Uye(uyg);
        await hasta.Gonder("/api/oda/katil", new { kod = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("davetKodu").GetString() });
        await Duzenle(odaId, o => { o.Cag = "cag8"; o.Ot = 0; });
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/meslek", new { hedef = ad, meslek = "doktor" })).StatusCode);
        using (var k = uyg.Services.CreateScope())
        {
            var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
            (await db.Oyuncular.SingleAsync(o => o.Kullanici!.UserName == hastaAd)).Durum = "hasta";
            await db.SaveChangesAsync();
        }
        await c.Gonder("/api/gorev/basla", new { kod = "hasta_bak" });
        uyg.Saat.Advance(TimeSpan.FromHours(4.1)); Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/gorev/topla")).StatusCode);
        Assert.Equal("yasiyor", Durumu(await Uyeler(sef), hastaAd));
    }

    // ---------- sur ----------
    [Fact]
    public async Task Sur_binasi_ilk_cagdan_itibaren_oylamada_cikar_kesif_gerekmez()
    {
        var (c, _, odaId, sef) = await Koy("insaatci");
        Assert.Contains((await (await sef.GetAsync("/api/koy")).Json()).GetProperty("binalar").EnumerateArray(), b => b.GetProperty("tur").GetString() == "sur" && b.GetProperty("seviye").GetInt32() == 0);
        await sef.Gonder("/api/bina-oylama/ac");
        var secenekler = (await (await sef.GetAsync("/api/koy")).Json()).GetProperty("binaOylamasi").GetProperty("secenekler").EnumerateArray().Select(x => x.GetProperty("tur").GetString()).ToArray();
        Assert.Contains("sur", secenekler);                                              // ilk çağda da seçilebilir (hafif taş set)
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/bina-oylama/oy", new { tur = "sur" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/bina-oylama/oy", new { tur = "sur" })).StatusCode);
        uyg.Saat.Advance(TimeSpan.FromHours(25));
        Assert.Equal("sur", (await Koyum(c)).GetProperty("yukseltHedefi").GetString());   // kazanan emir olur
    }

    [Fact]
    public async Task Cag_atlamak_icin_yillik_uretim_gerekir_eksikse_kronikte_sebep_yazar_sonra_kendiliginden_atlar()
    {
        var (c, _, odaId, sef) = await Koy("oduncu");
        await Duzenle(odaId, o => { o.Kesifler = ["mizrak", "comlek", "evcil", "tarim"]; o.GelisimPuani = 400; });
        await CagHazirla(odaId); await Duzenle(odaId, o => o.YilUretimi = 0);
        Assert.Equal("cag1", (await Koyum(c)).GetProperty("cag").GetString());       // gelişim ve keşif tamam ama üretim yok
        uyg.Saat.Advance(TimeSpan.FromHours(170)); await Koyum(c);                    // yıl kapanışı eksiği kronige yazar
        var kronik = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("kronik").EnumerateArray().Select(x => x.GetProperty("metin").GetString()).ToArray();
        Assert.Contains(kronik, m => m!.Contains("çağ atlamak için") && m.Contains("üretim"));
        await CagHazirla(odaId);
        Assert.Equal("cag2", (await Koyum(c)).GetProperty("cag").GetString());      // üretim yetince hemen geçti
    }

    [Theory]
    [InlineData("katilim", "görev katılımı")]
    [InlineData("gelisim", "gelişim eylemi")]
    [InlineData("takas", "ticaret")]
    [InlineData("ittifak", "ittifak")]
    [InlineData("moral", "moral")]
    public async Task Tek_bir_kosul_eksikse_cag_atlanmaz_ve_kronikte_yazar(string bozulan, string beklenenMetin)
    {
        var (c, _, odaId, sef) = await Koy("oduncu");
        var (u2, u2ad, _) = await Yardim.Uye(uyg);                                       // başka kabile: ticaret için komşu var
        await u2.Gonder("/api/oda", new { ad = "Komşu " + u2ad });
        await Duzenle(odaId, o => { o.Kesifler = ["mizrak", "comlek", "evcil", "tarim"]; o.GelisimPuani = 400; });
        await CagHazirla(odaId);
        await Duzenle(odaId, o => { switch (bozulan) { case "gelisim": o.YilGelisimEylemi = 0; break; case "takas": o.YilTakas = 0; break; case "moral": o.Moral = 20; o.Yiyecek = 500; o.Odun = 500; break; } });
        if (bozulan == "ittifak") using (var k2 = uyg.Services.CreateScope()) { var d2 = k2.ServiceProvider.GetRequiredService<DunyaDb>(); d2.Ittifaklar.RemoveRange(d2.Ittifaklar.Where(x => x.OdaA == odaId || x.OdaB == odaId)); await d2.SaveChangesAsync(); }
        if (bozulan == "katilim") using (var k = uyg.Services.CreateScope()) { var db = k.ServiceProvider.GetRequiredService<DunyaDb>(); foreach (var p in await db.Oyuncular.Where(x => x.OdaId == odaId).ToListAsync()) p.YilGorev = 0; await db.SaveChangesAsync(); }
        await Koyum(c); uyg.Saat.Advance(TimeSpan.FromHours(170));
        Assert.Equal("cag1", (await Koyum(c)).GetProperty("cag").GetString());
        var kronik = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("kronik").EnumerateArray().Select(x => x.GetProperty("metin").GetString()).ToArray();
        Assert.Contains(kronik, m => m!.Contains("çağ atlamak için eksik") && m.Contains(beklenenMetin, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Savas_ya_da_ordu_gucu_Demir_Cagi_icin_gerekir_ve_gorev_katilimi_kendiliginden_sayilir()
    {
        var (c, _, odaId, sef) = await Koy("oduncu");
        await Duzenle(odaId, o => { o.Cag = "cag3"; o.Kesifler = ["tarim", "tunc", "demir"]; o.GelisimPuani = 1200; });
        await CagHazirla(odaId); await Duzenle(odaId, o => { o.YilSavasi = 0; o.OrduGucu = 0; });
        Assert.Equal("cag3", (await Koyum(c)).GetProperty("cag").GetString());
        uyg.Saat.Advance(TimeSpan.FromHours(170)); await Koyum(c);                    // yıl kapanışı eksiği kronige yazar       // ne savaş ne ordu: Demir Çağı'na geçilmez
        var kronik = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("kronik").EnumerateArray().Select(x => x.GetProperty("metin").GetString()).ToArray();
        Assert.Contains(kronik, m => m!.Contains("savaş") && m.Contains("ordu"));
        await CagHazirla(odaId); await Duzenle(odaId, o => { o.YilSavasi = 0; o.OrduGucu = 50; });   // savaşmadan ama güçlü orduyla
        Assert.Equal("cag4", (await Koyum(c)).GetProperty("cag").GetString());
    }

    [Fact]
    public async Task Gorev_tamamlamak_oyuncunun_yillik_katilim_sayacini_artirir()
    {
        var (c, ad, odaId, _) = await Koy("oduncu");
        await c.Gonder("/api/gorev/basla", new { kod = "odun_topla" }); uyg.Saat.Advance(TimeSpan.FromHours(1.1)); await c.Gonder("/api/gorev/topla");
        using var k = uyg.Services.CreateScope();
        var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
        Assert.Equal(1, (await db.Oyuncular.SingleAsync(o => o.Kullanici!.UserName == ad)).YilGorev);
        Assert.True((await db.Odalar.SingleAsync(o => o.Id == odaId)).YilUretimi > 0);
    }

    [Fact]
    public async Task Bir_cag_atlandiktan_sonra_kisa_bir_sure_gecmeden_bir_sonrakine_gecilmez()
    {
        var (c, _, odaId, _) = await Koy("oduncu");
        var simdi = uyg.Saat.GetUtcNow();
        await Duzenle(odaId, o => { o.Kesifler = ["mizrak", "comlek", "evcil", "tarim"]; o.GelisimPuani = 400; o.SonCagGecisi = simdi; });   // az önce çağ atlanmış sayılır
        await CagHazirla(odaId);
        var h = (await (await c.GetAsync("/api/koy")).Json()).GetProperty("cagHedefi");
        Assert.True(h.GetProperty("bekleme").GetProperty("var").GetBoolean());           // süre yazılmaz, yalnızca "bekleme var" denir
        Assert.Equal("cag1", (await Koyum(c)).GetProperty("cag").GetString());
        uyg.Saat.Advance(TimeSpan.FromHours(25));
        Assert.Equal("cag2", (await Koyum(c)).GetProperty("cag").GetString());
    }

    [Fact]
    public void Komsu_kabile_yoksa_ticaret_ve_ittifak_aranmaz()
    {
        var oda = new Oda { Cag = "cag1", GelisimPuani = 400, Kesifler = ["tarim", "evcil"], YilUretimi = 100000, YilGelisimEylemi = 5, CagYili = 5, Moral = 80 };
        var n = Dunya20.Oyun.KoyKurallari.SonrakiCag(oda)!.Value;
        var yil = TimeSpan.FromDays(7); var simdi = DateTimeOffset.UtcNow;
        var yalniz = Dunya20.Oyun.KoyKurallari.CagEksikleri(oda, n, [50], yil, simdi, komsuVar: false, ittifakVar: false);
        Assert.Empty(yalniz);                                                          // dünyada tek kabile: ticaret/ittifak şartı yok
        var komsulu = Dunya20.Oyun.KoyKurallari.CagEksikleri(oda, n, [50], yil, simdi, komsuVar: true, ittifakVar: false);
        Assert.Contains(komsulu, x => x.Contains("ticaret")); Assert.Contains(komsulu, x => x.Contains("ittifak"));
    }

    [Fact]
    public async Task Koy_ekrani_sonraki_cag_icin_kosul_durumunu_gosterir()
    {
        var (c, _, odaId, _) = await Koy("oduncu");
        await Duzenle(odaId, o => { o.GelisimPuani = 120; o.YilUretimi = 30; o.Kesifler = ["tarim"]; });
        var h = (await (await c.GetAsync("/api/koy")).Json()).GetProperty("cagHedefi");
        Assert.Equal("Cilalı Taş Çağı", h.GetProperty("sonraki").GetProperty("ad").GetString());
        Assert.Equal(120, h.GetProperty("gelisim").GetProperty("mevcut").GetInt32()); Assert.Equal(300, h.GetProperty("gelisim").GetProperty("hedef").GetInt32());
        Assert.Equal(30, h.GetProperty("uretim").GetProperty("mevcut").GetDecimal()); Assert.True(h.GetProperty("uretim").GetProperty("hedef").GetDecimal() > 30);
        var kesifler = h.GetProperty("kesifler").EnumerateArray().ToDictionary(x => x.GetProperty("kod").GetString()!, x => x.GetProperty("yapildi").GetBoolean());
        Assert.True(kesifler["tarim"]); Assert.False(kesifler["evcil"]);
        Assert.False(h.GetProperty("hazir").GetBoolean());
        Assert.False(h.TryGetProperty("yil", out _)); Assert.False(h.TryGetProperty("yilSonu", out _));      // tarih/gün bilgisi verilmez
        Assert.True(h.GetProperty("katilim").GetProperty("hedef").GetInt32() >= 1);
        Assert.True(h.GetProperty("gelisimEylemi").GetProperty("hedef").GetInt32() >= 1);
        Assert.False(h.GetProperty("savasOrdu").GetProperty("gerekli").GetBoolean());            // 2. çağa geçerken savaş/ordu aranmaz
        Assert.True(h.GetProperty("ticaret").GetProperty("gerekli").GetBoolean());               // ticaret ve ittifak ilk çağ geçişinden itibaren aranır (komşu kabile varsa)
        Assert.True(h.GetProperty("ittifak").GetProperty("gerekli").GetBoolean());
        Assert.False(h.GetProperty("ittifak").GetProperty("var").GetBoolean());
    }

    // ---------- çömlek ve yıl raporu ----------
    [Fact]
    public async Task Comlek_yokken_yil_sonunda_artan_yiyecegin_yuzde_40i_bozulur()
    {
        var (c, _, odaId, _) = await Koy("avci");
        await Duzenle(odaId, o => { o.Yiyecek = 100; o.Odun = 100; o.Kesifler = []; });
        await Koyum(c); uyg.Saat.Advance(TimeSpan.FromHours(170));
        Assert.Equal(30, Say(await Koyum(c), "yiyecek"));                              // 100 − 50 tüketim = 50; %40'ı (20) bozulur
        await Duzenle(odaId, o => { o.Yiyecek = 100; o.Odun = 100; o.Kesifler = ["comlek"]; });
        uyg.Saat.Advance(TimeSpan.FromHours(170));
        Assert.Equal(50, Say(await Koyum(c), "yiyecek"));                              // çömlek varsa bozulmaz
    }

    [Fact]
    public async Task Yil_kapaninca_yil_raporu_olusur_son_rapor_endpointten_okunur()
    {
        var (c, _, odaId, _) = await Koy("avci");
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/yil-raporu")).StatusCode);   // henüz yıl kapanmadı
        await Duzenle(odaId, o => { o.Yiyecek = 100; o.Odun = 100; o.Kesifler = []; o.YilUretimi = 55; });
        await Koyum(c); uyg.Saat.Advance(TimeSpan.FromHours(170)); await Koyum(c);
        var r = await (await c.GetAsync("/api/yil-raporu")).Json();
        Assert.Equal(1, r.GetProperty("yil").GetInt32());
        Assert.Equal(50, r.GetProperty("yiyecekTuketim").GetDecimal()); Assert.Equal(16, r.GetProperty("odunTuketim").GetDecimal());
        Assert.Equal(20, r.GetProperty("bozulan").GetDecimal()); Assert.Equal(55, r.GetProperty("uretim").GetDecimal());
        Assert.Equal(0, r.GetProperty("olen").GetInt32()); Assert.False(r.GetProperty("kitlik").GetBoolean());
        Assert.Equal(1, (await (await c.GetAsync("/api/koy")).Json()).GetProperty("sonRapor").GetProperty("yil").GetInt32());
        // başka kabilenin raporu görünmez
        var (d, _, _, _) = await Koy("avci");
        Assert.Equal(HttpStatusCode.NotFound, (await d.GetAsync("/api/yil-raporu")).StatusCode);
    }

    static async Task<JsonElement> Siradaki(HttpClient c) => (await (await c.GetAsync("/api/koy")).Json()).GetProperty("anlik");

    async Task<HttpResponseMessage> AnlikOyna(HttpClient c, int skor, double saniye = 30)
    {
        var kod = (await Siradaki(c)).GetProperty("gorev").GetProperty("kod").GetString();
        var b = await c.Gonder("/api/anlik/basla", new { kod }); Assert.Equal(HttpStatusCode.OK, b.StatusCode);
        var jeton = (await b.Json()).GetProperty("token").GetGuid();
        uyg.Saat.Advance(TimeSpan.FromSeconds(saniye));
        return await c.Gonder("/api/anlik/bitir", new { token = jeton, skor });
    }

    [Fact]
    public async Task Anlik_gorev_zinciri_bekleme_olmadan_oynanir_basarili_olunca_sirdaki_farkli_gorev_acilir()
    {
        var (c, _, _, _) = await Koy("sifaci");
        var ilk = await Siradaki(c);
        Assert.Equal("ot_1", ilk.GetProperty("gorev").GetProperty("kod").GetString()); Assert.Equal(1, ilk.GetProperty("adim").GetInt32()); Assert.Equal(20, ilk.GetProperty("toplam").GetInt32());
        Assert.Equal(HttpStatusCode.Forbidden, (await c.Gonder("/api/anlik/basla", new { kod = "av_1" })).StatusCode);              // başka mesleğin görevi
        Assert.Equal(HttpStatusCode.Conflict, (await c.Gonder("/api/anlik/basla", new { kod = "ot_3" })).StatusCode);                // sıra atlanamaz
        var once = Say(await Koyum(c), "ot");
        var b1 = await c.Gonder("/api/anlik/basla", new { kod = "ot_1" });
        var jeton1 = (await b1.Json()).GetProperty("token").GetGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await c.Gonder("/api/anlik/bitir", new { token = jeton1, skor = 100 })).StatusCode);   // anında bitirme: çok hızlı
        var basarisiz = await AnlikOyna(c, 30);                                                                                         // skor 30: başarısız, aynı görev kalır
        Assert.Equal(HttpStatusCode.OK, basarisiz.StatusCode); Assert.False((await basarisiz.Json()).GetProperty("basari").GetBoolean());
        Assert.Equal("ot_1", (await Siradaki(c)).GetProperty("gorev").GetProperty("kod").GetString());
        var iyi = await AnlikOyna(c, 100);
        Assert.Equal(HttpStatusCode.OK, iyi.StatusCode); Assert.True((await iyi.Json()).GetProperty("basari").GetBoolean());
        var ikinci = await Siradaki(c);
        Assert.Equal("ot_2", ikinci.GetProperty("gorev").GetProperty("kod").GetString()); Assert.Equal(2, ikinci.GetProperty("adim").GetInt32());   // sıradaki, farklı görev
        Assert.True(Say(await Koyum(c), "ot") >= once + 3);                                                                              // bekleme olmadan ödül ambarda
    }

    [Fact]
    public async Task Meslegi_olmayan_cirak_da_anlik_gorev_yapar_ve_gorevler_cagi_ilerletmek_icin_sayilir()
    {
        var (c, _, _, _) = await Koy("cirak");
        var s = await Siradaki(c);
        Assert.Equal("yardim_1", s.GetProperty("gorev").GetProperty("kod").GetString()); Assert.True(s.GetProperty("toplam").GetInt32() >= 8);
        var once = Say(await Koyum(c), "odun");
        Assert.Equal(HttpStatusCode.OK, (await AnlikOyna(c, 100)).StatusCode);
        Assert.True(Say(await Koyum(c), "odun") > once);
        Assert.Equal("yardim_2", (await Siradaki(c)).GetProperty("gorev").GetProperty("kod").GetString());
    }

    [Fact]
    public async Task Anlik_gorev_zinciri_bitince_yeni_tur_baslar_odul_artar_ve_saatlik_sinir_vardir()
    {
        var (c, _, _, _) = await Koy("toplayici");
        var uzunluk = (await Siradaki(c)).GetProperty("toplam").GetInt32(); var baz = (await Siradaki(c)).GetProperty("gorev").GetProperty("odul").GetDecimal();
        for (var i = 0; i < uzunluk; i++) Assert.Equal(HttpStatusCode.OK, (await AnlikOyna(c, 100)).StatusCode);                          // tüm zinciri bitir
        var tur2 = await Siradaki(c);
        Assert.Equal("meyve_1", tur2.GetProperty("gorev").GetProperty("kod").GetString()); Assert.Equal(2, tur2.GetProperty("tur").GetInt32());   // başa döner, 2. tur
        Assert.True(tur2.GetProperty("gorev").GetProperty("odul").GetDecimal() > baz);                                                    // 2. tur ödülü daha yüksek
        for (var i = uzunluk; i < Dunya20.Oyun.AnlikGorevKurallari.SaattaEnCok; i++) Assert.Equal(HttpStatusCode.OK, (await AnlikOyna(c, 60)).StatusCode);
        var kod = (await Siradaki(c)).GetProperty("gorev").GetProperty("kod").GetString();
        Assert.Equal(HttpStatusCode.TooManyRequests, (await c.Gonder("/api/anlik/basla", new { kod })).StatusCode);
        uyg.Saat.Advance(TimeSpan.FromHours(1.1));
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/anlik/basla", new { kod })).StatusCode);
    }

    [Fact]
    public async Task Ortak_gorevi_oyun_verir_uyelerin_ayni_turdeki_gorevleri_ilerletir_hedef_dolunca_kabile_odul_alir_sonra_yenisi_gelir()
    {
        var (c, _, _, sef) = await Koy("sifaci");
        Assert.Equal(HttpStatusCode.NotFound, (await sef.Gonder("/api/sef/ortak-gorev", new { tur = "ot", hedef = 5 })).StatusCode);          // şef ortak görev vermez
        var ortak = (await Koyum(c)).GetProperty("ortak");                                                                                      // oyun kendisi verir
        Assert.Equal("ot", ortak.GetProperty("tur").GetString()); Assert.Equal(6, ortak.GetProperty("hedef").GetInt32()); Assert.Equal(0, ortak.GetProperty("ilerleme").GetInt32());
        var once = Say(await Koyum(c), "ot");
        for (var i = 0; i < 5; i++) Assert.Equal(HttpStatusCode.OK, (await AnlikOyna(c, 100)).StatusCode);
        Assert.Equal(5, (await Koyum(c)).GetProperty("ortak").GetProperty("ilerleme").GetInt32());
        Assert.Equal(HttpStatusCode.OK, (await AnlikOyna(c, 100)).StatusCode);                                                                  // 6. görev: hedef doldu
        var son = await Koyum(c);
        Assert.Equal(JsonValueKind.Null, son.GetProperty("ortak").ValueKind);                                                                   // görev kapandı, 6 saat bekleme
        Assert.True(Say(son, "ot") >= once + 12);                                                                                                 // hedef × 2 ot ödülü ambara girdi
        uyg.Saat.Advance(TimeSpan.FromHours(5));
        Assert.Equal(JsonValueKind.Null, (await Koyum(c)).GetProperty("ortak").ValueKind);
        uyg.Saat.Advance(TimeSpan.FromHours(2));
        Assert.Equal(0, (await Koyum(c)).GetProperty("ortak").GetProperty("ilerleme").GetInt32());                                            // yeni ortak görev geldi
    }

    [Fact]
    public async Task Ortak_gorev_48_saatte_dolmazsa_kapanir_ve_bekleme_sonrasi_yenisi_gelir()
    {
        var (c, _, _, _) = await Koy("sifaci");
        Assert.Equal("ot", (await Koyum(c)).GetProperty("ortak").GetProperty("tur").GetString());
        uyg.Saat.Advance(TimeSpan.FromHours(49));
        Assert.Equal(JsonValueKind.Null, (await Koyum(c)).GetProperty("ortak").ValueKind);                                                    // süre doldu, bekleme
        uyg.Saat.Advance(TimeSpan.FromHours(7));
        Assert.Equal("ot", (await Koyum(c)).GetProperty("ortak").GetProperty("tur").GetString());                                             // yenisi geldi
    }

    [Fact]
    public void Her_meslegin_anlik_gorev_zinciri_vardir_ve_gorev_kodlari_benzersizdir()
    {
        foreach (var m in Dunya20.Veri.Meslekler.Katalog) { var z = Dunya20.Oyun.AnlikGorevler.Zincir(m.Kod); Assert.True(z is { Length: >= 8 }, m.Kod + " için anlık görev zinciri yok"); }
        var kodlar = Dunya20.Oyun.AnlikGorevler.Zincirler.Values.SelectMany(z => z).Select(g => g.Kod).ToList();
        Assert.Equal(kodlar.Count, kodlar.Distinct().Count());
        Assert.All(Dunya20.Oyun.AnlikGorevler.Zincirler.Values.SelectMany(z => z), g => Assert.False(string.IsNullOrWhiteSpace(g.Ad)));
    }

    [Fact]
    public async Task Meslek_cag_ilerleyince_evrimlesir_ustalik_korunur_cagi_acilmamis_meslege_evrimlesemez()
    {
        var (c, _, odaId, _) = await Koy("toplayici");
        Assert.Empty((await (await c.GetAsync("/api/koy")).Json()).GetProperty("ben").GetProperty("evrim").EnumerateArray());                  // çiftçi 2. çağda açılır
        Assert.Equal(HttpStatusCode.Conflict, (await c.Gonder("/api/oda/meslek-evrim", new { meslek = "ciftci" })).StatusCode);
        await Duzenle(odaId, o => { o.Cag = "cag2"; });
        var sec = (await (await c.GetAsync("/api/koy")).Json()).GetProperty("ben").GetProperty("evrim").EnumerateArray().Select(x => x.GetProperty("kod").GetString()).ToArray();
        Assert.Single(sec); Assert.Equal("ciftci", sec[0]);
        Assert.Equal(HttpStatusCode.Conflict, (await c.Gonder("/api/oda/meslek-evrim", new { meslek = "madenci" })).StatusCode);                // zincirde yok
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/oda/meslek-evrim", new { meslek = "ciftci" })).StatusCode);
        Assert.Equal("ciftci", (await (await c.GetAsync("/api/koy")).Json()).GetProperty("ben").GetProperty("meslek").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await c.Gonder("/api/oda/meslek-evrim", new { meslek = "ciftlikci" })).StatusCode);              // 4. çağda açılır
    }

    async Task<(HttpClient c, string ad)> OdayaKatil(HttpClient sef, string meslek)
    {
        var kod = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("davetKodu").GetString();
        var (c, ad, _) = await Yardim.Uye(uyg); await c.Gonder("/api/oda/katil", new { kod });
        if (meslek != "cirak") await sef.Gonder("/api/sef/meslek", new { hedef = ad, meslek });
        return (c, ad);
    }

    static async Task<JsonElement[]> Istekler(HttpClient c) => (await (await c.GetAsync("/api/koy")).Json()).GetProperty("istekler").EnumerateArray().ToArray();

    async Task<HttpResponseMessage> YardimOyna(HttpClient c, int istekId, int skor = 100)
    {
        var b = await c.Gonder("/api/anlik/basla", new { kod = "istek:" + istekId }); Assert.Equal(HttpStatusCode.OK, b.StatusCode);
        var j = await b.Json(); Assert.Equal("topla", j.GetProperty("gorev").GetProperty("mod").GetString());
        uyg.Saat.Advance(TimeSpan.FromSeconds(30));
        return await c.Gonder("/api/anlik/bitir", new { token = j.GetProperty("token").GetGuid(), skor });
    }

    [Fact]
    public async Task Yardim_istegi_ilgili_mesleklere_bildirim_gider_yardim_ambara_girer_karsilaninca_kapanir()
    {
        var (sifaci, sAd, _, sef) = await Koy("sifaci");
        var (top, _) = await OdayaKatil(sef, "toplayici");
        var (oduncu, _) = await OdayaKatil(sef, "oduncu");
        Assert.Equal(HttpStatusCode.BadRequest, (await sifaci.Gonder("/api/istek", new { tur = "elmas" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await sifaci.Gonder("/api/istek", new { tur = "ot", miktar = 10 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await sifaci.Gonder("/api/istek", new { tur = "ot" })).StatusCode);                    // aynı istek ikinci kez açılmaz
        var ist = (await Istekler(top)).Single();
        Assert.True(ist.GetProperty("yardimEdebilir").GetBoolean()); Assert.False(ist.GetProperty("benim").GetBoolean());
        Assert.False((await Istekler(oduncu)).Single().GetProperty("yardimEdebilir").GetBoolean());                                     // odun ustası ota yardım edemez
        Assert.True((await Istekler(sifaci)).Single().GetProperty("benim").GetBoolean());
        var bild = (await (await top.GetAsync("/api/bildirimler")).Json()).GetProperty("liste").EnumerateArray().Select(x => x.GetProperty("metin").GetString()!).ToArray();
        Assert.Contains(bild, m => m.Contains("istiyor") && m.Contains(sAd));                                                          // toplayıcıya bildirim düştü
        var id = ist.GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.BadRequest, (await sifaci.Gonder("/api/anlik/basla", new { kod = "istek:" + id })).StatusCode);   // kendi isteğine yardım edemez
        Assert.Equal(HttpStatusCode.Forbidden, (await oduncu.Gonder("/api/anlik/basla", new { kod = "istek:" + id })).StatusCode);    // mesleği uygun değil
        var once = Say(await Koyum(top), "ot");
        Assert.Equal(HttpStatusCode.OK, (await YardimOyna(top, id)).StatusCode);
        Assert.True(Say(await Koyum(top), "ot") >= once + 7);                                                                          // yardım ambara girdi (6 × 1,25)
        Assert.Equal(HttpStatusCode.OK, (await YardimOyna(top, id)).StatusCode);                                                       // ikinci yardım isteği karşılar
        Assert.Empty(await Istekler(sifaci));
        var sifaciBild = (await (await sifaci.GetAsync("/api/bildirimler")).Json()).GetProperty("liste").EnumerateArray().Select(x => x.GetProperty("metin").GetString()!).ToArray();
        Assert.Contains(sifaciBild, m => m.Contains("karşılandı"));
    }

    [Fact]
    public async Task Gorev_suresine_yardim_gorevi_kisaltir_en_cok_yarisina_kadar()
    {
        var (avci, _, _, sef) = await Koy("avci");
        var (yardimci, _) = await OdayaKatil(sef, "cirak");
        Assert.Equal(HttpStatusCode.Conflict, (await avci.Gonder("/api/istek/sure")).StatusCode);                                       // açık görev yoksa istenemez
        Assert.Equal(HttpStatusCode.OK, (await avci.Gonder("/api/gorev/basla", new { kod = "kucuk_av" })).StatusCode);                 // 1 saatlik görev
        var once = DateTimeOffset.Parse((await (await avci.GetAsync("/api/koy")).Json()).GetProperty("acikGorev").GetProperty("bitis").GetString()!);
        Assert.Equal(HttpStatusCode.OK, (await avci.Gonder("/api/istek/sure")).StatusCode);
        var id = (await Istekler(yardimci)).Single().GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.OK, (await YardimOyna(yardimci, id)).StatusCode);
        var sonra = DateTimeOffset.Parse((await (await avci.GetAsync("/api/koy")).Json()).GetProperty("acikGorev").GetProperty("bitis").GetString()!);
        Assert.InRange((once - sonra).TotalMinutes, 5.5, 6.5);                                                                          // %10: 6 dakika
        for (var i = 0; i < 6; i++) { var ist = await Istekler(yardimci); if (ist.Length == 0) break; await YardimOyna(yardimci, id); }
        var enSon = DateTimeOffset.Parse((await (await avci.GetAsync("/api/koy")).Json()).GetProperty("acikGorev").GetProperty("bitis").GetString()!);
        Assert.True((once - enSon).TotalMinutes <= 30.5);                                                                               // en çok yarısı (30 dk) kısalır
    }

    [Fact]
    public async Task Casus_baskalarina_cirak_gorunur_kendine_casus_sefin_ekip_listesinde_yoktur()
    {
        var (casus, cAd, _, sef) = await Koy("casus");
        var (x, _) = await OdayaKatil(sef, "avci");
        string Meslegi(JsonElement uyeler, string ad) => uyeler.EnumerateArray().Single(u => u.GetProperty("ad").GetString() == ad).GetProperty("meslek").GetString()!;
        Assert.Equal("casus", Meslegi((await (await casus.GetAsync("/api/oda")).Json()).GetProperty("uyeler"), cAd));                 // kendisi bilir
        Assert.Equal("cirak", Meslegi((await (await x.GetAsync("/api/oda")).Json()).GetProperty("uyeler"), cAd));                     // diğer üyeler çırak görür
        Assert.Equal("cirak", Meslegi((await (await sef.GetAsync("/api/oda")).Json()).GetProperty("uyeler"), cAd));                   // şef bile
        Assert.Equal("cirak", Meslegi((await (await x.GetAsync("/api/koy")).Json()).GetProperty("uyeler"), cAd));                     // köy ekranında da
        var ekip = (await (await sef.GetAsync("/api/koy")).Json()).GetProperty("ekipSecenekleri").EnumerateArray().Select(e => e.GetProperty("meslek").GetString()).ToArray();
        Assert.DoesNotContain("casus", ekip);                                                                                          // şefin ekip listesinde casus görünmez
    }

    [Fact]
    public async Task Casus_baska_kabileye_sizar_yagma_yapar_belge_bulur_hedef_yalniz_kaybi_gorur_bekleme_vardir()
    {
        var (casus, cAd, odaA, sefA) = await Koy("casus");
        var (x, _) = await OdayaKatil(sefA, "avci");
        var (_, _, odaB, sefB) = await Koy("avci");
        await Duzenle(odaB, o => { o.Yiyecek = 200; o.Odun = 200; o.Tas = 200; });
        var hedefler = (await (await casus.GetAsync("/api/koy")).Json()).GetProperty("casusHedefler").EnumerateArray().Select(h => h.GetProperty("id").GetInt32()).ToArray();
        Assert.Contains(odaB, hedefler);
        Assert.Equal(HttpStatusCode.Forbidden, (await x.Gonder("/api/anlik/basla", new { kod = "sizma:" + odaB })).StatusCode);       // casus olmayan sızamaz
        Assert.Equal(HttpStatusCode.BadRequest, (await casus.Gonder("/api/anlik/basla", new { kod = "sizma:" + odaA })).StatusCode);  // kendi kabilesine sızılmaz
        var once = await Koyum(casus); var yiyecekOnce = Say(once, "yiyecek");
        uyg.Zar.Deger = 0.01;                                                                                                          // belge çıksın
        try
        {
            var b = await casus.Gonder("/api/anlik/basla", new { kod = "sizma:" + odaB }); Assert.Equal(HttpStatusCode.OK, b.StatusCode);
            uyg.Saat.Advance(TimeSpan.FromSeconds(40));
            var bit = await casus.Gonder("/api/anlik/bitir", new { token = (await b.Json()).GetProperty("token").GetGuid(), skor = 100 });
            Assert.Equal(HttpStatusCode.OK, bit.StatusCode);
            var sonuc = await bit.Json(); Assert.True(sonuc.GetProperty("basari").GetBoolean()); Assert.Equal(1, sonuc.GetProperty("belge").GetInt32());
        }
        finally { uyg.Zar.Deger = 0.9; }
        var sonra = await Koyum(casus);
        Assert.True(Say(sonra, "yiyecek") > yiyecekOnce); Assert.Equal(1, sonra.GetProperty("belge").GetInt32());                    // yağma kendi ambarına girdi, belge bulundu
        Assert.True(Say(await Koyum(sefB), "yiyecek") < 200);                                                                          // hedefin ambarı azaldı
        var kronik = (await (await sefB.GetAsync("/api/oda")).Json()).GetProperty("kronik").EnumerateArray().Select(k => k.GetProperty("metin").GetString()!).ToArray();
        Assert.Contains(kronik, m => m.Contains("gizemli"));                                                                           // hedef yalnızca kaybı görür
        Assert.DoesNotContain(kronik, m => m.Contains(cAd));                                                                           // kim yaptığı belli değil
        Assert.Equal(HttpStatusCode.TooManyRequests, (await casus.Gonder("/api/anlik/basla", new { kod = "sizma:" + odaB })).StatusCode);   // aynı kabileye art arda sızılmaz
    }

    [Fact]
    public async Task Sef_belgeleri_harcar_barinak_kesif_gelisim_ordu()
    {
        var (c, _, odaId, sef) = await Koy("avci");
        await Duzenle(odaId, o => { o.Belge = 3; o.Barinak = 1; });
        Assert.Equal(HttpStatusCode.Forbidden, (await c.Gonder("/api/sef/belge", new { tur = "barinak" })).StatusCode);                // yalnız şef
        Assert.Equal(HttpStatusCode.BadRequest, (await sef.Gonder("/api/sef/belge", new { tur = "elmas" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/belge", new { tur = "barinak" })).StatusCode);                     // 2 belge
        var o1 = await Koyum(sef); Assert.Equal(1, o1.GetProperty("belge").GetInt32()); Assert.Equal(4, o1.GetProperty("barinak").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict, (await sef.Gonder("/api/sef/belge", new { tur = "barinak" })).StatusCode);               // 1 belge kaldı, yetmez
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/belge", new { tur = "kesif" })).StatusCode);                       // 1 belge
        Assert.Equal(0, (await Koyum(sef)).GetProperty("belge").GetInt32());
    }

    [Fact]
    public async Task Aktif_olaylar_koy_ekranina_gelir_kuraklik_sert_kis()
    {
        var (c, _, odaId, _) = await Koy("avci");
        await Duzenle(odaId, o => { o.Yil = 6; o.OlaySezonu = 0; o.Olaylar = ["kuraklik", "sertkis"]; });      // 6. yıl: kuraklık yılı (sert kış 3. yılda)
        var olaylar = (await Koyum(c)).GetProperty("olaylar").EnumerateArray().Select(x => x.GetString()).ToArray();
        Assert.Contains("kuraklik", olaylar); Assert.DoesNotContain("sertkis", olaylar);
        await Duzenle(odaId, o => o.Yil = 3);
        olaylar = (await Koyum(c)).GetProperty("olaylar").EnumerateArray().Select(x => x.GetString()).ToArray();
        Assert.Contains("sertkis", olaylar); Assert.DoesNotContain("kuraklik", olaylar);
    }

    [Fact]
    public void Mevsim_yilin_dort_diliminden_bulunur()
    {
        var simdi = DateTimeOffset.Parse("2026-01-01T00:00:00Z"); var yil = TimeSpan.FromHours(168);
        Assert.Equal("ilkbahar", Dunya20.Oyun.Mevsimler.Bul(null, simdi, yil));
        Assert.Equal("ilkbahar", Dunya20.Oyun.Mevsimler.Bul(simdi - TimeSpan.FromHours(10), simdi, yil));
        Assert.Equal("yaz", Dunya20.Oyun.Mevsimler.Bul(simdi - TimeSpan.FromHours(50), simdi, yil));
        Assert.Equal("sonbahar", Dunya20.Oyun.Mevsimler.Bul(simdi - TimeSpan.FromHours(100), simdi, yil));
        Assert.Equal("kis", Dunya20.Oyun.Mevsimler.Bul(simdi - TimeSpan.FromHours(150), simdi, yil));
    }

    [Fact]
    public async Task Mevsim_gorev_odulunu_ve_hayvanlari_degistirir()
    {
        var (c, _, odaId, _) = await Koy("sifaci");
        await Duzenle(odaId, o => o.YilBaslangic = uyg.Saat.GetUtcNow() - TimeSpan.FromHours(10));
        var bahar = await Siradaki(c); Assert.Equal("ilkbahar", (await Koyum(c)).GetProperty("mevsim").GetString());
        await Duzenle(odaId, o => o.YilBaslangic = uyg.Saat.GetUtcNow() - TimeSpan.FromHours(150));
        var kis = await Siradaki(c); Assert.Equal("kis", (await Koyum(c)).GetProperty("mevsim").GetString());
        Assert.True(bahar.GetProperty("gorev").GetProperty("odul").GetDecimal() > kis.GetProperty("gorev").GetProperty("odul").GetDecimal());   // ot ilkbaharda bol, kışın kıt
        Assert.NotEqual(bahar.GetProperty("gorev").GetProperty("simgeler").GetString(), kis.GetProperty("gorev").GetProperty("simgeler").GetString());   // mevsime göre bitkiler
        var (avci, _, odaA, _) = await Koy("avci");
        await Duzenle(odaA, o => o.YilBaslangic = uyg.Saat.GetUtcNow() - TimeSpan.FromHours(150));
        Assert.Contains("🐺", (await Siradaki(avci)).GetProperty("gorev").GetProperty("simgeler").GetString());                              // kışın avlanılan hayvanlar
    }

    [Fact]
    public async Task Sef_binayi_oylamasiz_dogrudan_onaylar_ve_emir_olur()
    {
        var (insaatci, _, _, sef) = await Koy("insaatci");
        Assert.Equal(HttpStatusCode.Forbidden, (await insaatci.Gonder("/api/bina-oylama/dogrudan", new { tur = "ambar" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await sef.Gonder("/api/bina-oylama/dogrudan", new { tur = "yok_boyle_bina" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/bina-oylama/dogrudan", new { tur = "ambar" })).StatusCode);
        Assert.Equal("ambar", (await Koyum(sef)).GetProperty("yukseltHedefi").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await sef.Gonder("/api/bina-oylama/dogrudan", new { tur = "odunluk" })).StatusCode);   // mevcut emir sürerken yenisi verilmez
    }

    [Fact]
    public async Task Uye_ilk_meslegini_serbest_secer_sonra_ancak_3_cagda_bir_degistirir()
    {
        var (c, _, odaId, sef) = await Koy("cirak");
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/oda/meslek", new { meslek = "oduncu" })).StatusCode);      // çırak: ilk seçim serbest
        Assert.Equal(HttpStatusCode.Conflict, (await c.Gonder("/api/oda/meslek", new { meslek = "avci" })).StatusCode);   // meslek sahibi: 3 çağda bir
        await Duzenle(odaId, o => o.Cag = "cag3");
        Assert.Equal(HttpStatusCode.Conflict, (await c.Gonder("/api/oda/meslek", new { meslek = "avci" })).StatusCode);   // yalnızca 2 çağ geçti
        await Duzenle(odaId, o => o.Cag = "cag4");
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/oda/meslek", new { meslek = "avci" })).StatusCode);         // 3 çağ geçti
        Assert.Equal(HttpStatusCode.Conflict, (await sef.Gonder("/api/oda/meslek", new { meslek = "avci" })).StatusCode); // şef meslek edinemez
    }

    [Fact]
    public async Task Komutan_asker_basinca_silah_harcanir_asker_ve_ordu_gucu_artar()
    {
        var (c, _, odaId, _) = await Koy("komutan");
        await Duzenle(odaId, o => { o.Silah = 10; o.Asker = 0; o.OrduGucu = 0; });
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/gorev/basla", new { kod = "asker_bas" })).StatusCode);
        uyg.Saat.Advance(TimeSpan.FromHours(5));
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/gorev/topla")).StatusCode);
        var o = await Koyum(c);
        Assert.True(o.GetProperty("asker").GetInt32() >= 4);
        Assert.True(Say(o, "silah") < 10);
        Assert.True(Say(o, "orduGucu") > 0);
    }

    [Fact]
    public async Task Silah_yoksa_komutan_asker_basamaz_tas_ustasi_silah_uretir()
    {
        var (c, _, odaId, _) = await Koy("komutan");
        await Duzenle(odaId, o => { o.Silah = 0; o.Tas = 100; });
        Assert.Equal(HttpStatusCode.Conflict, (await c.Gonder("/api/gorev/basla", new { kod = "asker_bas" })).StatusCode);   // silah yok
        var (t, _, odaT, _) = await Koy("tasusta");
        await Duzenle(odaT, o => { o.Tas = 100; o.Silah = 0; });
        Assert.Equal(HttpStatusCode.OK, (await t.Gonder("/api/gorev/basla", new { kod = "tas_silah" })).StatusCode);
        uyg.Saat.Advance(TimeSpan.FromHours(5));
        Assert.Equal(HttpStatusCode.OK, (await t.Gonder("/api/gorev/topla")).StatusCode);
        Assert.True(Say(await Koyum(t), "silah") >= 5);
    }

    [Fact]
    public void Komutan_ve_demircinin_rutbeleri_vardir()
    {
        Assert.Equal("Onbaşı", Dunya20.Oyun.Ustalik.Unvan("komutan", 1));
        Assert.Equal("General", Dunya20.Oyun.Ustalik.Unvan("komutan", 5));
        Assert.Equal("Kalfa Demirci", Dunya20.Oyun.Ustalik.Unvan("demirci", 2));
        Assert.Equal("Çırak Avcı", Dunya20.Oyun.Ustalik.Unvan("avci", 1));      // diğer meslekler eskisi gibi
    }

    [Fact]
    public void Her_meslegin_en_az_uc_gecerli_gorevi_vardir_kodlar_benzersizdir()
    {
        var turler = new[] { "yiyecek", "odun", "tas", "ot", "kesif", "barinak", "moral", "ordu", "diplomasi", "devriye", "ipucu", "sefer", "bina", "hazine", "silah", "asker" };
        var hepsi = Dunya20.Oyun.GorevTanimlari.Hepsi;
        Assert.Equal(hepsi.Length, hepsi.Select(g => g.Kod).Distinct().Count());
        Assert.All(hepsi, g => Assert.Contains(g.OdulTuru, turler));
        Assert.All(hepsi.Where(g => g.Kesif is not null), g => Assert.NotNull(Dunya20.Oyun.Kesifler.Bul(g.Kesif)));
        foreach (var m in Meslekler.Katalog) Assert.True(hepsi.Count(g => g.Meslek == m.Kod) >= 3, m.Kod + " için en az 3 görev olmalı");
    }

    [Fact]
    public async Task Sef_ekip_gorevinde_meslek_icin_gorev_secebilir_yanlis_secim_uygulanmaz()
    {
        var (oduncu, _, _, sef) = await Koy("oduncu");
        var sec = (await (await sef.GetAsync("/api/koy")).Json()).GetProperty("ekipSecenekleri").EnumerateArray().Single();
        Assert.Equal("oduncu", sec.GetProperty("meslek").GetString());
        Assert.Contains(sec.GetProperty("gorevler").EnumerateArray(), g => g.GetProperty("kod").GetString() == "ates_nobeti");
        Assert.Equal(0, (await (await oduncu.GetAsync("/api/koy")).Json()).GetProperty("ekipSecenekleri").GetArrayLength());   // yalnız şefe görünür
        Assert.Equal(HttpStatusCode.Conflict, (await sef.Gonder("/api/sef/ekip-gorevi", new { secimler = new Dictionary<string, string> { ["oduncu"] = "" } })).StatusCode);   // boş seçim: meslek atlanır
        Assert.Equal(JsonValueKind.Null, (await (await oduncu.GetAsync("/api/koy")).Json()).GetProperty("acikGorev").ValueKind);
        var yanlis = await sef.Gonder("/api/sef/ekip-gorevi", new { secimler = new Dictionary<string, string> { ["oduncu"] = "kucuk_av" } });   // avcı görevi oduncuya verilemez
        Assert.Equal(HttpStatusCode.Conflict, yanlis.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/ekip-gorevi", new { secimler = new Dictionary<string, string> { ["oduncu"] = "ates_nobeti" } })).StatusCode);
        Assert.Equal("ates_nobeti", (await (await oduncu.GetAsync("/api/koy")).Json()).GetProperty("acikGorev").GetProperty("kod").GetString());
    }

    [Fact]
    public async Task Ekip_gorevi_kimse_baslayamiyorsa_bekleme_baslatmaz()
    {
        var (avci, _, _, sef) = await Koy("avci");
        await avci.Gonder("/api/gorev/basla", new { kod = "kucuk_av" });                       // zaten görevde
        Assert.Equal(HttpStatusCode.Conflict, (await sef.Gonder("/api/sef/ekip-gorevi")).StatusCode);
        Assert.True((await Koyum(sef)).GetProperty("ekipEmriHazir").GetBoolean());
    }

    [Fact]
    public async Task Insaatcinin_actigi_oylama_diplomasi_puani_vermez()
    {
        var (insaatci, _, _, _) = await Koy("insaatci");
        await insaatci.Gonder("/api/bina-oylama/ac");
        Assert.Equal(0, Say(await Koyum(insaatci), "diplomasi"));
    }

    [Fact]
    public async Task Seflik_devredilince_meslekler_el_degistirir()
    {
        var (yeni, yeniAd, _, sef) = await Koy("avci");
        var eskiAd = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("sef").GetString()!;
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/devret", new { hedef = yeniAd })).StatusCode);
        var uyeler = (await (await yeni.GetAsync("/api/oda")).Json()).GetProperty("uyeler").EnumerateArray().ToArray();
        Assert.Equal("sef", uyeler.Single(u => u.GetProperty("ad").GetString() == yeniAd).GetProperty("meslek").GetString());
        Assert.Equal("cirak", uyeler.Single(u => u.GetProperty("ad").GetString() == eskiAd).GetProperty("meslek").GetString());
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/gorev/basla", new { kod = "meyve" })).StatusCode);   // eski şef artık çırak
        Assert.Equal(HttpStatusCode.OK, (await yeni.Gonder("/api/sef/toplanti")).StatusCode);                          // yeni şef toplantı yapabilir
        Assert.Equal(HttpStatusCode.Forbidden, (await sef.Gonder("/api/sef/toplanti")).StatusCode);                    // eski şef artık yapamaz
    }

    [Fact]
    public async Task Koy_uye_listesini_adi_ve_meslegiyle_verir()
    {
        var (c, ad, _, _) = await Koy("avci");
        var uyeler = (await (await c.GetAsync("/api/koy")).Json()).GetProperty("uyeler").EnumerateArray().ToArray();
        Assert.Equal(2, uyeler.Length);
        Assert.Contains(uyeler, u => u.GetProperty("ad").GetString() == ad && u.GetProperty("meslek").GetString() == "avci");
        Assert.Contains(uyeler, u => u.GetProperty("meslek").GetString() == "sef");
    }

    [Fact]
    public async Task Asker_mesleginin_kendi_gorevleri_ve_kisla_vardir()
    {
        var (c, _, _, sef) = await Koy("asker");
        var koy = await (await c.GetAsync("/api/koy")).Json();
        Assert.Equal(new[] { "talim", "devriye" }, koy.GetProperty("gorevler").EnumerateArray().Select(g => g.GetProperty("kod").GetString()).Take(2).ToArray());
        Assert.Contains(koy.GetProperty("binalar").EnumerateArray(), b => b.GetProperty("tur").GetString() == "kisla");
        Assert.Equal(1, koy.GetProperty("oda").GetProperty("askerSayisi").GetInt32());
        Assert.Equal(0, Say(koy.GetProperty("oda"), "orduGucu"));
    }

    [Fact]
    public async Task Talim_orduyu_guclendirir_kisla_seviyesi_carpar_ve_yiyecek_harcar()
    {
        var (c, _, odaId, sef) = await Koy("asker");
        using (var k = uyg.Services.CreateScope())
        {
            var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
            db.Binalar.Add(new Bina { OdaId = odaId, Tur = "kisla", Seviye = 2 });
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/gorev/basla", new { kod = "talim" })).StatusCode);
        Assert.Equal(48, Say(await Koyum(c), "yiyecek"));                    // 50 - 2
        uyg.Saat.Advance(TimeSpan.FromHours(4)); await c.Gonder("/api/gorev/topla");
        Assert.Equal(3.6m, Say(await Koyum(c), "orduGucu"));                  // 3 × (1 + 2 × 0,10)
    }

    [Fact]
    public async Task Askerlik_yalniz_asker_gorevlerini_acar_ve_kisla_hedef_olabilir()
    {
        var (c, _, _, sef) = await Koy("avci");
        Assert.Equal(HttpStatusCode.Forbidden, (await c.Gonder("/api/gorev/basla", new { kod = "talim" })).StatusCode);
    }

    [Fact]
    public async Task Koy_yalniz_oda_uyesine_gorunur_ve_gorev_listesi_mesleğe_ozeldir()
    {
        var (c, _, _) = await Yardim.Uye(uyg);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/koy")).StatusCode);
        var (taş, _, _, _) = await Koy("tasusta");
        var gorevler = (await (await taş.GetAsync("/api/koy")).Json()).GetProperty("gorevler").EnumerateArray().Select(g => g.GetProperty("kod").GetString()).ToArray();
        Assert.Equal(new[] { "tas_kir", "alet_yap" }, gorevler.Take(2));
        Assert.DoesNotContain("kucuk_av", gorevler);
    }
}
