using System.Globalization;

namespace Dunya20.Oyun;

/// <summary>Mevsimler: oyun yılı dört eşit parçaya bölünür (1 yıl = 1 gerçek hafta, her mevsim yaklaşık 42 saat). Mevsim, ödülleri ve avlanılan hayvanlarla toplanan bitkileri etkiler.</summary>
public static class Mevsimler
{
    public static readonly string[] Kodlar = ["ilkbahar", "yaz", "sonbahar", "kis"];
    public static string Ad(string kod) => kod switch { "ilkbahar" => "İlkbahar", "yaz" => "Yaz", "sonbahar" => "Sonbahar", _ => "Kış" };
    public static string Simge(string kod) => kod switch { "ilkbahar" => "🌸", "yaz" => "☀️", "sonbahar" => "🍂", _ => "❄️" };

    public static TimeSpan YilSuresi(Microsoft.Extensions.Configuration.IConfiguration ayar)
        => TimeSpan.FromHours(double.TryParse(ayar["Oyun:YilSaati"], CultureInfo.InvariantCulture, out var sa) && sa > 0 ? sa : 168);

    /// <summary>Yılın hangi diliminde olunduğuna göre mevsim kodu.</summary>
    public static string Bul(DateTimeOffset? yilBaslangic, DateTimeOffset simdi, TimeSpan yilSuresi)
    {
        if (yilBaslangic is not { } b) return "ilkbahar";
        var oran = Math.Clamp((simdi - b).TotalSeconds / yilSuresi.TotalSeconds, 0, 0.999999);
        return Kodlar[(int)Math.Floor(oran * 4)];
    }

    /// <summary>Anlık görev ödülü çarpanı: bitkiler ilkbaharda, meyve ve hasat sonbaharda bol; kışın toplama ve av zordur, odun kıymetlidir.</summary>
    public static decimal Carpan(string mevsim, string tur, string mod) => (mevsim, tur, mod) switch
    {
        ("ilkbahar", "ot", _) => 1.3m, ("ilkbahar", "yiyecek", "topla") => 0.9m,
        ("yaz", "yiyecek", "topla") => 1.2m,
        ("sonbahar", "yiyecek", "topla") => 1.4m, ("sonbahar", "yiyecek", "av") => 1.2m, ("sonbahar", "odun", _) => 1.1m,
        ("kis", "yiyecek", "topla") => 0.6m, ("kis", "ot", _) => 0.6m, ("kis", "yiyecek", "av") => 0.8m, ("kis", "odun", _) => 1.2m,
        _ => 1m,
    };

    /// <summary>Mevsime göre avlanılan hayvanlar ve toplanan bitkiler (simge havuzu).</summary>
    public static string? Simgeler(string mevsim, string tur, string mod)
    {
        if (mod == "av") return mevsim switch { "ilkbahar" => "🐇,🦆", "yaz" => "🦌,🐇", "sonbahar" => "🐗,🦌", _ => "🐺,🐻" };
        if (mod == "topla" && tur is "ot" or "yiyecek") return mevsim switch { "ilkbahar" => "🌸,🌼,🌿", "yaz" => "🍓,🍒,🌿", "sonbahar" => "🍄,🍂,🌰", _ => "🌰,🥜" };
        return null;
    }

    public static string Ipucu(string mevsim) => mevsim switch
    {
        "ilkbahar" => "İlkbahar: otlar ve çiçekler bol (şifalı ot ×1,3); avda tavşan ve kuşlar.",
        "yaz" => "Yaz: meyve ve kökler bol (toplanan yiyecek ×1,2); avda geyik ve tavşan.",
        "sonbahar" => "Sonbahar: hasat ve av zamanı (toplama ×1,4, av ×1,2); avda yaban domuzu ve geyik.",
        _ => "Kış: toplama ve av zor (×0,6–0,8), odun kıymetli (×1,2); avda kurt ve ayı.",
    };
}
