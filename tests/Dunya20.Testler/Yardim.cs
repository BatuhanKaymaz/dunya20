using Microsoft.AspNetCore.SignalR.Client;
using System.Net.Http.Json;
using System.Text.Json;

namespace Dunya20.Testler;

public static class Yardim
{
    public const string Sifre = "deneme-sifresi-1";
    static int _sayac;
    public static string Ad() => "t" + Interlocked.Increment(ref _sayac) + Guid.NewGuid().ToString("N")[..6];

    public static Task<HttpResponseMessage> Gonder(this HttpClient c, string yol, object? govde = null) =>
        c.PostAsJsonAsync(yol, govde ?? new { });

    public static async Task<JsonElement> Json(this HttpResponseMessage r) =>
        JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.Clone();

    /// <summary>Girişte verilen çerez (tarayıcıdaki gibi SignalR de aynı çerezi kullanır; ikinci giriş tek oturum kuralıyla ilkini düşürürdü).</summary>
    public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> Cerezler = new();

    public static async Task<(HttpClient istemci, string ad, string kurtarma)> Uye(Uygulama uyg, string? ad = null)
    {
        var c = uyg.Istemci(); ad ??= Ad();
        var kayit = await c.Gonder("/api/kayit", new { kullanici = ad, eposta = ad + "@deneme.test", sifre = Sifre, yas = true });
        kayit.EnsureSuccessStatusCode();
        var kod = (await kayit.Json()).GetProperty("kurtarmaKodu").GetString()!;
        var giris = await c.Gonder("/api/giris", new { kullanici = ad, sifre = Sifre }); giris.EnsureSuccessStatusCode();
        Cerezler[ad] = string.Join("; ", giris.Headers.GetValues("Set-Cookie").Select(x => x.Split(';')[0]));
        return (c, ad, kod);
    }
}

public static class HubYardim
{
    /// <summary>Giriş çerezini alıp SignalR bağlantısına verir (LongPolling, test sunucusu üzerinden).</summary>
    public static async Task<Microsoft.AspNetCore.SignalR.Client.HubConnection> Bagla(Uygulama uyg, string ad, Action<string, string>? mesajGelince = null)
    {
        if (!Yardim.Cerezler.TryGetValue(ad, out var cerez))
        {
            var ham = uyg.CreateClient();
            var r = await ham.PostAsJsonAsync("/api/giris", new { kullanici = ad, sifre = Yardim.Sifre });
            r.EnsureSuccessStatusCode();
            cerez = string.Join("; ", r.Headers.GetValues("Set-Cookie").Select(c => c.Split(';')[0]));
        }
        var b = new Microsoft.AspNetCore.SignalR.Client.HubConnectionBuilder()
            .WithUrl(new Uri(uyg.Server.BaseAddress, "/hub/oda"), o =>
            {
                o.HttpMessageHandlerFactory = _ => uyg.Server.CreateHandler();
                o.Transports = Microsoft.AspNetCore.Http.Connections.HttpTransportType.LongPolling;
                o.Headers["Cookie"] = cerez;
            }).Build();
        if (mesajGelince is not null)
            b.On<System.Text.Json.JsonElement>("Mesaj", m => mesajGelince(m.GetProperty("ad").GetString()!, m.GetProperty("metin").GetString()!));
        return b;
    }
}
