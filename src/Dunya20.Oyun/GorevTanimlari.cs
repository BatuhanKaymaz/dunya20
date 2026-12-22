namespace Dunya20.Oyun;

/// <summary>Meslekye özel görev. Ödül ve bedel taban değerlerdir; bina seviyesi, keşif ve moral çarpanı sunucuda uygulanır.</summary>
public record GorevTanimi(string Kod, string Meslek, string Ad, double Saat, string OdulTuru, decimal Odul,
    string? BedelTuru = null, decimal Bedel = 0, string? Kesif = null, string? Bina = null, string Aciklama = "");

public static class GorevTanimlari
{
    public static readonly string[] BinaTurleri = ["ambar", "av_kulubesi", "odunluk", "sifaci_cadiri", "tas_atolyesi", "gozcu_kulesi", "kisla", "elcilik"];

    public static readonly GorevTanimi[] Hepsi =
    [
        new("kucuk_av", "avci", "Küçük av", 1, "yiyecek", 8, Bina: "av_kulubesi", Aciklama: "Vadide küçük hayvan avla. Sürüyü biraz azaltır."),
        new("meyve", "toplayici", "Meyve ve kök topla", 1, "yiyecek", 7, Aciklama: "Güvenli, az ama düzenli yiyecek."),
        new("tohum_ek", "toplayici", "Tohum ek", 8, "yiyecek", 18, Kesif: "tarim", Aciklama: "Tarlaya tohum ek. Tarım keşfedilince açılır."),
        new("odun_topla", "oduncu", "Odun topla", 1, "odun", 10, Bina: "odunluk", Aciklama: "Ateş ve inşaat için odun."),
        new("ates_nobeti", "oduncu", "Ateş nöbeti", 8, "moral", 1, Aciklama: "Ateşi sabaha kadar bekle; kabilenin morali yükselir."),
        new("cadir_kur", "insaatci", "Çadır ya da ev kur", 4, "barinak", 1, "odun", 20, Aciklama: "Bir kişilik daha barınak."),
        new("bina_yukselt", "insaatci", "Bina yükselt", 8, "bina", 1, Aciklama: "Şefin seçtiği binayı bir seviye yükseltir (odun ve taş harcar)."),
        new("ot_topla", "sifaci", "Şifalı ot topla", 1, "ot", 3, Aciklama: "Şifalı bitkiler; hastalıktan korur."),
        new("tas_kir", "tasusta", "Taş kır", 1, "tas", 6, Aciklama: "İnşaat ve aletler için taş."),
        new("alet_yap", "tasusta", "Alet yap", 4, "kesif", 2, "tas", 4, Bina: "tas_atolyesi", Aciklama: "Keşif puanı kazandırır."),
        new("gozculuk", "izci", "Gözcülük", 2, "ipucu", 0, Bina: "gozcu_kulesi", Aciklama: "Ufku tara; yaklaşan olaylar için ipucu al."),
        new("talim", "asker", "Talim", 4, "ordu", 3, "yiyecek", 2, Bina: "kisla", Aciklama: "Kışlada silah ve savunma talimi yap. Ordunun gücü artar."),
        new("devriye", "asker", "Devriye", 8, "devriye", 2, Bina: "kisla", Aciklama: "Köyün çevresinde nöbet tut: ordu güçlenir, kabilenin morali yükselir."),
        new("tarla_sur", "ciftci", "Tarla sür", 2, "yiyecek", 10, Aciklama: "Tarlayı sür ve tohumu hazırla."),
        new("hasat", "ciftci", "Hasat", 8, "yiyecek", 30, Aciklama: "Olgunlaşan ürünü topla. Tarımın en verimli işi."),
        new("kup_yap", "comlekci", "Küp yap", 4, "yiyecek", 14, "odun", 6, Aciklama: "Pişmiş kil küpler yiyeceği saklar; fırında odun yanar."),
        new("kumas_dokut", "dokumaci", "Kumaş dokut", 4, "moral", 1.5m, "ot", 1, Aciklama: "Giysi ve örtü dokur; kabilenin morali yükselir."),
        new("danisma", "sef", "Danışma kurulu", 4, "diplomasi", 2, Bina: "elcilik", Aciklama: "Kabilenin ileri gelenleriyle danış; diplomasi puanı kazan."),
        new("sef_muzakere", "sef", "Müzakere", 8, "diplomasi", 6, Bina: "elcilik", Aciklama: "Komşu kabilelerle müzakere et: ittifak ve ticaretin temeli."),
        new("elcilik", "elci", "Elçilik ziyareti", 4, "diplomasi", 3, Bina: "elcilik", Aciklama: "Komşu kabilelere elçi olarak git; dostluk kazan."),
        new("elci_muzakere", "elci", "Barış görüşmesi", 8, "diplomasi", 5, Bina: "elcilik", Aciklama: "Gerilimi azalt, anlaşma zemini hazırla."),
        new("sefer", "izci", "Sefer", 8, "sefer", 0, Aciklama: "Yeni bölgeleri keşfet. %20 ihtimalle eli boş dönülür."),
    ];

    public static GorevTanimi? Bul(string? kod) => Hepsi.FirstOrDefault(g => g.Kod == kod);

    /// <summary>Oyuncunun yapabildiği görevler: mesleğinin görevleri; çırak yalnızca meyve toplar.</summary>
    public static IEnumerable<GorevTanimi> Mesleginki(string meslek) =>
        meslek == "cirak" ? Hepsi.Where(g => g.Kod == "meyve") : Hepsi.Where(g => g.Meslek == meslek);
}

public record KesifTanimi(string Kod, string Ad, int Bedel, string? OnKosul, string Etki);

public static class Kesifler
{
    public static readonly KesifTanimi[] Hepsi =
    [
        new("mizrak", "Taş uçlu mızrak", 15, null, "Av ödülü +%30"),
        new("ot", "Şifalı otlar", 15, null, "Şifalı ot ödülü +%50"),
        new("comlek", "Çömlek", 20, null, "Yiyecek bozulmaz"),
        new("evcil", "Hayvan evcilleştirme", 30, "mizrak", "Sürü hızlı toparlanır"),
        new("tarim", "Tarım", 35, "comlek", "Toplayıcılar tohum ekebilir"),
        new("kerpic", "Kerpiç ev", 25, "tarim", "Barınak +%50"),
    ];
    public static KesifTanimi? Bul(string? kod) => Hepsi.FirstOrDefault(k => k.Kod == kod);
}

/// <summary>Şans gerektiren görevler (sefer) için; testte belirlenebilir.</summary>
public interface IRastgele { double Sonraki(); }
public sealed class SistemRastgele : IRastgele { public double Sonraki() => Random.Shared.NextDouble(); }
