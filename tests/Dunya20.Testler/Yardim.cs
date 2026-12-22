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

    public static async Task<(HttpClient istemci, string ad, string kurtarma)> Uye(Uygulama uyg, string? ad = null)
    {
        var c = uyg.Istemci(); ad ??= Ad();
        var kayit = await c.Gonder("/api/kayit", new { kullanici = ad, sifre = Sifre, yas = true });
        kayit.EnsureSuccessStatusCode();
        var kod = (await kayit.Json()).GetProperty("kurtarmaKodu").GetString()!;
        (await c.Gonder("/api/giris", new { kullanici = ad, sifre = Sifre })).EnsureSuccessStatusCode();
        return (c, ad, kod);
    }
}
