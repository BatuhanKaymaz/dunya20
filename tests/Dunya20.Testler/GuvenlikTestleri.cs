using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Dunya20.Testler;

[Collection("uygulama")]
public class GuvenlikTestleri(Uygulama uyg)
{
    [Fact]
    public async Task Cevaplarda_guvenlik_basliklari_var()
    {
        var r = await uyg.Istemci().GetAsync("/api/ben");
        var csp = r.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("default-src 'self'", csp);
        Assert.Contains("frame-ancestors 'none'", csp);
        Assert.Contains("object-src 'none'", csp);
        // tarayıcı yalnızca kendi sitemize ve ayarlı ses sunucusuna bağlanabilir
        Assert.Contains("connect-src 'self' ws://ses.test:7880 http://ses.test:7880", csp);
        Assert.Equal("nosniff", r.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("strict-origin-when-cross-origin", r.Headers.GetValues("Referrer-Policy").Single());
        Assert.Equal("DENY", r.Headers.GetValues("X-Frame-Options").Single());
    }
}

[Collection("uygulama")]
public class OturumAnahtariTestleri(Uygulama uyg)
{
    [Fact]
    public async Task Oturum_anahtarlari_veritabaninda_saklanir()
    {
        await Yardim.Uye(uyg);   // giriş çerezi üretir, anahtar oluşur
        using var kapsam = uyg.Services.CreateScope();
        var db = kapsam.ServiceProvider.GetRequiredService<Dunya20.Veri.DunyaDb>();
        Assert.True(await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AnyAsync(db.DataProtectionKeys));
    }
}
