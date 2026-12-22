using System.Net;
using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Dunya20.Testler;

[Collection("uygulama")]
public class HesapSilmeTestleri(Uygulama uyg)
{
    [Fact]
    public async Task Hesap_silme_sifre_ister_dogruysa_hesabi_ve_kisisel_verileri_siler()
    {
        var (c, ad, _) = await Yardim.Uye(uyg);
        Assert.Equal(HttpStatusCode.Unauthorized, (await uyg.Istemci().Gonder("/api/hesap-sil", new { sifre = Yardim.Sifre })).StatusCode);   // girişsiz
        var yanlis = await c.Gonder("/api/hesap-sil", new { sifre = "yanlis-sifre-123" });
        Assert.Equal(HttpStatusCode.Forbidden, yanlis.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/ben")).StatusCode);                          // hâlâ giriş yapılı, hesap duruyor
        Assert.Equal(HttpStatusCode.OK, (await c.Gonder("/api/hesap-sil", new { sifre = Yardim.Sifre })).StatusCode);
        uyg.Saat.Advance(TimeSpan.FromSeconds(5));                                                          // sahte saatte çerez doğrulaması için süre geçsin (gerçekte hep geçer)
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/ben")).StatusCode);                // oturum da kapandı
        Assert.Equal(HttpStatusCode.Unauthorized, (await uyg.Istemci().Gonder("/api/giris", new { kullanici = ad, sifre = Yardim.Sifre })).StatusCode);
        using var k = uyg.Services.CreateScope();
        var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
        Assert.False(await db.Users.AnyAsync(u => u.UserName == ad));
        Assert.Equal(0, await db.Oyuncular.CountAsync(o => !db.Users.Any(u => u.Id == o.Id)));               // yetim oyuncu satırı kalmadı
    }

    [Fact]
    public async Task Hesap_silme_sef_ise_seflik_devreder_mesajlar_sikayetler_ve_kronik_adlari_temizlenir()
    {
        var (sef, sad, _) = await Yardim.Uye(uyg);
        await sef.Gonder("/api/oda", new { ad = "Silme odası" });
        var oda = await (await sef.GetAsync("/api/oda")).Json();
        var (uye, uad, _) = await Yardim.Uye(uyg);
        await uye.Gonder("/api/oda/katil", new { kod = oda.GetProperty("davetKodu").GetString() });
        int odaId = oda.GetProperty("id").GetInt32();
        using (var k = uyg.Services.CreateScope())
        {
            var db = k.ServiceProvider.GetRequiredService<DunyaDb>();
            var sid = (await db.Users.SingleAsync(u => u.UserName == sad)).Id;
            db.Mesajlar.Add(new Mesaj { OyuncuId = sid, OdaId = odaId, Metin = "merhaba", Zaman = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
        }
        await uye.Gonder("/api/sikayet", new { hedef = sad, neden = "deneme şikâyeti" });
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/hesap-sil", new { sifre = Yardim.Sifre })).StatusCode);
        var yeni = await (await uye.GetAsync("/api/oda")).Json();
        Assert.Equal(uad, yeni.GetProperty("uyeler").EnumerateArray().Single(m => m.GetProperty("sef").GetBoolean()).GetProperty("ad").GetString());   // şeflik devredildi
        using var kapsam = uyg.Services.CreateScope();
        var d = kapsam.ServiceProvider.GetRequiredService<DunyaDb>();
        Assert.Equal(0, await d.Mesajlar.CountAsync(m => m.OdaId == odaId && m.Metin == "merhaba"));          // mesajları silindi
        Assert.Equal(0, await d.Sikayetler.CountAsync(s => s.Neden == "deneme şikâyeti"));                   // hakkındaki şikâyet silindi
        Assert.DoesNotContain(await d.Kronikler.Where(x => x.OdaId == odaId).Select(x => x.Metin).ToListAsync(), m => m.Contains(sad));   // kronikte adı kalmadı
    }

    [Fact]
    public async Task Yalniz_kalan_sef_hesabini_silince_oda_kapanir_yonetici_hesabi_silinemez()
    {
        var (sef, _, _) = await Yardim.Uye(uyg);
        await sef.Gonder("/api/oda", new { ad = "Tek kişilik" });
        var odaId = (await (await sef.GetAsync("/api/oda")).Json()).GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/hesap-sil", new { sifre = Yardim.Sifre })).StatusCode);
        using (var k = uyg.Services.CreateScope())
            Assert.False(await k.ServiceProvider.GetRequiredService<DunyaDb>().Odalar.AnyAsync(o => o.Id == odaId));
        var y = uyg.Istemci();
        await y.Gonder("/api/giris", new { kullanici = "yonetici.test", sifre = "yonetici-test-sifresi-1" });
        Assert.Equal(HttpStatusCode.BadRequest, (await y.Gonder("/api/hesap-sil", new { sifre = "yonetici-test-sifresi-1" })).StatusCode);
    }
}
