using System.Net;
using Dunya20.Oyun;
using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Dunya20.Testler;

[Collection("uygulama")]
public class SohbetEkTestleri(Uygulama uyg)
{
    [Theory]
    [InlineData("amk sen ne yapıyorsun", "*** sen ne yapıyorsun")]
    [InlineData("Orospu çocuğu", "****** çocuğu")]
    [InlineData("s1ktir git", "****** git")]
    [InlineData("a.m.k", "*****")]
    [InlineData("merhaba arkadaşlar, sıkıntı yok", "merhaba arkadaşlar, sıkıntı yok")]      // masum kelimeler dokunulmaz
    [InlineData("Samsun'da güzel bir gün, kitap okudum", "Samsun'da güzel bir gün, kitap okudum")]
    [InlineData("götürelim hepsini", "götürelim hepsini")]
    public void Kufur_filtresi_yasakli_sozcukleri_yildizlar_masum_kelimelere_dokunmaz(string girdi, string beklenen) =>
        Assert.Equal(beklenen, KufurFiltresi.Temizle(girdi));

    async Task<(HttpClient sef, string sefAd, HttpClient uye, string uyeAd, Guid uyeId, int odaId)> Oda()
    {
        var (sef, sad, _) = await Yardim.Uye(uyg);
        await sef.Gonder("/api/oda", new { ad = "Sohbet ek " + sad });
        var oda = await (await sef.GetAsync("/api/oda")).Json();
        var (uye, uad, _) = await Yardim.Uye(uyg);
        await uye.Gonder("/api/oda/katil", new { kod = oda.GetProperty("davetKodu").GetString() });
        Guid id; using (var k = uyg.Services.CreateScope()) id = (await k.ServiceProvider.GetRequiredService<DunyaDb>().Users.SingleAsync(u => u.UserName == uad)).Id;
        return (sef, sad, uye, uad, id, oda.GetProperty("id").GetInt32());
    }

    async Task<(Sonuc, MesajGorunumu?)> Yaz(Guid kim, string metin, string? kanal = null)
    {
        using var k = uyg.Services.CreateScope();
        var (s, _, m) = await k.ServiceProvider.GetRequiredService<SohbetKurallari>().GonderAsync(kim, metin, kanal);
        return (s, m);
    }

    [Fact]
    public async Task Sohbet_mesajindaki_kufur_kaydedilmeden_yildizlanir()
    {
        var (_, _, _, _, uyeId, _) = await Oda();
        var (s, m) = await Yaz(uyeId, "sen orospu musun");
        Assert.True(s.Tamam); Assert.Equal("sen ****** musun", m!.Metin);
    }

    [Fact]
    public async Task Atalar_kanalina_yalniz_ata_ruhlari_yazar_herkes_okur_mesajlar_kanal_bilgisiyle_gelir()
    {
        var (sef, _, uye, uad, uyeId, _) = await Oda();
        var (red, _) = await Yaz(uyeId, "atalar duyuyor mu", "atalar");
        Assert.Equal(403, red.Kod);                                                                    // canlı oyuncu atalar kanalına yazamaz
        using (var k = uyg.Services.CreateScope()) { var db = k.ServiceProvider.GetRequiredService<DunyaDb>(); (await db.Oyuncular.SingleAsync(o => o.Id == uyeId)).Durum = "ata"; await db.SaveChangesAsync(); }
        var (ok, m) = await Yaz(uyeId, "burdayız", "atalar");
        Assert.True(ok.Tamam); Assert.Equal("atalar", m!.Kanal);
        var (normal, m2) = await Yaz(uyeId, "ben de normal yazabilirim");                              // ata ruhu normal sohbete de yazabilir
        Assert.True(normal.Tamam); Assert.Equal("oda", m2!.Kanal);
        var gecmis = (await (await sef.GetAsync("/api/mesajlar")).Json()).EnumerateArray().ToArray();    // şef (canlı) atalar mesajını okur
        Assert.Contains(gecmis, x => x.GetProperty("metin").GetString() == "burdayız" && x.GetProperty("kanal").GetString() == "atalar");
        Assert.Equal(400, (await Yaz(uyeId, "x", "gizli")).Item1.Kod);                                // geçersiz kanal
    }

    [Fact]
    public async Task Oyuncu_engelleme_gecmis_mesajlari_gizler_kaldirinca_geri_gelir()
    {
        var (sef, _, uye, uad, uyeId, _) = await Oda();
        await Yaz(uyeId, "selam şef");
        Assert.Contains((await (await sef.GetAsync("/api/mesajlar")).Json()).EnumerateArray(), x => x.GetProperty("ad").GetString() == uad);
        Assert.Equal(HttpStatusCode.BadRequest, (await sef.Gonder("/api/oyuncu-engel", new { hedef = (await (await sef.GetAsync("/api/ben")).Json()).GetProperty("kullanici").GetString(), engelle = true })).StatusCode);   // kendini
        Assert.Equal(HttpStatusCode.NotFound, (await sef.Gonder("/api/oyuncu-engel", new { hedef = "yok.boyle.biri", engelle = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/oyuncu-engel", new { hedef = uad, engelle = true })).StatusCode);
        Assert.Equal(new[] { uad }, (await (await sef.GetAsync("/api/engellediklerim")).Json()).EnumerateArray().Select(x => x.GetString()).ToArray());
        Assert.DoesNotContain((await (await sef.GetAsync("/api/mesajlar")).Json()).EnumerateArray(), x => x.GetProperty("ad").GetString() == uad);   // gizlendi
        Assert.Contains((await (await uye.GetAsync("/api/mesajlar")).Json()).EnumerateArray(), x => x.GetProperty("ad").GetString() == uad);          // engellenen kendi mesajını görür; engel tek yönlü
        Assert.Equal(HttpStatusCode.OK, (await sef.Gonder("/api/oyuncu-engel", new { hedef = uad, engelle = false })).StatusCode);
        Assert.Empty((await (await sef.GetAsync("/api/engellediklerim")).Json()).EnumerateArray());
        Assert.Contains((await (await sef.GetAsync("/api/mesajlar")).Json()).EnumerateArray(), x => x.GetProperty("ad").GetString() == uad);
    }
}
