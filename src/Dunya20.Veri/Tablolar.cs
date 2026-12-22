using Microsoft.AspNetCore.Identity;

namespace Dunya20.Veri;

public class Kullanici : IdentityUser<Guid>
{
    /// <summary>Kurtarma kodunun özeti; kodun kendisi saklanmaz.</summary>
    public string? KurtarmaOzeti { get; set; }
    public bool YasOnay { get; set; }
    public DateTimeOffset Kayit { get; set; } = DateTimeOffset.UtcNow;
}

public record MeslekTanimi(string Kod, string Ad, int Cag);

/// <summary>Meslekler çağlara bağlıdır: bir meslek, odanın çağı ona ulaşınca şef tarafından verilebilir.</summary>
public static class Meslekler
{
    public const string Cirak = "cirak";
    /// <summary>Şefin sabit rolü: üretim mesleği edinemez, diplomasiyle ilgilenir. Katalogda yoktur; şef tarafından verilemez.</summary>
    public const string Sef = "sef";
    public static readonly MeslekTanimi[] Katalog =
    [
        // 1. İlk Çağ (Yontma Taş)
        new("avci", "Avcı", 1), new("toplayici", "Toplayıcı", 1), new("oduncu", "Oduncu", 1), new("insaatci", "İnşaatçı", 1),
        new("sifaci", "Şifacı", 1), new("tasusta", "Taş ustası", 1), new("izci", "İzci", 1), new("asker", "Asker", 1), new("elci", "Elçi", 1),
        // 2. Cilalı Taş
        new("ciftci", "Çiftçi", 2), new("comlekci", "Çömlekçi", 2), new("dokumaci", "Dokumacı", 2),
    ];
    public static string[] Hepsi => Katalog.Select(m => m.Kod).ToArray();
    public static bool Gecerli(string m) => Katalog.Any(x => x.Kod == m);
    /// <summary>"cag2" gibi bir çağ kodunu sıraya çevirir.</summary>
    public static int CagSirasi(string cag) => int.TryParse(cag.Replace("cag", ""), out var n) ? n : 1;
    public static bool Acik(string meslek, string cag) => Katalog.Any(x => x.Kod == meslek && x.Cag <= CagSirasi(cag));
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
    /// <summary>Mesleğin ustalık puanı; meslek değişince ya da odadan çıkınca sıfırlanır.</summary>
    public int Ustalik { get; set; }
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
    /// <summary>Şef ve elçilerin görevleriyle biriken diplomasi puanı (ittifak, ticaret ve barış için).</summary>
    public decimal DiplomasiPuani { get; set; }
    public DateTimeOffset? SonToplanti { get; set; }
    public DateTimeOffset? SonEkipEmri { get; set; }
    /// <summary>Mevcut oyun yılının başladığı an; ilk köy görünümünde başlar.</summary>
    public DateTimeOffset? YilBaslangic { get; set; }
    /// <summary>Bu sezon için zar atılan gizli olaylar (sertkis, kuraklik, salgin); sonuç oyunculara söylenmez.</summary>
    public string[] Olaylar { get; set; } = [];
    /// <summary>Olayların hangi sezon için atıldığı (her 10 yılda bir yeni sezon); -1 = henüz atılmadı.</summary>
    public int OlaySezonu { get; set; } = -1;
    /// <summary>Savaşta yenilince 24 saat saldırıdan korur.</summary>
    public DateTimeOffset? Kalkan { get; set; }
    public DateTimeOffset? SonSaldiri { get; set; }
    /// <summary>Üretilen kaynağın henüz puana çevrilmemiş kısmı (her 100 birim = 1 gelişim puanı).</summary>
    public decimal UretimSayaci { get; set; }
    public List<string> Kesifler { get; set; } = [];
    public string? YukseltHedefi { get; set; }
    public string? Ipucu { get; set; }
}

/// <summary>Hangi binanın kurulacağına ya da yükseltileceğine halk karar verir; kazanan "emir" olur ve inşaatçılara görev düşer.</summary>
/// <summary>İki kabile arası ittifak: teklif (OdaA → OdaB) kabul edilince aktif olur.</summary>
public class Ittifak
{
    public int Id { get; set; }
    public int OdaA { get; set; }
    public int OdaB { get; set; }
    public string Durum { get; set; } = "teklif";
    public DateTimeOffset Zaman { get; set; }
}

/// <summary>Kabileler arası takas teklifi; veren tarafın malı teklif süresince emanettedir.</summary>
public class Takas
{
    public int Id { get; set; }
    public int VerenOda { get; set; }
    public int AlanOda { get; set; }
    public string VerTur { get; set; } = "";
    public decimal VerMiktar { get; set; }
    public string IsteTur { get; set; } = "";
    public decimal IsteMiktar { get; set; }
    public string Durum { get; set; } = "acik";
    public DateTimeOffset Zaman { get; set; }
}

public class BinaOylamasi
{
    public int Id { get; set; }
    public int OdaId { get; set; }
    public bool Acik { get; set; } = true;
    public DateTimeOffset Acilis { get; set; }
    public DateTimeOffset Kapanis { get; set; }
    public string? Sonuc { get; set; }
    /// <summary>"bina" ya da "kesif".</summary>
    public string Tip { get; set; } = "bina";
    public List<string> Secenekler { get; set; } = [];
}

public class BinaOyu
{
    public int OylamaId { get; set; }
    public Guid OyuncuId { get; set; }
    public string Tur { get; set; } = "";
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
    /// <summary>Mini oyun bonusu (0–0,25); mini oyun görev başına bir kez oynanır.</summary>
    public decimal Bonus { get; set; }
    public bool MiniOynandi { get; set; }
    /// <summary>Görevi şef "Ekibe görev ver" ile başlattıysa true.</summary>
    public bool SefVerdi { get; set; }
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
