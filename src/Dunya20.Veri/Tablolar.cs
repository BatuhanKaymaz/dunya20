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
    public static readonly string[] Hepsi = ["avci", "toplayici", "oduncu", "insaatci", "sifaci", "tasusta", "izci", "asker"];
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

    // --- köy durumu: ortak ambar ve gelişim ---
    public int Yil { get; set; } = 1;
    public string Cag { get; set; } = "cag1";
    public decimal Yiyecek { get; set; }
    public decimal Odun { get; set; }
    public decimal Tas { get; set; }
    public decimal Ot { get; set; }
    public decimal KesifPuani { get; set; }
    public int Barinak { get; set; }
    public decimal Moral { get; set; } = 70;
    public decimal Suru { get; set; } = 1;
    public int GelisimPuani { get; set; }
    /// <summary>Askerlerin talim ve devriyeleriyle biriken savunma/saldırı gücü (savaşta kullanılacak).</summary>
    public decimal OrduGucu { get; set; }
    /// <summary>Üretilen kaynağın henüz puana çevrilmemiş kısmı (her 100 birim = 1 gelişim puanı).</summary>
    public decimal UretimSayaci { get; set; }
    public List<string> Kesifler { get; set; } = [];
    public string? YukseltHedefi { get; set; }
    public string? Ipucu { get; set; }
}

public class Bina
{
    public int Id { get; set; }
    public int OdaId { get; set; }
    public string Tur { get; set; } = "";
    public int Seviye { get; set; }
}

/// <summary>Bir oyuncunun başlattığı görev. Süreyi sunucu tutar.</summary>
public class Gorev
{
    public long Id { get; set; }
    public Guid OyuncuId { get; set; }
    public int OdaId { get; set; }
    public string Kod { get; set; } = "";
    public string? Hedef { get; set; }
    public DateTimeOffset Baslangic { get; set; }
    public DateTimeOffset Bitis { get; set; }
    public bool Toplandi { get; set; }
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
