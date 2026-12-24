using System.Net;
using Xunit;

namespace Dunya20.Testler;

[Collection("uygulama")]
public class YoneticiTestleri(Uygulama uyg)
{
    async Task<HttpClient> Yonetici()
    {
        var c = uyg.Istemci();
        (await c.Gonder("/api/giris", new { kullanici = "yonetici.test", sifre = "yonetici-test-sifresi-1" })).EnsureSuccessStatusCode();
        return c;
    }

    [Fact]
    public async Task Yonetici_hesabi_oyuna_katilamaz_oda_kuramaz()
    {
        var y = await Yonetici();
        Assert.Equal(HttpStatusCode.Forbidden, (await y.Gonder("/api/oda", new { ad = "Yönetici odası" })).StatusCode);
        var (sef, _, _) = await Yardim.Uye(uyg); await sef.Gonder("/api/oda", new { ad = "Yönetici girmesin" });
        var kod = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("davetKodu").GetString();
        Assert.Equal(HttpStatusCode.Forbidden, (await y.Gonder("/api/oda/katil", new { kod })).StatusCode);
    }

    static async Task<string[]> Bildirimler(HttpClient c) => (await (await c.GetAsync("/api/bildirimler")).Json()).GetProperty("liste").EnumerateArray().Select(x => x.GetProperty("metin").GetString()!).ToArray();

    [Fact]
    public async Task Yonetici_canli_bildirim_gonderir_oyuncuya_kabileye_herkese_ve_sikayet_sonucu_sikayetciye_duser()
    {
        var y = await Yonetici();
        var (a, aAd, _) = await Yardim.Uye(uyg); var (b, _, _) = await Yardim.Uye(uyg);
        Assert.Equal(HttpStatusCode.Forbidden, (await a.Gonder("/api/yonetici/bildirim", new { kime = "herkes", metin = "izinsiz" })).StatusCode);   // yalnız yönetici
        Assert.Equal(HttpStatusCode.OK, (await y.Gonder("/api/yonetici/bildirim", new { kime = "oyuncu", ad = aAd, metin = "Merhaba tek oyuncu" })).StatusCode);
        Assert.Contains(await Bildirimler(a), m => m.Contains("Merhaba tek oyuncu"));
        Assert.DoesNotContain(await Bildirimler(b), m => m.Contains("Merhaba tek oyuncu"));                                                          // yalnız hedefe gider
        Assert.Equal(HttpStatusCode.OK, (await y.Gonder("/api/yonetici/bildirim", new { kime = "herkes", metin = "Bakım duyurusu herkese" })).StatusCode);
        Assert.Contains(await Bildirimler(b), m => m.Contains("Bakım duyurusu herkese"));
        Assert.Equal(HttpStatusCode.BadRequest, (await y.Gonder("/api/yonetici/bildirim", new { kime = "herkes", metin = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await y.Gonder("/api/yonetici/bildirim", new { kime = "oyuncu", ad = "yok.boyle.biri", metin = "merhaba" })).StatusCode);
        // şikâyet sonucu şikâyetçiye bildirilir
        var (_, bAd, _) = await Yardim.Uye(uyg);
        Assert.Equal(HttpStatusCode.OK, (await a.Gonder("/api/sikayet", new { hedef = bAd, neden = "Hakaret ya da küfür" })).StatusCode);
        var liste = (await (await y.GetAsync("/api/yonetici/sikayetler")).Json()).EnumerateArray().First(x => x.GetProperty("hedef").GetString() == bAd);
        Assert.Equal(HttpStatusCode.OK, (await y.Gonder("/api/yonetici/sikayet-kapat", new { id = liste.GetProperty("id").GetInt32(), karar = "Uyarıldı" })).StatusCode);
        Assert.Contains(await Bildirimler(a), m => m.Contains("Şikâyetin incelendi") && m.Contains("Uyarıldı"));
    }

    [Fact]
    public async Task Yonetici_hesabi_ayardan_olusur_ben_yonetici_der_ad_kayit_edilemez_siradan_kullanici_giremez()
    {
        var y = await Yonetici();
        Assert.True((await (await y.GetAsync("/api/ben")).Json()).GetProperty("yonetici").GetBoolean());
        var (u, _, _) = await Yardim.Uye(uyg);
        Assert.False((await (await u.GetAsync("/api/ben")).Json()).GetProperty("yonetici").GetBoolean());
        Assert.Equal(HttpStatusCode.Forbidden, (await u.GetAsync("/api/yonetici/sikayetler")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await u.Gonder("/api/yonetici/engelle", new { hedef = "x" })).StatusCode);
        var kayit = await uyg.Istemci().Gonder("/api/kayit", new { kullanici = "yonetici.test", eposta = "kapmaya.calisan@deneme.test", sifre = "baska-sifre-12345", yas = true });
        Assert.Equal(HttpStatusCode.BadRequest, kayit.StatusCode);                    // yönetici adı kapılamaz
        Assert.Equal(HttpStatusCode.Unauthorized, (await uyg.Istemci().GetAsync("/api/yonetici/sikayetler")).StatusCode);
    }

    [Fact]
    public async Task Sikayet_gonderilir_tekrar_ve_kendine_olmaz_yonetici_gorur_ve_kapatir()
    {
        var (a, aad, _) = await Yardim.Uye(uyg); var (b, bad, _) = await Yardim.Uye(uyg);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.Gonder("/api/sikayet", new { hedef = aad, neden = "kendime şikâyet" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.Gonder("/api/sikayet", new { hedef = bad, neden = "k" })).StatusCode);          // çok kısa
        Assert.Equal(HttpStatusCode.NotFound, (await a.Gonder("/api/sikayet", new { hedef = "yok.boyle.biri", neden = "hakaret ediyor" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await a.Gonder("/api/sikayet", new { hedef = bad, neden = "Sohbette küfür ediyor" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await a.Gonder("/api/sikayet", new { hedef = bad, neden = "Yine küfür ediyor" })).StatusCode);   // açık şikâyet var
        Assert.Equal(HttpStatusCode.Unauthorized, (await uyg.Istemci().Gonder("/api/sikayet", new { hedef = bad, neden = "girişsiz" })).StatusCode);
        var y = await Yonetici();
        var liste = (await (await y.GetAsync("/api/yonetici/sikayetler")).Json()).EnumerateArray().ToArray();
        var s = liste.Single(x => x.GetProperty("hedef").GetString() == bad);
        Assert.Equal(aad, s.GetProperty("kimden").GetString()); Assert.Equal("Sohbette küfür ediyor", s.GetProperty("neden").GetString());
        Assert.Equal(HttpStatusCode.OK, (await y.Gonder("/api/yonetici/sikayet-kapat", new { id = s.GetProperty("id").GetInt32(), karar = "Uyarıldı" })).StatusCode);
        Assert.DoesNotContain((await (await y.GetAsync("/api/yonetici/sikayetler")).Json()).EnumerateArray(), x => x.GetProperty("hedef").GetString() == bad);
        Assert.Equal(HttpStatusCode.OK, (await a.Gonder("/api/sikayet", new { hedef = bad, neden = "Tekrar ettirdi" })).StatusCode);   // kapandıktan sonra yenisi açılabilir
    }

    [Fact]
    public async Task Engelleme_oturumu_dusurur_girisi_kapatir_sureli_engel_dolunca_acilir_sef_engellenince_sefilik_gecer()
    {
        var (sef, sad, _) = await Yardim.Uye(uyg);
        await sef.Gonder("/api/oda", new { ad = "Engel odası" });
        var kod = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("davetKodu").GetString();
        var (uye, uad, _) = await Yardim.Uye(uyg);
        await uye.Gonder("/api/oda/katil", new { kod });
        var y = await Yonetici();

        Assert.Equal(HttpStatusCode.OK, (await y.Gonder("/api/yonetici/engelle", new { hedef = sad, sebep = "Taciz", saat = 24 })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await sef.GetAsync("/api/ben")).StatusCode);           // açık oturum düştü
        var giris = await uyg.Istemci().Gonder("/api/giris", new { kullanici = sad, sifre = Yardim.Sifre });
        Assert.Equal(HttpStatusCode.Forbidden, giris.StatusCode); Assert.Contains("Taciz", (await giris.Json()).GetProperty("hata").GetString());
        var oda = await (await uye.GetAsync("/api/oda")).Json();
        Assert.Equal(uad, oda.GetProperty("uyeler").EnumerateArray().Single(m => m.GetProperty("sef").GetBoolean()).GetProperty("ad").GetString());   // şeflik devredildi
        Assert.DoesNotContain(oda.GetProperty("uyeler").EnumerateArray(), m => m.GetProperty("ad").GetString() == sad);

        uyg.Saat.Advance(TimeSpan.FromHours(25));                                                         // süreli engel bitti
        Assert.Equal(HttpStatusCode.OK, (await uyg.Istemci().Gonder("/api/giris", new { kullanici = sad, sifre = Yardim.Sifre })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await y.Gonder("/api/yonetici/engelle", new { hedef = uad, sebep = "Spam", saat = 0 })).StatusCode);   // süresiz
        uyg.Saat.Advance(TimeSpan.FromDays(10));
        Assert.Equal(HttpStatusCode.Forbidden, (await uyg.Istemci().Gonder("/api/giris", new { kullanici = uad, sifre = Yardim.Sifre })).StatusCode);
        var engelliler = (await (await y.GetAsync("/api/yonetici/engelliler")).Json()).EnumerateArray().Select(x => x.GetProperty("ad").GetString()).ToArray();
        Assert.Contains(uad, engelliler);
        Assert.Equal(HttpStatusCode.OK, (await y.Gonder("/api/yonetici/engel-kaldir", new { hedef = uad })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await uyg.Istemci().Gonder("/api/giris", new { kullanici = uad, sifre = Yardim.Sifre })).StatusCode);
    }

    [Fact]
    public async Task Yonetici_kendini_ya_da_baska_yoneticiyi_engelleyemez_gecersiz_hedef_404()
    {
        var y = await Yonetici();
        Assert.Equal(HttpStatusCode.BadRequest, (await y.Gonder("/api/yonetici/engelle", new { hedef = "yonetici.test", sebep = "x", saat = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await y.Gonder("/api/yonetici/engelle", new { hedef = "yok.boyle.biri", sebep = "x", saat = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await y.Gonder("/api/yonetici/engelle", new { hedef = "yok.boyle.biri", sebep = "x", saat = -5 })).StatusCode);
    }

    [Fact]
    public async Task Duyuru_yalniz_yonetici_koyar_herkes_okur_bos_metin_kaldirir_uzunluk_sinirlidir()
    {
        var y = await Yonetici(); var (u, _, _) = await Yardim.Uye(uyg);
        Assert.Equal(HttpStatusCode.Forbidden, (await u.Gonder("/api/yonetici/duyuru", new { metin = "sahte" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await y.Gonder("/api/yonetici/duyuru", new { metin = "Bu gece bakım var." })).StatusCode);
        Assert.Equal("Bu gece bakım var.", (await (await uyg.Istemci().GetAsync("/api/duyuru")).Json()).GetProperty("metin").GetString());   // girişsiz de okunur
        Assert.Equal(HttpStatusCode.BadRequest, (await y.Gonder("/api/yonetici/duyuru", new { metin = new string('x', 400) })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await y.Gonder("/api/yonetici/duyuru", new { metin = "" })).StatusCode);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, (await (await uyg.Istemci().GetAsync("/api/duyuru")).Json()).GetProperty("metin").ValueKind);
    }

    [Fact]
    public async Task Yonetici_eposta_durumunu_gorur_ayar_yoksa_test_iletisi_gonderilmez_uye_goremez()
    {
        var y = await Yonetici();
        var durum = await y.GetAsync("/api/yonetici/eposta-durum"); Assert.Equal(HttpStatusCode.OK, durum.StatusCode);
        Assert.False((await durum.Json()).GetProperty("smtp").GetBoolean());                                                       // testlerde SMTP yok: sahte gönderici
        Assert.Equal(HttpStatusCode.BadRequest, (await y.Gonder("/api/yonetici/eposta-test", new { kime = "ben@deneme.test" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await y.Gonder("/api/yonetici/eposta-test", new { kime = "gecersiz" })).StatusCode);
        var (uye, _, _) = await Yardim.Uye(uyg);
        Assert.Equal(HttpStatusCode.Forbidden, (await uye.GetAsync("/api/yonetici/eposta-durum")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await uye.Gonder("/api/yonetici/eposta-test", new { kime = "ben@deneme.test" })).StatusCode);
    }
}
