using System.Text;
using System.Text.RegularExpressions;

namespace Dunya20.Oyun;

/// <summary>Sohbet ve kabile tanıtımı için basit küfür filtresi: yasaklı sözcükleri yıldızlar. Sayı/sembol ikameleri (s1ktir, a.m.k) yakalanır; "sıkıntı", "götürmek" gibi masum kelimelere dokunmaz.</summary>
public static class KufurFiltresi
{
    static readonly string[] Kokler = ["amk", "aq", "amq", "oç", "orospu", "piç", "siktir", "sikerim", "sikeyim", "sikik", "sik", "yarrak", "göt", "götveren", "ibne", "puşt", "pezevenk", "kahpe", "amına", "amina", "amını", "amcık", "amcik"];

    static readonly Regex Desen = Olustur();

    static Regex Olustur()
    {
        var alt = string.Join("|", Kokler.OrderByDescending(k => k.Length).Select(k =>
            string.Join(@"[.\-_*]*", k.Select(c => Regex.Escape(c.ToString()))) + (k == "göt" ? "(?:ü|ün|ünü|e|ten|ler)?" : "")));
        return new Regex($@"(?<![\p{{L}}\p{{N}}])(?:{alt})(?![\p{{L}}\p{{N}}])", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    }

    static char Norm(char c) => char.ToLowerInvariant(c) switch { '0' => 'o', '1' => 'i', '3' => 'e', '4' => 'a', '5' => 's', '@' => 'a', '$' => 's', '!' => 'i', var k => k };

    public static string Temizle(string? metin)
    {
        if (string.IsNullOrEmpty(metin)) return metin ?? "";
        var norm = new string(metin.Select(Norm).ToArray());                              // her karakter bire bir eşlenir: yer değiştirme indeksleri korur
        var sb = new StringBuilder(metin);
        foreach (Match m in Desen.Matches(norm)) for (var i = m.Index; i < m.Index + m.Length; i++) sb[i] = '*';
        return sb.ToString();
    }
}
