using Dunya20.Web;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Dunya20.Testler;

public class UretimKontrolTestleri
{
    static IConfiguration Ayar(params (string, string?)[] d) => new ConfigurationBuilder().AddInMemoryCollection(d.Select(x => new KeyValuePair<string, string?>(x.Item1, x.Item2))).Build();

    [Fact]
    public void Eposta_zorunlulugu_bayrakla_kapatilabilir() => Assert.DoesNotContain(UretimKontrolu.Hatalar(Ayar(("Yayin:EpostaZorunlu", "false"))), x => x.Contains("Eposta"));

    [Fact]
    public void Temiz_uretim_ayari_hata_vermez()
    {
        Assert.Empty(UretimKontrolu.Hatalar(Ayar(("Yonetici:Adlar:0", "siteyoneticisi"), ("Yonetici:Sifre", "uzun-ve-ozel-bir-sifre-91"), ("Eposta:Sunucu", "smtp.ornek.com"), ("Eposta:Gonderen", "no-reply@ornek.com"), ("LiveKit:Url", "wss://ses.ornek.com"), ("LiveKit:ApiKey", "APIabcdef"), ("LiveKit:ApiSecret", "x9Qm2vLr7TkP4sWz8Bn3Dc6Fh1Jy5Ug0Aa"))));
        Assert.Contains(UretimKontrolu.Hatalar(Ayar()), x => x.Contains("Eposta"));    // e-posta (SMTP) yayında zorunlu
    }

    [Fact]
    public void Demo_sifreleri_kisa_sifreler_ve_gelistirme_ses_anahtari_uretimde_reddedilir()
    {
        var h = UretimKontrolu.Hatalar(Ayar(("Yonetici:Adlar:0", "admin2"), ("Yonetici:Sifre", "gezinti-sifresi-1"), ("LiveKit:Url", "wss://x"), ("LiveKit:ApiKey", "devkey"), ("LiveKit:ApiSecret", "dunya20-yerel-ses-anahtari-0123456789abcdef")));
        Assert.Contains(h, x => x.Contains("Yonetici:Sifre"));
        Assert.Contains(h, x => x.Contains("LiveKit:ApiKey"));
        Assert.Contains(h, x => x.Contains("LiveKit:ApiSecret"));
        Assert.Contains(UretimKontrolu.Hatalar(Ayar(("Yonetici:Adlar:0", "admin2"), ("Yonetici:Sifre", "kisa-sifre"))), x => x.Contains("12"));
        Assert.Contains(UretimKontrolu.Hatalar(Ayar(("Yonetici:Adlar:0", "admin2"))), x => x.Contains("Yonetici:Sifre"));

    }
}
