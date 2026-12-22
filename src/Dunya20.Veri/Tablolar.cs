using Microsoft.AspNetCore.Identity;

namespace Dunya20.Veri;

public class Kullanici : IdentityUser<Guid>
{
    /// <summary>Kurtarma kodunun özeti; kodun kendisi saklanmaz.</summary>
    public string? KurtarmaOzeti { get; set; }
    public bool YasOnay { get; set; }
    public DateTimeOffset Kayit { get; set; } = DateTimeOffset.UtcNow;
}

public static class Meslekler
{
    public const string Cirak = "cirak";
    public static readonly string[] Hepsi = ["avci", "toplayici", "oduncu", "insaatci", "sifaci", "tasusta", "izci"];
    public static bool Gecerli(string m) => Hepsi.Contains(m);
}

/// <summary>Kullanıcının oyundaki karakteri. Aynı anda en fazla bir odada bulunur.</summary>
public class Oyuncu
{
    public Guid Id { get; set; }
    public Kullanici? Kullanici { get; set; }
    public int? OdaId { get; set; }
    public Oda? Oda { get; set; }
    public string Meslek { get; set; } = Meslekler.Cirak;
    public string? Tercih { get; set; }
    public string Durum { get; set; } = "yasiyor";
    public bool Susturuldu { get; set; }
    public DateTimeOffset? OdayaKatilma { get; set; }
    public DateTimeOffset? MeslekDegisimi { get; set; }
}

public class Oda
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public Guid SefId { get; set; }
    public string DavetKodu { get; set; } = "";
    public DateTimeOffset Olusturma { get; set; } = DateTimeOffset.UtcNow;
    public List<Oyuncu> Oyuncular { get; set; } = [];
}

public class Kronik
{
    public long Id { get; set; }
    public int OdaId { get; set; }
    public string Metin { get; set; } = "";
    public DateTimeOffset Zaman { get; set; } = DateTimeOffset.UtcNow;
}

public class Mesaj
{
    public long Id { get; set; }
    public int OdaId { get; set; }
    public Oda? Oda { get; set; }
    public Guid OyuncuId { get; set; }
    public string Metin { get; set; } = "";
    public DateTimeOffset Zaman { get; set; } = DateTimeOffset.UtcNow;
    public bool Silindi { get; set; }
}
