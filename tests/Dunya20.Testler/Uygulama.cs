using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Testcontainers.PostgreSql;
using Microsoft.Extensions.DependencyInjection;
using Dunya20.Web;
using Xunit;

namespace Dunya20.Testler;

/// <summary>Bütün testler tek PostgreSQL kapsayıcısını paylaşır; her test kendi kullanıcı adlarını kullanır.</summary>
public sealed class Uygulama : WebApplicationFactory<Program>, IAsyncLifetime
{
    public SahteSes Ses { get; } = new();
    readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:17").Build();

    public async Task InitializeAsync() => await _db.StartAsync();
    async Task IAsyncLifetime.DisposeAsync() { await base.DisposeAsync(); await _db.DisposeAsync(); }

    protected override void ConfigureWebHost(IWebHostBuilder b)
    {
        b.UseEnvironment("Testing");
        b.UseSetting("ConnectionStrings:Postgres", _db.GetConnectionString());
        b.UseSetting("HizSiniri:KayitSaatlik", "10000");
        b.UseSetting("HizSiniri:KimlikDakika", "10000");
        b.UseSetting("LiveKit:Url", "ws://ses.test:7880");
        b.UseSetting("LiveKit:ApiKey", "devkey");
        b.UseSetting("LiveKit:ApiSecret", "secret-secret-secret-secret-secret-12");
        b.ConfigureServices(h => h.AddSingleton<ISesYonetimi>(Ses));
    }

    public HttpClient Istemci() => CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
}

[CollectionDefinition("uygulama")]
public class UygulamaKoleksiyonu : ICollectionFixture<Uygulama> { }

/// <summary>LiveKit'e giden moderasyon çağrılarını kaydeder.</summary>
public sealed class SahteSes : ISesYonetimi
{
    public System.Collections.Concurrent.ConcurrentQueue<string> Cagrilar { get; } = new();
    public Task SusturAsync(int oda, Guid kim, bool sustur) { Cagrilar.Enqueue($"sustur:{oda}:{kim}:{sustur}"); return Task.CompletedTask; }
    public Task CikarAsync(int oda, Guid kim) { Cagrilar.Enqueue($"cikar:{oda}:{kim}"); return Task.CompletedTask; }
}
