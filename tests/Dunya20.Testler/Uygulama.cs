using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Testcontainers.PostgreSql;
using Xunit;

namespace Dunya20.Testler;

/// <summary>Bütün testler tek PostgreSQL kapsayıcısını paylaşır; her test kendi kullanıcı adlarını kullanır.</summary>
public sealed class Uygulama : WebApplicationFactory<Program>, IAsyncLifetime
{
    readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:17").Build();

    public async Task InitializeAsync() => await _db.StartAsync();
    async Task IAsyncLifetime.DisposeAsync() { await base.DisposeAsync(); await _db.DisposeAsync(); }

    protected override void ConfigureWebHost(IWebHostBuilder b)
    {
        b.UseEnvironment("Testing");
        b.UseSetting("ConnectionStrings:Postgres", _db.GetConnectionString());
        b.UseSetting("HizSiniri:KayitSaatlik", "10000");
        b.UseSetting("HizSiniri:KimlikDakika", "10000");
    }

    public HttpClient Istemci() => CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
}

[CollectionDefinition("uygulama")]
public class UygulamaKoleksiyonu : ICollectionFixture<Uygulama> { }
