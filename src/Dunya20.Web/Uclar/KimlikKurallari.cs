using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Dunya20.Web.Uclar;

public static partial class KimlikKurallari
{
    public static readonly string[] Ayrilmis = ["admin", "dunya20official"];
    [GeneratedRegex("^[a-z0-9_.]{3,20}$")] private static partial Regex AdDeseni();

    /// <summary>Küçük harfe çevirir; geçersizse null döner.</summary>
    public static string? Ad(string? ham)
    {
        var ad = (ham ?? "").Trim().TrimStart('@').ToLowerInvariant();
        return AdDeseni().IsMatch(ad) ? ad : null;
    }

    const string Harfler = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";   // karışan karakterler yok

    public static string YeniKurtarmaKodu()
    {
        var parcalar = Enumerable.Range(0, 4).Select(_ => new string(Enumerable.Range(0, 4).Select(_ => Harfler[RandomNumberGenerator.GetInt32(Harfler.Length)]).ToArray()));
        return string.Join('-', parcalar);
    }

    public static string KodOzetiGirdisi(string? kod) => new((kod ?? "").ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
}
