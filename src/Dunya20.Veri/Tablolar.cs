using Microsoft.AspNetCore.Identity;

namespace Dunya20.Veri;

public class Kullanici : IdentityUser<Guid>
{
    /// <summary>Kurtarma kodunun özeti; kodun kendisi saklanmaz.</summary>
    public string? KurtarmaOzeti { get; set; }
    public bool YasOnay { get; set; }
    /// <summary>Tek oturum: her girişte yenilenir; çerezdeki "oturum" değeri bununla eşleşmeyen (eski) oturumlar geçersiz sayılır.</summary>
    public Guid OturumId { get; set; }
    public DateTimeOffset Kayit { get; set; } = DateTimeOffset.UtcNow;
    /// <summary>Site yöneticisinin engeli: süresizse EngelBitis boştur.</summary>
    public bool Engelli { get; set; }
    public DateTimeOffset? EngelBitis { get; set; }
    public string? EngelSebebi { get; set; }
}

/// <summary>Şef güvensizlik önergesi ("guven") ya da şef seçimi ("secim"); odada aynı anda tek açık oylama olur.</summary>
public class Secim
{
    public int Id { get; set; }
    public int OdaId { get; set; }
    public string Tip { get; set; } = "guven";
    public bool Acik { get; set; } = true;
    public Guid? Acan { get; set; }
    public DateTimeOffset Acilis { get; set; }
    public DateTimeOffset Kapanis { get; set; }
    public string? Sonuc { get; set; }
}

public class SecimAday { public int SecimId { get; set; } public Guid OyuncuId { get; set; } }

public class SecimOyu { public int SecimId { get; set; } public Guid OyuncuId { get; set; } public string Secilen { get; set; } = ""; }

/// <summary>Sezon sonunda üyelere verilen rozet (altın/gümüş/bronz: ilk 1/3/10 kabile, katılım: diğerleri).</summary>
public class Rozet
{
    public long Id { get; set; }
    public Guid OyuncuId { get; set; }
    public int Sezon { get; set; }
    public int Sira { get; set; }
    public int Puan { get; set; }
    public string Tur { get; set; } = "katilim";
    public string KabileAdi { get; set; } = "";
    public DateTimeOffset Zaman { get; set; }
}

/// <summary>Bir kabilenin sezon sonu sonucu (geçmiş sezonlar için).</summary>
public class SezonSonucu
{
    public long Id { get; set; }
    public int OdaId { get; set; }
    public int Sezon { get; set; }
    public int Sira { get; set; }
    public int ToplamKabile { get; set; }
    public int Puan { get; set; }
    public DateTimeOffset Zaman { get; set; }
}

/// <summary>Bir oyun yılının kapanış raporu (yıl sonu ekranı için).</summary>
public class YilRaporu
{
    public long Id { get; set; }
    public int OdaId { get; set; }
    public int Yil { get; set; }
    public decimal Uretim { get; set; }
    public decimal YiyecekTuketim { get; set; }
    public decimal OdunTuketim { get; set; }
    public decimal Bozulan { get; set; }
    public int Olen { get; set; }
    public int Dogan { get; set; }
    public decimal MoralOnce { get; set; }
    public decimal MoralSonra { get; set; }
    public bool Kitlik { get; set; }
    public string? Olaylar { get; set; }
    public string? CagNotu { get; set; }
    public DateTimeOffset Zaman { get; set; }
}

/// <summary>Oyun içi bildirim (zil): oyuncuya özel kısa haber.</summary>
public class Bildirim
{
    public long Id { get; set; }
    public Guid OyuncuId { get; set; }
    public string Tur { get; set; } = "";
    public string Metin { get; set; } = "";
    public DateTimeOffset Zaman { get; set; }
    public bool Okundu { get; set; }
}

/// <summary>Oyuncu şikâyeti: yöneticiler inceler, karar yazıp kapatır.</summary>
public class Sikayet
{
    public int Id { get; set; }
    public Guid Kimden { get; set; }
    public Guid Hedef { get; set; }
    public string Neden { get; set; } = "";
    public long? MesajId { get; set; }
    public DateTimeOffset Zaman { get; set; }
    public bool Acik { get; set; } = true;
    public string? Karar { get; set; }
}

/// <summary>Sitenin tek duyurusu (id her zaman 1); yönetici koyar, herkes okur.</summary>
public class Duyuru
{
    public int Id { get; set; } = 1;
    public string? Metin { get; set; }
    public DateTimeOffset Zaman { get; set; }
}

public record MeslekTanimi(string Kod, string Ad, int Cag);

/// <summary>Meslekler çağlara bağlıdır: bir meslek, odanın çağı ona ulaşınca şef tarafından verilebilir.</summary>
public static class Meslekler
{
    public const string Cirak = "cirak";
    /// <summary>Şefin sabit rolü: üretim mesleği edinemez, diplomasiyle ilgilenir. Katalogda yoktur; şef tarafından verilemez.</summary>
    public const string Sef = "sef";
    /// <summary>Casus: diğer oyunculara çırak görünür; başka kabilelere gizlice sızıp yağma yapar, belge ele geçirir.</summary>
    public const string Casus = "casus";
    public static readonly MeslekTanimi[] Katalog =
    [
        // 1. İlk Çağ (Yontma Taş)
        new("avci", "Avcı", 1), new("toplayici", "Toplayıcı", 1), new("oduncu", "Oduncu", 1), new("insaatci", "İnşaatçı", 1),
        new("sifaci", "Şifacı", 1), new("tasusta", "Taş ustası", 1), new("izci", "İzci", 1), new("asker", "Asker", 1), new("komutan", "Komutan", 1), new("casus", "Casus", 1), new("elci", "Elçi", 1),
        // 2. Cilalı Taş
        new("ciftci", "Çiftçi", 2), new("comlekci", "Çömlekçi", 2), new("dokumaci", "Dokumacı", 2),
        // 3–8. çağlar (yol haritası): her çağ kendi mesleklerini açar
        new("madenci", "Madenci", 3), new("bronzusta", "Tunç ustası", 3), new("tuccar", "Tüccar", 3), new("katip", "Katip", 3), new("denizci", "Denizci", 3),
        new("demirci", "Demirci", 4), new("zirhci", "Zırhçı", 4), new("ciftlikci", "Çiftlik yöneticisi", 4), new("vergici", "Vergi toplayıcı", 4),
        new("mimar", "Mimar", 5), new("yargic", "Yargıç", 5), new("filozof", "Filozof", 5), new("darphaneci", "Darphane ustası", 5),
        new("loncaci", "Loncacı", 6), new("sovalye", "Şövalye", 6), new("sarraf", "Sarraf", 6), new("vergimemuru", "Vergi memuru", 6),
        new("fabrikaci", "Fabrika işçisi", 7), new("makinist", "Makinist", 7), new("muhendis", "Mühendis", 7), new("banker", "Banker", 7), new("gazeteci", "Gazeteci", 7),
        new("ekonomist", "Ekonomist", 8), new("bankaci", "Bankacı", 8), new("borsaci", "Borsa uzmanı", 8), new("girisimci", "Girişimci", 8), new("muhasebeci", "Muhasebeci", 8), new("yazilimci", "Yazılımcı", 8), new("doktor", "Doktor", 8), new("ogretmen", "Öğretmen", 8), new("vergiuzmani", "Vergi uzmanı", 8),
    ];
    /// <summary>Meslek evrimi: çağ ilerledikçe bir meslek sonraki çağların mesleğine dönüşebilir (ustalık korunur). Örn. toplayıcı → çiftçi → çiftlik yöneticisi.</summary>
    public static readonly Dictionary<string, string[]> Evrim = new()
    {
        ["toplayici"] = ["ciftci"], ["ciftci"] = ["ciftlikci"], ["ciftlikci"] = ["ekonomist"],
        ["avci"] = ["denizci", "ciftlikci"], ["oduncu"] = ["denizci"],
        ["insaatci"] = ["mimar"], ["mimar"] = ["muhendis"],
        ["tasusta"] = ["madenci"], ["madenci"] = ["demirci"], ["demirci"] = ["makinist"],
        ["comlekci"] = ["bronzusta"], ["bronzusta"] = ["zirhci"],
        ["dokumaci"] = ["tuccar"], ["tuccar"] = ["sarraf"], ["sarraf"] = ["banker"], ["banker"] = ["bankaci", "borsaci"],
        ["elci"] = ["tuccar", "yargic"], ["izci"] = ["gazeteci"], ["sifaci"] = ["doktor"],
        ["katip"] = ["vergici", "yargic"], ["vergici"] = ["vergimemuru"], ["vergimemuru"] = ["muhasebeci"],
        ["asker"] = ["zirhci"], ["zirhci"] = ["sovalye"], ["komutan"] = ["sovalye"],
    };
    /// <summary>Bu çağda açık olan evrim seçenekleri.</summary>
    public static MeslekTanimi[] EvrimSecenekleri(string meslek, string cag) =>
        Evrim.TryGetValue(meslek, out var l) ? l.Select(k => Katalog.FirstOrDefault(x => x.Kod == k)).Where(x => x is not null && x.Cag <= CagSirasi(cag)).Select(x => x!).ToArray() : [];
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
    /// <summary>Son ayrıldığı oda (ana ekranda "eski odan" olarak gösterilir); bir odaya girince temizlenir.</summary>
    public int? SonOdaId { get; set; }
    public DateTimeOffset? MeslekDegisimi { get; set; }
    /// <summary>Mesleğin verildiği/değiştirildiği çağ sırası; üye kendi mesleğini 3 çağda bir değiştirebilir.</summary>
    public int? MeslekCagi { get; set; }
    /// <summary>Mesleğin ustalık puanı; meslek değişince ya da odadan çıkınca sıfırlanır.</summary>
    public int Ustalik { get; set; }
    /// <summary>Bu yıl tamamladığı görev sayısı (yıllık katılım için).</summary>
    public int YilGorev { get; set; }
    /// <summary>Anlık görev zincirinde tamamlanan görev sayısı (sıradaki görev ve tur buradan bulunur); meslek değişince sıfırlanır.</summary>
    public int AnlikAdim { get; set; }
}

public class Oda
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public Guid SefId { get; set; }
    /// <summary>Kabilenin bastığı asker sayısı (komutanlar basar). Ordu gücünün bir parçasıdır; savaşta kayıp oranında azalır.</summary>
    public int Asker { get; set; }
    /// <summary>Silah stoğu: demirci, tunç ustası ve taş ustası üretir; komutan asker basarken harcar.</summary>
    public decimal Silah { get; set; }
    /// <summary>Casusların ele geçirdiği belgeler: şef bunları barınak, keşif, gelişim ya da ordu için harcar.</summary>
    public int Belge { get; set; }
    /// <summary>Şefin verdiği ortak görev: hangi türden (yiyecek, odun...) kaç görev tamamlanacak, ne kadarı yapıldı, ne zaman biter. Görev yoksa tür boştur.</summary>
    public string? OrtakTur { get; set; }
    public int OrtakHedef { get; set; }
    public int OrtakIlerleme { get; set; }
    public DateTimeOffset? OrtakBitis { get; set; }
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
    /// <summary>Hazine (para): ticaret, vergi ve ekonomi meslekleri üretir ve harcar.</summary>
    public decimal Hazine { get; set; }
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
    /// <summary>Bu yıl tamamlanan görevlerin üretim değeri; çağ atlamak için yıl sonunda yeterli olmalı. Yıl kapanınca sıfırlanır.</summary>
    public decimal YilUretimi { get; set; }
    /// <summary>Bu yıl kaybedilen savaş sayısı (yıl kapanınca sıfırlanır).</summary>
    public int YilSavasKaybi { get; set; }
    /// <summary>Bu yıl yapılan bina yükseltmesi ve keşif sayısı ("kendini geliştirme").</summary>
    public int YilGelisimEylemi { get; set; }
    /// <summary>Bu yıl tamamlanan kabileler arası takas sayısı.</summary>
    public int YilTakas { get; set; }
    /// <summary>Bu yıl girilen savaş sayısı (galip ya da mağlup).</summary>
    public int YilSavasi { get; set; }
    /// <summary>Mevcut çağda tamamlanan yıl sayısı; çağ atlamak için en az 2 yıl geçmeli.</summary>
    public int CagYili { get; set; }
    public DateTimeOffset? SonCagGecisi { get; set; }
    /// <summary>Kabile vitrini: komşuların gördüğü kısa tanıtım ve ittifaka açıklık.</summary>
    public string? Aciklama { get; set; }
    public bool IttifagaAcik { get; set; } = true;
    /// <summary>Son güvensizlik önergesinin açıldığı an (7 günde bir önerge).</summary>
    public DateTimeOffset? SonGuven { get; set; }
    /// <summary>Geçerli sezon (her 10 oyun yılında bir sezon biter).</summary>
    public int Sezon { get; set; } = 1;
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
    /// <summary>Görev bitince "hazır" bildirimi gönderildi mi.</summary>
    public bool Bildirildi { get; set; }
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
    /// <summary>"oda" (herkes) ya da "atalar" (yalnız ata ruhları yazar, herkes okur).</summary>
    public string Kanal { get; set; } = "oda";
}

/// <summary>Oyuncunun başka bir oyuncuyu sohbetinde gizlemesi (tek yönlü).</summary>
public class OyuncuEngeli { public Guid Engelleyen { get; set; } public Guid Engellenen { get; set; } }
