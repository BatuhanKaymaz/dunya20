namespace Dunya20.Oyun;

/// <summary>Meslekye özel görev. Ödül ve bedel taban değerlerdir; bina seviyesi, keşif ve moral çarpanı sunucuda uygulanır.</summary>
public record GorevTanimi(string Kod, string Meslek, string Ad, double Saat, string OdulTuru, decimal Odul,
    string? BedelTuru = null, decimal Bedel = 0, string? Kesif = null, string? Bina = null, string Aciklama = "", int Seviye = 1);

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
        new("elcilik", "elci", "Elçilik ziyareti", 4, "diplomasi", 3, Bina: "elcilik", Aciklama: "Komşu kabilelere elçi olarak git; dostluk kazan."),
        new("elci_muzakere", "elci", "Barış görüşmesi", 8, "diplomasi", 5, Bina: "elcilik", Aciklama: "Gerilimi azalt, anlaşma zemini hazırla."),
        new("sefer", "izci", "Sefer", 8, "sefer", 0, Aciklama: "Yeni bölgeleri keşfet. %20 ihtimalle eli boş dönülür."),
        // ---- ek görevler: her meslekte günlük işler, uzun işler ve keşif/bedel gerektirenler ----
        new("tuzak_kur", "avci", "Tuzak kur", 4, "yiyecek", 15, "odun", 3, Bina: "av_kulubesi", Aciklama: "Orman kenarına tuzak kur; sürüye az zarar verir."),
        new("buyuk_av", "avci", "Büyük av", 8, "yiyecek", 34, Kesif: "mizrak", Bina: "av_kulubesi", Aciklama: "Taş uçlu mızrakla iri av. Mızrak keşfedilince açılır.", Seviye: 3),
        new("bal_topla", "toplayici", "Bal ve yumurta topla", 2, "yiyecek", 11, Aciklama: "Yaban arısı kovanları ve kuş yuvaları."),
        new("balik_tut", "toplayici", "Balık tut", 4, "yiyecek", 17, "odun", 1, Aciklama: "Dere kıyısında olta ve ağ."),
        new("kutuk_tasi", "oduncu", "Kütük taşı", 4, "odun", 24, Bina: "odunluk", Aciklama: "Kesilen gövdeleri köye sürükle."),
        new("kereste_hazirla", "oduncu", "Kereste hazırla", 8, "odun", 48, Bina: "odunluk", Aciklama: "Gövdeleri tahtaya çevir; uzun ama bol odun.", Seviye: 2),
        new("koyu_onar", "insaatci", "Köyü onar", 2, "moral", 2, "odun", 4, Aciklama: "Yıpranan çadır ve çitleri onar; moral yükselir."),
        new("cit_or", "insaatci", "Çit ör", 4, "moral", 3, "odun", 8, Aciklama: "Köyü hayvanlardan koruyan çit; kabile kendini güvende hisseder."),
        new("yara_sar", "sifaci", "Yara sar", 4, "moral", 3, "ot", 2, Bina: "sifaci_cadiri", Aciklama: "Yaralıları tedavi et; moral yükselir."),
        new("ilac_kaynat", "sifaci", "İlaç kaynat", 8, "moral", 6, "ot", 5, Kesif: "ot", Bina: "sifaci_cadiri", Aciklama: "Şifalı otlar keşfedilince açılır; salgınlara karşı güçlü ilaç.", Seviye: 2),
        new("bitki_arastir", "sifaci", "Bitki araştır", 4, "kesif", 2, "ot", 2, Aciklama: "Yeni bitkileri dene; keşif puanı kazandırır."),
        new("tas_ocagi", "tasusta", "Taş ocağı", 8, "tas", 24, Bina: "tas_atolyesi", Aciklama: "Büyük ocaktan bol taş.", Seviye: 2),
        new("yontma_arastir", "tasusta", "Yontma tekniği araştır", 8, "kesif", 4, "tas", 6, Bina: "tas_atolyesi", Aciklama: "Taş yontmayı geliştir; keşif puanı."),
        new("iz_surme", "izci", "İz sür", 4, "ipucu", 0, Bina: "gozcu_kulesi", Aciklama: "Yabancı ayak izlerini takip et; tehlikeyi erkenden gör."),
        new("av_sahasi", "izci", "Av sahası ara", 2, "ipucu", 0, Aciklama: "Sürülerin gittiği yeri bul."),
        new("silah_yap", "asker", "Silah yap", 4, "ordu", 2, "odun", 3, Bina: "kisla", Aciklama: "Sopa, mızrak ve kalkan hazırla; ordu güçlenir."),
        new("savunma_hendegi", "asker", "Savunma hendeği kaz", 8, "ordu", 5, "odun", 6, Bina: "kisla", Aciklama: "Köyün çevresine hendek ve çit; savunma gücü artar.", Seviye: 3),
        new("sulama", "ciftci", "Tarlayı sula", 2, "yiyecek", 8, Aciklama: "Dereden su taşı; verimi artır."),
        new("gubre", "ciftci", "Gübrele", 4, "yiyecek", 15, "ot", 1, Aciklama: "Toprağı güçlendir."),
        new("kil_topla", "comlekci", "Kil topla", 2, "tas", 5, Aciklama: "Dere yatağından kil çıkar."),
        new("gugum_yap", "comlekci", "Güğüm yap", 4, "moral", 2, "odun", 4, Aciklama: "Su ve süt için güğümler; yaşam kolaylaşır."),
        new("ip_egir", "dokumaci", "İp eğir", 2, "moral", 1, Aciklama: "Yün ve liften ip; giysiye hazırlık."),
        new("hali_dokut", "dokumaci", "Halı dokut", 8, "moral", 4, "ot", 3, Aciklama: "Çadırları sıcak ve güzel yapan halı.", Seviye: 2),
        new("hediye_goturme", "elci", "Hediye götür", 2, "diplomasi", 2, "yiyecek", 3, Bina: "elcilik", Aciklama: "Komşu kabileye armağan götür."),
        new("ortak_av", "elci", "Ortak av anlaşması", 8, "diplomasi", 6, "yiyecek", 6, Bina: "elcilik", Aciklama: "Komşularla ortak av sahası ve paylaşım kuralları.", Seviye: 3),
    ];

    public static GorevTanimi? Bul(string? kod) => Hepsi.FirstOrDefault(g => g.Kod == kod);

    /// <summary>Oyuncunun yapabildiği görevler: mesleğinin görevleri; çırak yalnızca meyve toplar.</summary>
    public static IEnumerable<GorevTanimi> Mesleginki(string meslek) =>
        meslek == "cirak" ? Hepsi.Where(g => g.Kod == "meyve") : Hepsi.Where(g => g.Meslek == meslek);
}

/// <summary>Meslek ustalığı: görev yaptıkça puan birikir; seviye ödülü artırır ve yeni görevler açar.</summary>
public static class Ustalik
{
    public static readonly int[] Esikler = [0, 5, 15, 30, 50];
    static readonly string[] Unvanlar = ["Çırak", "Yetenekli", "Usta", "Üstat", "Efsane"];
    public static int Seviye(int puan) { var s = 1; for (var i = 1; i < Esikler.Length; i++) if (puan >= Esikler[i]) s = i + 1; return s; }
    public static int? Sonraki(int puan) { var s = Seviye(puan); return s < Esikler.Length ? Esikler[s] : null; }
    public static int GorevPuani(double saat) => 1 + (int)(saat / 3);
    public static decimal Carpan(int seviye) => 1m + 0.05m * (seviye - 1);
    public static string Unvan(string meslek, int seviye) => $"{Unvanlar[Math.Min(seviye, Unvanlar.Length) - 1]} {Dunya20.Veri.Meslekler.Katalog.FirstOrDefault(m => m.Kod == meslek)?.Ad ?? meslek}";
}

/// <summary>Elle oynanan mini oyunlar: meslek → oyun türü. Skor (0–100) görevin ödülüne en çok %25 ekler.</summary>
public static class MiniOyunlar
{
    public static readonly Dictionary<string, string> Turler = new() { ["avci"] = "nisan", ["oduncu"] = "ritim", ["toplayici"] = "toplama" };
    public const decimal EnCokBonus = 0.25m;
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
