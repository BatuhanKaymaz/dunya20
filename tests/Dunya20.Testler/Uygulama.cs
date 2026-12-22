using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Testcontainers.PostgreSql;
using Microsoft.Extensions.DependencyInjection;
using Dunya20.Web;
using Dunya20.Oyun;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace Dunya20.Testler;

/// <summary>Bütün testler tek PostgreSQL kapsayıcısını paylaşır; her test kendi kullanıcı adlarını kullanır.</summary>
public sealed class Uygulama : WebApplicationFactory<Program>, IAsyncLifetime
{
    public SahteSes Ses { get; } = new();
    public FakeTimeProvider Saat { get; } = new(DateTimeOffset.UtcNow);
    public SahteRastgele Zar { get; } = new();
    public SahteEposta Eposta { get; } = new();
    readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:17").Build();

    public async Task InitializeAsync() => await _db.StartAsync();
    async Task IAsyncLifetime.DisposeAsync() { await base.DisposeAsync(); await _db.DisposeAsync(); }

    protected override void ConfigureWebHost(IWebHostBuilder b)
    {
        b.UseEnvironment("Testing");
        b.UseSetting("ConnectionStrings:Postgres", _db.GetConnectionString());
        b.UseSetting("HizSiniri:KayitSaatlik", "10000"); b.UseSetting("HizSiniri:ApiDakika", "100000"); b.UseSetting("Oyun:YilSaati", "168"); b.UseSetting("Yonetici:Adlar:0", "yonetici.test"); b.UseSetting("Yonetici:Sifre", "yonetici-test-sifresi-1");
        b.UseSetting("HizSiniri:KimlikDakika", "10000");
        b.UseSetting("LiveKit:Url", "ws://ses.test:7880");
        b.UseSetting("LiveKit:ApiKey", "devkey");
        b.UseSetting("LiveKit:ApiSecret", "secret-secret-secret-secret-secret-12");
        b.ConfigureServices(h => { h.AddSingleton<ISesYonetimi>(Ses); h.AddSingleton<TimeProvider>(Saat); h.AddSingleton<IRastgele>(Zar); h.AddSingleton<IEpostaGondericisi>(Eposta); });
    }

    public HttpClient Istemci() => CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
}

[CollectionDefinition("uygulama")]
public class UygulamaKoleksiyonu : ICollectionFixture<Uygulama> { }

/// <summary>Gönderilen e-postaları bellekte tutar; testler bağlantıyı buradan okur.</summary>
public sealed class SahteEposta : IEpostaGondericisi
{
    public record Posta(string Kime, string Konu, string Govde);
    readonly System.Collections.Concurrent.ConcurrentQueue<Posta> _kutu = new();
    public Task GonderAsync(string kime, string konu, string govde) { _kutu.Enqueue(new Posta(kime.ToLowerInvariant(), konu, govde)); return Task.CompletedTask; }
    public Posta? Son(string kime) => _kutu.Reverse().FirstOrDefault(p => p.Kime == kime.ToLowerInvariant());
    public int Say(string kime) => _kutu.Count(p => p.Kime == kime.ToLowerInvariant());
}

/// <summary>LiveKit'e giden moderasyon çağrılarını kaydeder.</summary>
public sealed class SahteSes : ISesYonetimi
{
    public System.Collections.Concurrent.ConcurrentQueue<string> Cagrilar { get; } = new();
    public Task SusturAsync(int oda, Guid kim, bool sustur) { Cagrilar.Enqueue($"sustur:{oda}:{kim}:{sustur}"); return Task.CompletedTask; }
    public Task CikarAsync(int oda, Guid kim) { Cagrilar.Enqueue($"cikar:{oda}:{kim}"); return Task.CompletedTask; }
}

/// <summary>Şans gerektiren görevleri (sefer) testte belirlenebilir kılar.</summary>
public sealed class SahteRastgele : IRastgele
{
    public double Deger { get; set; } = 0.9;
    public double Sonraki() => Deger;
}
