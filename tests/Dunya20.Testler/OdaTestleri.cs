using System.Net;
using Dunya20.Veri;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Dunya20.Testler;

[Collection("uygulama")]
public class OdaTestleri(Uygulama uyg)
{
    static async Task<string> OdaKur(HttpClient c, string ad = "Mağara Halkı")
    {
        var r = await c.Gonder("/api/oda", new { ad });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return (await c.GetAsync("/api/oda")).Json().Result.GetProperty("davetKodu").GetString()!;
    }

    async Task<(HttpClient c, string ad)> UyeKatil(string kod)
    {
        var (c, ad, _) = await Yardim.Uye(uyg);
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/oda/katil", new { kod })).StatusCode);
        return (c, ad);
    }

    [Fact]
    public async Task Odayi_kuran_sef_olur_ve_davet_kodunu_gorur()
    {
        var (c, ad, _) = await Yardim.Uye(uyg);
        var kod = await OdaKur(c);
        Assert.Matches("^[A-Z0-9]{8}$", kod);
        var oda = await (await c.GetAsync("/api/oda")).Json();
        Assert.True(oda.GetProperty("benSef").GetBoolean());
        Assert.Equal(ad, oda.GetProperty("sef").GetString());
        Assert.Equal("Mağara Halkı", oda.GetProperty("ad").GetString());
    }

    [Fact]
    public async Task Kodla_katilan_uye_sef_degildir_ve_kodu_goremez()
    {
        var (sef, _, _) = await Yardim.Uye(uyg);
        var kod = await OdaKur(sef);
        var (uye, _) = await UyeKatil(kod.ToLowerInvariant());
        var oda = await (await uye.GetAsync("/api/oda")).Json();
        Assert.False(oda.GetProperty("benSef").GetBoolean());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, oda.GetProperty("davetKodu").ValueKind);
        Assert.Equal(2, oda.GetProperty("uyeler").GetArrayLength());
    }

    [Fact]
    public async Task Yanlis_kod_ve_odasiz_durum()
    {
        var (c, _, _) = await Yardim.Uye(uyg);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/oda")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.Gonder("/api/oda/katil", new { kod = "YOKYOK99" })).StatusCode);
    }

    [Fact]
    public async Task Oyuncu_ayni_anda_tek_odada_olur()
    {
        var (a, _, _) = await Yardim.Uye(uyg); var kod = await OdaKur(a);
        var (b, _, _) = await Yardim.Uye(uyg); var kod2 = await OdaKur(b);
        Assert.Equal(HttpStatusCode.Conflict, (await a.Gonder("/api/oda/katil", new { kod = kod2 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await a.Gonder("/api/oda", new { ad = "Başka oda" })).StatusCode);
    }

    [Fact]
    public async Task Esli_kosullarda_yuzuncu_kisiden_sonrasi_girmez()
    {
        var (sef, _, _) = await Yardim.Uye(uyg); var kod = await OdaKur(sef);
        using (var kapsam = uyg.Services.CreateScope())
        {
            var um = kapsam.ServiceProvider.GetRequiredService<UserManager<Kullanici>>();
            var db = kapsam.ServiceProvider.GetRequiredService<DunyaDb>();
            var odaId = db.Odalar.Single(o => o.DavetKodu == kod).Id;
            for (var i = 0; i < 99; i++)
            {
                var ad0 = Yardim.Ad(); var k = new Kullanici { UserName = ad0, Email = ad0 + "@deneme.test" };
                await um.CreateAsync(k);
                db.Oyuncular.Add(new Oyuncu { Id = k.Id, OdaId = odaId, OdayaKatilma = DateTimeOffset.UtcNow });
            }
            await db.SaveChangesAsync();
        }
        var (yeni, _, _) = await Yardim.Uye(uyg);
        var r = await yeni.Gonder("/api/oda/katil", new { kod });
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("dolu", (await r.Json()).GetProperty("hata").GetString());
    }

    [Fact]
    public async Task Sef_meslek_verir_art_arda_hemen_degistiremez_ve_kronige_yazilir()
    {
        var (sef, _, _) = await Yardim.Uye(uyg); var kod = await OdaKur(sef);
        var (_, ad) = await UyeKatil(kod);
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/meslek", new { hedef = ad, meslek = "avci" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await sef.Gonder("/api/sef/meslek", new { hedef = ad, meslek = "oduncu" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await sef.Gonder("/api/sef/meslek", new { hedef = ad, meslek = "kral" })).StatusCode);
        var oda = await (await sef.GetAsync("/api/oda")).Json();
        Assert.Contains(oda.GetProperty("uyeler").EnumerateArray(), u => u.GetProperty("ad").GetString() == ad && u.GetProperty("meslek").GetString() == "avci");
        Assert.Contains(oda.GetProperty("kronik").EnumerateArray(), k => k.GetProperty("metin").GetString()!.Contains(ad));
    }

    [Fact]
    public async Task Sef_olmayan_islem_yapamaz()
    {
        var (sef, _, _) = await Yardim.Uye(uyg); var kod = await OdaKur(sef);
        var (uye, uyeAd) = await UyeKatil(kod);
        Assert.Equal(HttpStatusCode.Forbidden, (await uye.Gonder("/api/sef/meslek", new { hedef = uyeAd, meslek = "avci" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await uye.Gonder("/api/sef/cikar", new { hedef = uyeAd })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await uye.Gonder("/api/sef/sustur", new { hedef = uyeAd, sustur = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await uye.Gonder("/api/sef/davet")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await uye.Gonder("/api/sef/devret", new { hedef = uyeAd })).StatusCode);
    }

    [Fact]
    public async Task Baska_odanin_sefi_bu_odaya_dokunamaz()
    {
        var (sef, _, _) = await Yardim.Uye(uyg); var kod = await OdaKur(sef);
        var (uye, uyeAd) = await UyeKatil(kod);
        var (yabanci, _, _) = await Yardim.Uye(uyg); await OdaKur(yabanci, "Başka kabile");
        Assert.Equal(HttpStatusCode.NotFound, (await yabanci.Gonder("/api/sef/meslek", new { hedef = uyeAd, meslek = "avci" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await yabanci.Gonder("/api/sef/cikar", new { hedef = uyeAd })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await yabanci.Gonder("/api/sef/sustur", new { hedef = uyeAd, sustur = true })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await yabanci.Gonder("/api/sef/devret", new { hedef = uyeAd })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await yabanci.Gonder("/api/sef/davet")).StatusCode);   // yalnızca kendi odasının kodunu yeniler
        var oda = await (await sef.GetAsync("/api/oda")).Json();
        Assert.Equal(kod, oda.GetProperty("davetKodu").GetString());
        Assert.Equal(2, oda.GetProperty("uyeler").GetArrayLength());
        Assert.Contains(oda.GetProperty("uyeler").EnumerateArray(), u => u.GetProperty("ad").GetString() == uyeAd && u.GetProperty("meslek").GetString() == "cirak" && !u.GetProperty("susturuldu").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await uye.GetAsync("/api/oda")).StatusCode);
    }

    [Fact]
    public async Task Sef_cikarir_susturur_ama_kendini_cikaramaz()
    {
        var (sef, sefAd, _) = await Yardim.Uye(uyg); var kod = await OdaKur(sef);
        var (uye, ad) = await UyeKatil(kod);
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/sustur", new { hedef = ad, sustur = true })).StatusCode);
        var oda = await (await sef.GetAsync("/api/oda")).Json();
        Assert.Contains(oda.GetProperty("uyeler").EnumerateArray(), u => u.GetProperty("ad").GetString() == ad && u.GetProperty("susturuldu").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, (await sef.Gonder("/api/sef/cikar", new { hedef = sefAd })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/cikar", new { hedef = ad })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await uye.GetAsync("/api/oda")).StatusCode);
        // belge çıkarılana ayrı kural koymuyor: şef kodu yenilemezse aynı kodla geri girebilir
        Assert.Equal(HttpStatusCode.OK, (await uye.Gonder("/api/oda/katil", new { kod })).StatusCode);
    }

    [Fact]
    public async Task Davet_yenilenince_eski_kod_gecersiz_olur()
    {
        var (sef, _, _) = await Yardim.Uye(uyg); var eski = await OdaKur(sef);
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/davet")).StatusCode);
        var yeni = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("davetKodu").GetString();
        Assert.NotEqual(eski, yeni);
        var (c, _, _) = await Yardim.Uye(uyg);
        Assert.Equal(HttpStatusCode.NotFound, (await c.Gonder("/api/oda/katil", new { kod = eski })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/oda/katil", new { kod = yeni })).StatusCode);
    }

    [Fact]
    public async Task Sefligi_devredince_eski_sef_yetkisini_kaybeder()
    {
        var (sef, _, _) = await Yardim.Uye(uyg); var kod = await OdaKur(sef);
        var (yeni, ad) = await UyeKatil(kod);
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/sef/devret", new { hedef = ad })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await sef.Gonder("/api/sef/davet")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await yeni.Gonder("/api/sef/davet")).StatusCode);
    }

    [Fact]
    public async Task Uye_ayrilinca_ana_ekranda_eski_odasini_gorur_ve_doner()
    {
        var (sef, _, _) = await Yardim.Uye(uyg); var kod = await OdaKur(sef);
        var (uye, _) = await UyeKatil(kod);
        Assert.Equal(HttpStatusCode.OK, (await uye.Gonder("/api/oda/ayril")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await uye.GetAsync("/api/oda")).StatusCode);
        Assert.False((await (await uye.GetAsync("/api/oda/eski")).Json()).GetProperty("sef").GetBoolean());   // ayrılan, ana ekranda eski odasını görür
        Assert.False((await (await sef.GetAsync("/api/oda")).Json()).GetProperty("sefsiz").GetBoolean());       // üye ayrılınca şef değişmez
        Assert.Equal(HttpStatusCode.OK, (await uye.Gonder("/api/oda/geri")).StatusCode);
        Assert.False((await (await uye.GetAsync("/api/oda")).Json()).GetProperty("benSef").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await uye.GetAsync("/api/oda/eski")).StatusCode);                // odadayken eski oda gösterilmez
        var (c, _, _) = await Yardim.Uye(uyg);
        Assert.Equal(HttpStatusCode.NotFound, (await c.Gonder("/api/oda/geri")).StatusCode);                    // hiç odası olmayanın dönecek yeri yok
    }

    [Fact]
    public async Task Yalniz_sef_ayrilinca_oda_silinmez_ve_geri_donunce_yine_sef_olur()
    {
        var (sef, _, _) = await Yardim.Uye(uyg); await OdaKur(sef);
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/oda/ayril")).StatusCode);
        Assert.True((await (await sef.GetAsync("/api/oda/eski")).Json()).GetProperty("sef").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/oda/geri")).StatusCode);
        Assert.True((await (await sef.GetAsync("/api/oda")).Json()).GetProperty("benSef").GetBoolean());
    }

    [Fact]
    public async Task Sef_ayrilinca_kabile_sefsiz_kalir_uyeler_secimle_yeni_sef_belirler()
    {
        var (sef, _, _) = await Yardim.Uye(uyg); var kod = await OdaKur(sef);
        var (uye, _) = await UyeKatil(kod);
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/oda/ayril")).StatusCode);                      // başkaları varken de ayrılabilir
        var oda = await (await uye.GetAsync("/api/oda")).Json();
        Assert.True(oda.GetProperty("sefsiz").GetBoolean()); Assert.False(oda.GetProperty("benSef").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, (await uye.Gonder("/api/secim/guven-ac")).StatusCode);            // şef yokken güvensizlik önergesi anlamsız
        Assert.Equal(HttpStatusCode.OK, (await uye.Gonder("/api/secim/ac")).StatusCode);                        // üye şef seçimi açar
        Assert.Equal(HttpStatusCode.Conflict, (await uye.Gonder("/api/secim/ac")).StatusCode);                  // zaten açık
        Assert.Equal(HttpStatusCode.OK, (await uye.Gonder("/api/secim/aday-ol")).StatusCode);
        var secim = (await (await uye.GetAsync("/api/koy")).Json()).GetProperty("secim");
        var adaylar = secim.GetProperty("secenekler").EnumerateArray().ToArray();
        Assert.Single(adaylar);                                                                                  // ayrılan eski şef aday listesinde yok
        Assert.Equal(HttpStatusCode.OK, (await uye.Gonder("/api/secim/oy", new { secim = adaylar[0].GetProperty("id").GetString() })).StatusCode);
        var son = await (await uye.GetAsync("/api/oda")).Json();                                                 // tek üye oy verince seçim hemen biter
        Assert.True(son.GetProperty("benSef").GetBoolean()); Assert.False(son.GetProperty("sefsiz").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/oda/geri")).StatusCode);                        // eski şef geri dönünce artık normal üyedir
        Assert.False((await (await sef.GetAsync("/api/oda")).Json()).GetProperty("benSef").GetBoolean());
    }

    [Fact]
    public async Task Kayitta_secilen_meslekle_odaya_girilir_tercihsiz_cirak_olur()
    {
        var (sef, _, _) = await Yardim.Uye(uyg); var kod = await OdaKur(sef);
        var c = uyg.Istemci(); var ad = Yardim.Ad();
        (await c.Gonder("/api/kayit", new { kullanici = ad, eposta = ad + "@deneme.test", sifre = Yardim.Sifre, yas = true, tercih = "avci" })).EnsureSuccessStatusCode();
        (await c.Gonder("/api/giris", new { kullanici = ad, sifre = Yardim.Sifre })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/oda/katil", new { kod })).StatusCode);
        var (_, ad2) = await UyeKatil(kod);                                                                // tercihsiz üye
        var uyeler = (await (await c.GetAsync("/api/oda")).Json()).GetProperty("uyeler").EnumerateArray().ToArray();
        Assert.Equal("avci", uyeler.Single(u => u.GetProperty("ad").GetString() == ad).GetProperty("meslek").GetString());
        Assert.Equal("cirak", uyeler.Single(u => u.GetProperty("ad").GetString() == ad2).GetProperty("meslek").GetString());
    }

    [Fact]
    public async Task Kayitta_tercih_kaydedilir()
    {
        var c = uyg.Istemci(); var ad = Yardim.Ad();
        Assert.Equal(HttpStatusCode.BadRequest, (await c.Gonder("/api/kayit", new { kullanici = ad, eposta = ad + "@deneme.test", sifre = Yardim.Sifre, yas = true, tercih = "kral" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/kayit", new { kullanici = ad, eposta = ad + "@deneme.test", sifre = Yardim.Sifre, yas = true, tercih = "sifaci" })).StatusCode);
        await c.Gonder("/api/giris", new { kullanici = ad, sifre = Yardim.Sifre });
        Assert.Equal("sifaci", (await (await c.GetAsync("/api/ben")).Json()).GetProperty("tercih").GetString());
    }
}
