using System.Collections.Concurrent;
using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dunya20.Oyun;

/// <summary>Anlık görev: bekleme süresi yoktur; açılan pencerede karakter elle yürütülür. Her mesleğin sıralı bir görev zinciri vardır: biri bitince sıradaki (farklı) görev açılır; zincir bitince daha zor yeni tur başlar.</summary>
public record AnlikGorev(string Kod, string Meslek, string Ad, string Mod, string Simge, string OdulTuru, decimal Odul, int Sure, int Hedef, string Aciklama, string? Simgeler = null);

public static class AnlikGorevler
{
    /// <summary>Bir görevi başarmış saymak için asgari skor; altındaysa aynı görev tekrarlanır.</summary>
    public const int BasariSkoru = 50;
    public const decimal TurArtisi = 0.1m;   // her tamamlanan zincir turu ödülü %10 artırır (en çok 5 tur)

    /// <summary>Zincir öğesi: ad, simge, oyun biçimi, (isteğe bağlı) simge havuzu ve ödül türü.</summary>
    record O(string Ad, string Simge, string Mod, string? Simgeler = null, string? Tur = null);

    /// <summary>Öğe listesinden zincir üretir: görevler ilerledikçe hedef, süre ve ödül artar; son görev büyük ödüllüdür.</summary>
    static AnlikGorev[] Z(string meslek, string on, string tur, decimal baz, params O[] ogeler)
        => ogeler.Select((o, i) =>
        {
            var hedef = o.Mod switch { "topla" => 8 + i / 2, "av" => meslek == "avci" ? 50 + 5 * (i / 3) : 4 + i / 3, "kes" => 4 + i / 3, "kesif" => 3 + i / 3, _ => 1 + i / 3 } + (i == ogeler.Length - 1 ? 2 : 0);
            var son = i == ogeler.Length - 1 ? 2 : 0;
            var normal = o.Mod switch { "topla" => 8 + i / 2, "av" => 4 + i / 3, "kes" => 4 + i / 3, "kesif" => 3 + i / 3, _ => 1 + i / 3 } + son;
            var emek = (decimal)Math.Min(4.0, Math.Sqrt((double)hedef / normal));                      // hedef olağandan büyükse (50 hayvanlık av) emeğe göre daha çok ödül (en çok 4 kat)
            var odul = Math.Round(baz * emek * (1 + 0.3m * Math.Min(i, 9) + 0.15m * Math.Max(0, i - 9)) * (i == ogeler.Length - 1 ? 1.8m : 1m), baz < 1 ? 2 : 1);
            var yonerge = o.Mod switch { "topla" => "Dolaş ve topla.", "av" => "Yaklaşınca kaçarlar: köşeye sıkıştırıp yakala.", "kes" => "Yanında bekleyip işi bitir, sonra sıradakine geç.", "kesif" => "Soru işaretli yerlere ulaş.", _ => "Haberi karşı bayrağa ulaştır; kurtlardan kaç." };
            return new AnlikGorev($"{on}_{i + 1}", meslek, o.Ad, o.Mod, o.Simge, o.Tur ?? tur, odul, 25 + i, hedef, yonerge, o.Simgeler);
        }).ToArray();

    public static readonly Dictionary<string, AnlikGorev[]> Zincirler = new()
    {
        ["sifaci"] = Z("sifaci", "ot", "ot", 3,
            new("Yara sarmak için çayır otları", "🌿", "topla"), new("Ateşli hastalar için nane ve ısırgan", "🍃", "topla", "🍃,🌿"), new("İlaç için dağ çiçekleri", "🌼", "topla", "🌼,🌸,🌺"), new("Nadir şifalı kökleri kaz", "🪴", "kes"),
            new("Merhem için orman mantarları", "🍄", "topla"), new("Yaralar için kaya yosunu kazı", "🌱", "kes"), new("Öksürük şurubu için kozalak", "🌲", "topla", "🌲,🌰"), new("Salgına karşı bataklık otları", "🌾", "topla", "🌾,🍃"),
            new("Ağrı kesici gece çiçeği", "🌸", "kes"), new("Köyün şifa deposunu doldur", "🌿", "topla", "🌿,🍃,🌼"),
            new("Ateş düşürmek için söğüt kabuğu", "🌳", "kes"), new("Yara kapatmak için sarmaşık", "🌿", "topla"), new("Panzehir için nadir çiçek", "🌸", "topla", "🌸,🌺"), new("Kemik kırığı için kökler", "🪴", "kes"), new("Uyku ilacı için yaban haşhaşı", "🌺", "topla"),
            new("Soğuk algınlığı için kırmızı mantar", "🍄", "topla"), new("Merhem için çam reçinesi", "🌲", "kes"), new("Salgın için acı otlar", "🌿", "topla", "🌿,🍃"), new("Doğum için nadir kök", "🪴", "kes"), new("Şifa bahçesi: büyük sefer", "🌿", "topla", "🌿,🍃,🌼")),
        ["toplayici"] = Z("toplayici", "meyve", "yiyecek", 3,
            new("Kış için meyve topla", "🍎", "topla", "🍎,🍐"), new("Yemek için mantar ve kök", "🍄", "topla", "🍄,🥔"), new("Kışlık fındık ve ceviz", "🌰", "topla", "🌰,🥜"), new("Bal için yaban arısı kovanı", "🍯", "kes"),
            new("Çocuklar için böğürtlen", "🫐", "topla", "🫐,🍓"), new("Kahvaltı için kuş yumurtası", "🥚", "topla"), new("Çorba için nehir kökleri", "🥔", "topla"), new("Bayram için elma bahçesi", "🍏", "topla", "🍏,🍎"),
            new("Bal ve mum için kovanlar", "🍯", "kes"), new("Şenlik için büyük hasat", "🍇", "topla", "🍎,🍇,🍐,🍄"),
            new("Kışlık kuru meyve", "🍇", "topla", "🍇,🍎"), new("Pişirmek için yabani sebze", "🥔", "topla"), new("Bayram için ceviz", "🌰", "topla"), new("Ballı kek için bal", "🍯", "kes"), new("Reçel için dut", "🍓", "topla", "🍓,🫐"),
            new("Çorba için kök sebzeler", "🥕", "topla"), new("Yumurta pazarı", "🥚", "topla"), new("Turşu için meyve", "🍏", "topla"), new("Şenlik sofrası için mantar", "🍄", "topla", "🍄,🥔"), new("Büyük kış hazırlığı", "🍎", "topla", "🍎,🌰,🍯,🥔")),
        ["avci"] = Z("avci", "av", "yiyecek", 3,
            new("Yemek için dişi geyik avı", "🦌", "av", "🦌"), new("Yemek için geyik avı", "🦌", "av", "🦌"), new("Post için kurt avı", "🐺", "av", "🐺", "hazine"), new("Yemek için dağ keçisi avı", "🐐", "av", "🐐"),
            new("Köyü koru: kurt sürüsü", "🐺", "av", "🐺", "ordu"), new("Post ve et için yaban öküzü", "🦬", "av", "🦬"), new("Yemek için kuş avı", "🦆", "av", "🦆"), new("Köyü koru: kurt akını", "🐺", "av", "🐺", "ordu"),
            new("Post için tilki avı", "🦊", "av", "🦊", "hazine"), new("Büyük av seferi", "🦬", "av", "🦬,🦌,🐐"),
            new("Post için boğa avı", "🦬", "av", "🦬"), new("Köyü koru: gece kurtları", "🐺", "av", "🐺", "ordu"), new("Yemek için geyik sürüsü", "🦌", "av", "🦌"), new("Kürk için tilki sürüsü", "🦊", "av", "🦊", "hazine"), new("Bayram ziyafeti için dağ keçisi", "🐐", "av", "🐐"),
            new("Köyü koru: kurt çetesi", "🐺", "av", "🐺", "ordu"), new("Yemek için göç kuşları", "🦆", "av", "🦆,🐦"), new("Post için büyük boğa sürüsü", "🦬", "av", "🦬", "hazine"), new("Büyük av şöleni", "🦬", "av", "🦬,🦌,🐐"), new("Av ustasının sınavı", "🦬", "av", "🦬,🦌,🐺,🦊")),
        ["oduncu"] = Z("oduncu", "agac", "odun", 3,
            new("Yol açmak için çalılık temizliği", "🌳", "kes"), new("Ev yapımı için meşe kes", "🌳", "kes"), new("Yakacak için çam kes", "🌲", "kes"), new("Ateş için kütükleri topla", "🪵", "topla"),
            new("Alet sapı için huş kes", "🌳", "kes"), new("Tutuşturmak için kuru dallar", "🪵", "topla"), new("Mobilya için kayın kes", "🌳", "kes"), new("Kıştan kalan yıkık ağaçlar", "🪵", "topla"),
            new("Sur direkleri için kalın gövdeler", "🌲", "kes"), new("Kulübe kirişi için dev ağaç", "🌲", "kes", "🌲,🌳"),
            new("Yeni kulübe için ağaç kes", "🌳", "kes"), new("Kereste ocağı için çam", "🌲", "kes"), new("Kışlık odun yığını", "🪵", "topla"), new("Sal yapmak için ağaç", "🌳", "kes"), new("Sur kapısı için meşe", "🌳", "kes"),
            new("Tekne gövdesi için uzun gövdeler", "🌲", "kes"), new("Fırın için kuru odun", "🪵", "topla"), new("Atölye için yıkık ağaçlar", "🪵", "topla"), new("Köprü direkleri için kalın çam", "🌲", "kes"), new("Ormanın bekçisi: dev meşe", "🌳", "kes", "🌳,🌲")),
        ["tasusta"] = Z("tasusta", "tas", "tas", 3,
            new("Ok ucu için çakıl topla", "🪨", "topla"), new("Alet yapmak için küçük kayalar", "🪨", "kes"), new("Temel için büyük kayalar", "⛰️", "kes", "⛰️,🪨"), new("Sur taşı ocağı", "🪨", "kes"),
            new("Öğütme için dere taşları", "🪨", "topla"), new("Harç için kireç taşı", "⛰️", "kes"), new("Yol döşemek için yassı taşlar", "🪨", "topla"), new("Anıt için mermer damarı", "⛰️", "kes"),
            new("Duvar örmek için taşlar", "🪨", "topla"), new("Köyün anıt taşı", "🗿", "kes", "🗿,⛰️"),
            new("Değirmen taşı için yuvarlak kayalar", "🪨", "kes"), new("Su yolu için taş", "🪨", "topla"), new("Kule için kesme taş", "⛰️", "kes"), new("Heykel için kaya", "🗿", "kes"), new("Kuyu duvarı için taş", "🪨", "topla"),
            new("Köprü ayakları için kaya", "⛰️", "kes"), new("Mezar taşları için yassı taş", "🪨", "topla"), new("Tapınak sütunu için mermer", "⛰️", "kes"), new("Kale temeli için taş", "🪨", "topla"), new("Usta taşçının başyapıtı", "🗿", "kes", "🗿,⛰️")),
        ["insaatci"] = Z("insaatci", "kereste", "odun", 2,
            new("Çatı için dal topla", "🪵", "topla"), new("Duvar için kereste", "🪵", "topla"), new("Bağlamak için halat ve ip", "🧵", "topla", "🧵,🌾"), new("Çit için kazık ve direk", "🪓", "topla", "🪵,🪓"),
            new("Çatı örtüsü için kamış", "🌾", "topla"), new("Sıva için kil topla", "🧱", "topla"), new("Barınak çatısı için dallar", "🪵", "topla"), new("Ev temeli için taş", "🪨", "topla"),
            new("Tahta için kereste kes", "🪚", "kes", "🪵"), new("Büyük inşaat için malzeme", "🏗️", "topla", "🪵,🧵,🪓,🧱"),
            new("Kule için taş ve ip", "🧱", "topla", "🧱,🧵"), new("Çatı kirişi için kalas", "🪵", "topla"), new("Ambar kapısı için tahta", "🪚", "kes", "🪵"), new("Duvar sıvası için kil", "🧱", "topla"), new("Çit için uzun kazıklar", "🪓", "topla", "🪵,🪓"),
            new("Sur onarımı için taş", "🪨", "topla"), new("Köprü için kereste", "🪵", "topla"), new("Kuyu çevresi için taş", "🪨", "topla"), new("Tapınak için kesme taş", "🪨", "topla"), new("Şehir meydanı inşaatı", "🏗️", "topla", "🪵,🧱,🪨,🪓")),
        ["izci"] = Z("izci", "kesif", "kesif", 1,
            new("Barınak için yakın mağaralar", "❓", "kesif"), new("Yeni av alanı: vadi", "❓", "kesif"), new("Ticaret yolu: dağ geçidi", "❓", "kesif"), new("Odun için uzak ormanlar", "❓", "kesif"),
            new("Temiz su: nehir kaynağı", "❓", "kesif"), new("Kayıp avcının patikası", "❓", "kesif"), new("Şifalı otlar için bataklık", "❓", "kesif"), new("Gözcü yeri: yüksek tepe", "❓", "kesif"),
            new("Terk edilmiş kamp: ganimet", "❓", "kesif"), new("Efsanevi mağara", "❓", "kesif"),
            new("Düşman izi: orman patikası", "❓", "kesif"), new("Av alanı: uzak vadi", "❓", "kesif"), new("Su kaynağı: gizli pınar", "❓", "kesif"), new("Maden yatağı: dağ yarığı", "❓", "kesif"), new("Ticaret yolu: nehir geçidi", "❓", "kesif"),
            new("Tehlike: kurt yuvası", "❓", "kesif"), new("Barınak: yamaç mağarası", "❓", "kesif"), new("Yeni yurt: verimli ova", "❓", "kesif"), new("Gözcü hattı: tepe sırası", "❓", "kesif"), new("Kayıp uygarlık: eski kalıntılar", "❓", "kesif")),
        ["elci"] = Z("elci", "haber", "diplomasi", 0.4m,
            new("Yakın köye dostluk mesajı", "📜", "ulastir"), new("Komşu vadiye ticaret teklifi", "📜", "ulastir"), new("Pazar yerine takas haberi", "📜", "ulastir"), new("Uzak boya ittifak teklifi", "📜", "ulastir"),
            new("Dağ kabilesine hediye götür", "📜", "ulastir"), new("Nehir boyuna barış mesajı", "📜", "ulastir"), new("Orman halkına davet", "📜", "ulastir"), new("Kervana güvenli geçiş sözü", "📜", "ulastir"),
            new("Barış mesajı", "🕊️", "ulastir"), new("Büyük elçilik", "📜", "ulastir"),
            new("Savaş sonrası barış elçisi", "📜", "ulastir"), new("Ortak av için çağrı", "📜", "ulastir"), new("Kervan yolu için anlaşma", "📜", "ulastir"), new("Düğün davetiyesi", "📜", "ulastir"), new("Sınır anlaşması", "📜", "ulastir"),
            new("Kıtlık yardımı haberi", "📜", "ulastir"), new("Ortak savunma çağrısı", "📜", "ulastir"), new("Hediye kervanı", "📜", "ulastir"), new("Büyük ittifak teklifi", "📜", "ulastir"), new("Dünya barış zirvesi", "📜", "ulastir")),
        ["ciftci"] = Z("ciftci", "hasat", "yiyecek", 3,
            new("Ekmek için arpa hasadı", "🌾", "topla"), new("Çorba için sebze bahçesi", "🥕", "topla", "🥕,🌽"), new("Un için buğday hasadı", "🌾", "topla"), new("Kuru üzüm için bağ", "🍇", "topla"),
            new("Mısır tarlası", "🌽", "topla"), new("Havuç sökümü", "🥕", "topla"), new("Zeytin toplama", "🫒", "topla"), new("Bal kabağı", "🎃", "topla"),
            new("Meyve bahçesi", "🍎", "topla", "🍎,🍐"), new("Büyük hasat bayramı", "🌽", "topla", "🌾,🌽,🥕,🍇"),
            new("Un için çavdar hasadı", "🌾", "topla"), new("Sofra için domates", "🍅", "topla", "🍅,🥕"), new("Yağ için ayçiçeği", "🌻", "topla"), new("Şarap için üzüm hasadı", "🍇", "topla"), new("Hayvan yemi için yonca", "🌿", "topla"),
            new("Turşu için salatalık", "🥒", "topla"), new("Çorba için soğan", "🧅", "topla"), new("Pekmez için incir", "🍎", "topla", "🍎,🍐"), new("Bahçe pazarı", "🥕", "topla", "🥕,🌽,🍅"), new("Hasat şenliği: büyük sepet", "🌽", "topla", "🌾,🌽,🥕,🍇")),
        ["madenci"] = Z("madenci", "maden", "tas", 4,
            new("Alet için cevher kırıntıları", "⛏️", "topla"), new("Tunç için bakır damarı", "⛏️", "kes"), new("Tunç için kalay damarı", "⛏️", "kes"), new("Derin galeri", "⛏️", "kes"),
            new("Demirhane için kömür", "⛏️", "kes"), new("Kılıç için demir cevheri", "⛏️", "kes"), new("Para basmak için gümüş damarı", "⛏️", "kes"), new("Kristal mağara", "💎", "kes", "💎,⛏️"),
            new("Eski maden", "⛏️", "topla"), new("Zengin cevher yatağı", "💎", "kes", "💎,⛏️"),
            new("Kılıç için demir damarı", "⛏️", "kes"), new("Kalay ocağı", "⛏️", "kes"), new("Altın kum", "⛏️", "topla"), new("Derin tünel", "⛏️", "kes"), new("Kristal mağarası", "💎", "kes", "💎,⛏️"),
            new("Tuz madeni", "⛏️", "kes"), new("Mermer ocağı", "⛏️", "kes"), new("Gümüş cevheri", "💎", "topla"), new("Eski galeri", "⛏️", "kes"), new("Büyük maden seferi", "💎", "kes", "💎,⛏️")),
        ["asker"] = Z("asker", "devriye", "ordu", 1,
            new("Köy devriyesi", "🚩", "kesif"), new("Talim hedefleri", "🎯", "kes"), new("Sınır nöbeti", "🚩", "ulastir"), new("Köyü koru: kurt avı", "🐺", "av"),
            new("Gözcü kulesi", "👁️", "kesif"), new("Silah talimi", "🎯", "kes"), new("Gece devriyesi", "🚩", "kesif"), new("Büyük tatbikat", "🎯", "kes")),
        ["komutan"] = Z("komutan", "talim", "ordu", 1.5m,
            new("Birlik yoklaması", "🎯", "kes"), new("Gönüllüleri topla", "🪖", "topla", "🪖,🛡️"), new("Silah sayımı", "🗡️", "topla"), new("Strateji haberi", "📜", "ulastir"),
            new("Saha keşfi", "🚩", "kesif"), new("Kışla talimi", "🎯", "kes"), new("Askerleri toplama", "🪖", "topla", "🪖,🛡️"), new("Büyük tatbikat", "🎯", "kes")),
        ["casus"] = Z("casus", "gizli", "kesif", 1,
            new("Pazarda kulak kabart", "❓", "kesif"), new("Gizli mesaj taşı", "📜", "ulastir", null, "diplomasi"), new("Evrak topla", "📜", "topla", "📜,📃", "diplomasi"), new("Geceyi gözle", "❓", "kesif"),
            new("İz sür", "❓", "kesif"), new("Sınır ötesi haber", "📜", "ulastir", null, "diplomasi"), new("Gizli yolları bul", "❓", "kesif"), new("Büyük keşif", "❓", "kesif")),
        ["comlekci"] = Z("comlekci", "kil", "tas", 3, new("Kil ocağından kil topla", "🧱", "topla"), new("Fırın için odun", "🪵", "topla"), new("Kalıp için taş", "🪨", "kes"), new("Pazara çömlek haberi", "📜", "ulastir"), new("Yeni kil yatağı keşfi", "❓", "kesif"),
            new("Küp için ince kil", "🧱", "topla"), new("Fırın için kuru dallar", "🪵", "topla"), new("Büyük küp için kaya", "🪨", "kes"), new("Yağ kapları siparişi", "📜", "ulastir"), new("Usta çömlekçinin eseri", "❓", "kesif")),
        ["dokumaci"] = Z("dokumaci", "kumas", "ot", 3, new("Keten bitkisi topla", "🌿", "topla"), new("Boya için çiçekler", "🌼", "topla", "🌼,🌸,🌺"), new("Tezgâh için ağaç kes", "🌳", "kes"), new("Pazara kumaş haberi", "📜", "ulastir"), new("Boya bitkisi keşfi", "❓", "kesif"),
            new("İp için kamış", "🌿", "topla"), new("Kök boya için otlar", "🌼", "topla", "🌼,🌸,🌺"), new("Çerçeve için dal kes", "🌳", "kes"), new("Nakış siparişi haberi", "📜", "ulastir"), new("Büyük dokuma şöleni", "❓", "kesif")),
        ["bronzusta"] = Z("bronzusta", "tunc", "tas", 4, new("Bakır cevheri kaz", "⛏️", "kes"), new("Fırın için kömür odunu", "🪵", "topla"), new("Kalıp için kil", "🧱", "topla"), new("Tunç alet siparişi haberi", "📜", "ulastir"), new("Kalay yatağı keşfi", "❓", "kesif"),
            new("Kalay cevheri kaz", "⛏️", "kes"), new("Döküm için odun", "🪵", "topla"), new("Kalıp için ince kil", "🧱", "topla"), new("Silah siparişi haberi", "📜", "ulastir"), new("Tunç ustasının başyapıtı", "❓", "kesif")),
        ["tuccar"] = Z("tuccar", "pazar", "hazine", 3, new("Pazar için mal topla", "📦", "topla", "📦,🧵,🍯"), new("Komşu pazara haber", "📜", "ulastir"), new("Yeni kervan yolu keşfi", "❓", "kesif"), new("Baharat ve tuz topla", "🌿", "topla", "🌿,🧵"), new("Uzak diyara sipariş", "📜", "ulastir"),
            new("Kervan için malzeme", "📦", "topla", "📦,🧵,🍯"), new("Takas teklifi taşı", "📜", "ulastir"), new("Gizli ticaret yolu", "❓", "kesif"), new("Kervan için erzak", "🌿", "topla", "🌿,🧵"), new("Büyük ticaret seferi", "📜", "ulastir")),
        ["katip"] = Z("katip", "kayit", "kesif", 2, new("Ambar kayıtlarını topla", "📜", "topla", "📜,📃"), new("Eski kayıtları ara", "❓", "kesif"), new("Vergi defterini ulaştır", "📜", "ulastir"), new("Kil tabletleri topla", "📚", "topla"), new("Tablet için kil kaz", "🪨", "kes"),
            new("Köyün kronik kayıtları", "📜", "topla", "📜,📃"), new("Kayıp belgeleri bul", "❓", "kesif"), new("Antlaşma metnini taşı", "📜", "ulastir"), new("Kütüphane için kitap topla", "📚", "topla"), new("Büyük arşiv günü", "🪨", "kes")),
        ["denizci"] = Z("denizci", "deniz", "yiyecek", 3, new("Balık ağını topla", "🐟", "topla", "🐟,🦀"), new("Yeni balık sahası keşfi", "❓", "kesif"), new("Tekne için odun", "🪵", "topla"), new("Kıyı köyüne haber", "📜", "ulastir"), new("Tekne direği için ağaç", "🌳", "kes"),
            new("İstakoz ve yengeç topla", "🐟", "topla", "🐟,🦀"), new("Adaya sefer keşfi", "❓", "kesif"), new("Tekne tamiri için kereste", "🪵", "topla"), new("Liman haberi", "📜", "ulastir"), new("Büyük balık sürüsü", "🌳", "kes")),
        ["demirci"] = Z("demirci", "demir", "tas", 4, new("Demir cevheri kaz", "⛏️", "kes"), new("Ocak için kömür", "🪵", "topla"), new("Örs taşı topla", "🪨", "topla"), new("Kılıç siparişi haberi", "📜", "ulastir"), new("Yeni demir yatağı keşfi", "❓", "kesif"),
            new("Kazma için cevher", "⛏️", "kes"), new("Körük için odun", "🪵", "topla"), new("Çekiç taşı", "🪨", "topla"), new("Kale için kapı siparişi", "📜", "ulastir"), new("Demircinin başyapıtı", "❓", "kesif")),
        ["zirhci"] = Z("zirhci", "zirh", "ordu", 1.5m, new("Deri için post topla", "🦌", "topla"), new("Zırh demiri kaz", "⛏️", "kes"), new("Kayış için odun", "🪵", "topla"), new("Askere zırh teslimi", "📜", "ulastir"), new("Yeni cevher yatağı keşfi", "❓", "kesif"),
            new("Kalkan için meşe", "🦌", "topla"), new("Zırh levhası demiri", "⛏️", "kes"), new("Miğfer kalıbı malzemesi", "🪵", "topla"), new("Surlara kalkan siparişi", "📜", "ulastir"), new("Zırhçının başyapıtı", "❓", "kesif")),
        ["ciftlikci"] = Z("ciftlikci", "ciftlik", "yiyecek", 3, new("Sürü için yem topla", "🌾", "topla"), new("Çit için ağaç kes", "🌳", "kes"), new("Sebze bahçesini hasat et", "🥕", "topla", "🥕,🌽"), new("Pazara süt ve peynir haberi", "📜", "ulastir"), new("Yeni otlak keşfi", "❓", "kesif"),
            new("Ahır için kereste", "🌾", "topla"), new("Meyve bahçesi hasadı", "🌳", "kes"), new("Komşu çiftliğe haber", "🥕", "topla", "🥕,🌽"), new("Sulama kanalı için yol keşfi", "📜", "ulastir"), new("Büyük çiftlik hasadı", "❓", "kesif")),
        ["vergici"] = Z("vergici", "vergi", "hazine", 2, new("Vergi fermanını ulaştır", "📜", "ulastir"), new("Ambardan hasılat topla", "💰", "topla", "💰,🪙"), new("Köyleri dolaşıp say", "❓", "kesif"), new("Eski borç kayıtları", "📜", "topla"), new("Uzak köye tebliğ", "📜", "ulastir"),
            new("Pazar vergisini topla", "📜", "ulastir"), new("Vergi dışı malları bul", "💰", "topla", "💰,🪙"), new("Defter için kayıtlar", "❓", "kesif"), new("Yoksul köye indirim haberi", "📜", "topla"), new("Büyük vergi günü", "📜", "ulastir")),
        ["mimar"] = Z("mimar", "plan", "tas", 4, new("Plan için taş numunesi", "🪨", "topla"), new("Temel için kaya kes", "⛰️", "kes"), new("Yeni yapı yeri keşfi", "❓", "kesif"), new("İskele için kereste", "🪵", "topla"), new("Yapı planını ustaya ulaştır", "📜", "ulastir"),
            new("Sütun için mermer", "🪨", "topla"), new("Anıt alanı keşfi", "⛰️", "kes"), new("Kemer için kesme taş", "❓", "kesif"), new("Su kemeri planı haberi", "🪵", "topla"), new("Mimarın başyapıtı", "📜", "ulastir")),
        ["yargic"] = Z("yargic", "adalet", "diplomasi", 0.4m, new("Mahkeme celbini ulaştır", "📜", "ulastir"), new("Olay yerini incele", "❓", "kesif"), new("Tanık ifadeleri topla", "📜", "topla", "📜,📃"), new("Karar metnini ilan et", "📜", "ulastir"), new("Köy anlaşmazlığını araştır", "❓", "kesif"),
            new("Eski kanun metinleri", "📜", "ulastir"), new("Sınır davası yerini bul", "❓", "kesif"), new("Yasa taslağı haberi", "📜", "topla", "📜,📃"), new("Miras davası kayıtları", "📜", "ulastir"), new("Büyük adalet günü", "❓", "kesif")),
        ["filozof"] = Z("filozof", "bilgelik", "kesif", 2, new("Düşünmek için sessiz yer bul", "❓", "kesif"), new("Eski öğretileri topla", "📜", "topla", "📜,📚"), new("Öğrencilere ders notu taşı", "📜", "ulastir"), new("Bahçedeki zeytin ağacı", "🌳", "kes"), new("Doğa gözlemi için otlar", "🌿", "topla"),
            new("Yıldız gözlem tepesi", "❓", "kesif"), new("Tartışma metinleri topla", "📜", "topla", "📜,📚"), new("Komşu bilgeye mektup", "📜", "ulastir"), new("Antik kalıntı keşfi", "🌳", "kes"), new("Büyük münazara", "🌿", "topla")),
        ["darphaneci"] = Z("darphaneci", "sikke", "hazine", 3, new("Gümüş cevheri kaz", "⛏️", "kes"), new("Sikke kalıpları topla", "🪙", "topla", "🪙,💰"), new("Ocak için odun", "🪵", "topla"), new("Yeni sikkeleri tüccara ulaştır", "📜", "ulastir"), new("Gümüş damarı keşfi", "❓", "kesif"),
            new("Altın kumu topla", "⛏️", "kes"), new("Kalıp demiri", "🪙", "topla", "🪙,💰"), new("Sikke sandığı sevkiyatı", "🪵", "topla"), new("Sahte para izi keşfi", "📜", "ulastir"), new("Büyük darp günü", "❓", "kesif")),
        ["loncaci"] = Z("loncaci", "lonca", "hazine", 3, new("Lonca duyurusunu ulaştır", "📜", "ulastir"), new("Ustalara malzeme topla", "📦", "topla", "📦,🧵"), new("Yeni çırak adayı bul", "❓", "kesif"), new("Atölye için odun", "🪵", "topla"), new("Lonca üyelerine haber", "📜", "ulastir"),
            new("Fiyat listesi taşı", "📜", "ulastir"), new("Kayıp ürünü ara", "📦", "topla", "📦,🧵"), new("Atölye kereste", "❓", "kesif"), new("Denetim bildirimi", "🪵", "topla"), new("Büyük lonca şöleni", "📜", "ulastir")),
        ["sovalye"] = Z("sovalye", "sovalye", "ordu", 1.5m, new("Köyü koru: kurt çetesi", "🐺", "av"), new("Kılıç talimi", "🎯", "kes"), new("Kaleye haber ulaştır", "📜", "ulastir"), new("Sınır karakolu keşfi", "❓", "kesif"), new("Savaş malzemesi topla", "🪖", "topla"),
            new("Köyü koru: gece kurtları", "🐺", "av"), new("Mızrak talimi", "🎯", "kes"), new("Müttefike haber", "📜", "ulastir"), new("Gözcü hattı keşfi", "❓", "kesif"), new("Büyük turnuva", "🪖", "topla")),
        ["sarraf"] = Z("sarraf", "kasa", "hazine", 3, new("Para değişimi için sikke topla", "🪙", "topla", "🪙,💰"), new("Borç senedini ulaştır", "📜", "ulastir"), new("Yeni müşteri bul", "❓", "kesif"), new("Kasa sandığı için altın", "💰", "topla"), new("Teminat mektubu", "📜", "ulastir"),
            new("Kur listesi taşı", "🪙", "topla", "🪙,💰"), new("Tehlikeli yol keşfi", "📜", "ulastir"), new("Faiz hesabı notları", "❓", "kesif"), new("Kervan sigortası haberi", "💰", "topla"), new("Büyük para değişim günü", "📜", "ulastir")),
        ["vergimemuru"] = Z("vergimemuru", "defter", "hazine", 3, new("Öşür bildirimini ulaştır", "📜", "ulastir"), new("Hasat öşrünü topla", "💰", "topla"), new("Köy sınırlarını gez", "❓", "kesif"), new("Vergi defteri kayıtları", "📜", "topla"), new("Mültezime haber", "📜", "ulastir"),
            new("Pazar resmini topla", "📜", "ulastir"), new("Gizli ambarı bul", "💰", "topla"), new("Sayım kâğıtları", "❓", "kesif"), new("Af fermanını ilan et", "📜", "topla"), new("Büyük sayım günü", "📜", "ulastir")),
        ["fabrikaci"] = Z("fabrikaci", "uretim", "tas", 4, new("Parça için metal topla", "⚙️", "topla", "⚙️,🔩"), new("Kömür madeninde çalış", "⛏️", "kes"), new("Kazan için odun", "🪵", "topla"), new("Sipariş belgesini ulaştır", "📜", "ulastir"), new("Yeni hammadde keşfi", "❓", "kesif"),
            new("Dişli ve vida topla", "⚙️", "topla", "⚙️,🔩"), new("Cevher kır", "⛏️", "kes"), new("Fabrika yakıtı", "🪵", "topla"), new("Vardiya çizelgesi haberi", "📜", "ulastir"), new("Büyük sipariş günü", "❓", "kesif")),
        ["makinist"] = Z("makinist", "makine", "odun", 3, new("Kazan için odun yığını", "🪵", "topla"), new("Yedek parça topla", "⚙️", "topla", "⚙️,🔩"), new("Ray güzergâhı keşfi", "❓", "kesif"), new("İstasyona telgraf ulaştır", "📜", "ulastir"), new("Traverse için ağaç", "🌳", "kes"),
            new("Pistonlar için yağ ve parça", "🪵", "topla"), new("Yeni hat için keşif", "⚙️", "topla", "⚙️,🔩"), new("Lokomotif yakıtı", "❓", "kesif"), new("Bakım raporu haberi", "📜", "ulastir"), new("Büyük sefer", "🌳", "kes")),
        ["muhendis"] = Z("muhendis", "proje", "kesif", 2, new("Köprü yeri için ölçüm", "❓", "kesif"), new("Plan malzemesi topla", "📐", "topla", "📐,📜"), new("Proje çizimini ulaştır", "📜", "ulastir"), new("Tünel için kaya araştır", "⛰️", "kes"), new("Zemin numuneleri", "🪨", "topla"),
            new("Yeni yol keşfi", "❓", "kesif"), new("Ölçü kâğıtları", "📐", "topla", "📐,📜"), new("Baraj yeri keşfi", "📜", "ulastir"), new("Demiryolu raporu haberi", "⛰️", "kes"), new("Büyük proje günü", "🪨", "topla")),
        ["banker"] = Z("banker", "banka", "hazine", 3, new("Kredi sözleşmesini ulaştır", "📜", "ulastir"), new("Mevduatları topla", "💰", "topla", "💰,🪙"), new("Yeni şube yeri keşfi", "❓", "kesif"), new("Teminat belgeleri", "📜", "topla"), new("Yatırımcıya mektup", "📜", "ulastir"),
            new("Faiz tablosu taşı", "📜", "ulastir"), new("Riskli bölge keşfi", "💰", "topla", "💰,🪙"), new("Hesap defterleri", "❓", "kesif"), new("Banka havalesi haberi", "📜", "topla"), new("Büyük yatırım günü", "📜", "ulastir")),
        ["gazeteci"] = Z("gazeteci", "gazete", "diplomasi", 0.4m, new("Haberi matbaaya ulaştır", "📜", "ulastir"), new("Olay yerini araştır", "❓", "kesif"), new("Röportaj notları topla", "📜", "topla", "📜,📰"), new("Gazeteyi köylere dağıt", "📜", "ulastir"), new("Gizli kaynağı bul", "❓", "kesif"),
            new("Pazar dedikodularını topla", "📜", "ulastir"), new("Savaş cephesi haberi", "❓", "kesif"), new("Seçim sonuçları", "📜", "topla", "📜,📰"), new("Muhabire telgraf", "📜", "ulastir"), new("Büyük manşet günü", "❓", "kesif")),
        ["ekonomist"] = Z("ekonomist", "ekonomi", "hazine", 3, new("Pazar fiyatlarını araştır", "❓", "kesif"), new("Üretim verilerini topla", "📊", "topla", "📊,📜"), new("Raporu yöneticiye ulaştır", "📜", "ulastir"), new("Hazine kayıtları", "💰", "topla"), new("Enflasyon izi keşfi", "❓", "kesif"),
            new("Ticaret dengesi tabloları", "❓", "kesif"), new("Faiz önerisi haberi", "📊", "topla", "📊,📜"), new("Vergi gelirleri", "📜", "ulastir"), new("Kriz habercisi keşfi", "💰", "topla"), new("Büyük ekonomi zirvesi", "❓", "kesif")),
        ["bankaci"] = Z("bankaci", "hesap", "hazine", 3, new("Mevduatları topla", "💰", "topla"), new("Kredi onayını ulaştır", "📜", "ulastir"), new("Yeni müşteri ara", "❓", "kesif"), new("Hesap ekstreleri", "📜", "topla"), new("Havale talimatı", "📜", "ulastir"),
            new("Kampanya broşürü taşı", "💰", "topla"), new("Şube yeri keşfi", "📜", "ulastir"), new("Teminat belgeleri", "❓", "kesif"), new("Müşteri mektupları", "📜", "topla"), new("Büyük kampanya günü", "📜", "ulastir")),
        ["borsaci"] = Z("borsaci", "borsa", "hazine", 3, new("Piyasa söylentilerini araştır", "❓", "kesif"), new("Hisse senetlerini topla", "📈", "topla", "📈,📜"), new("Alım emrini ulaştır", "📜", "ulastir"), new("Portföy belgeleri", "💰", "topla"), new("Satım emrini ulaştır", "📜", "ulastir"),
            new("Yeni şirket keşfi", "❓", "kesif"), new("Endeks tabloları", "📈", "topla", "📈,📜"), new("Kriz haberini taşı", "📜", "ulastir"), new("Hisse devri belgeleri", "💰", "topla"), new("Büyük borsa günü", "📜", "ulastir")),
        ["girisimci"] = Z("girisimci", "is", "hazine", 3, new("Yeni pazar fırsatı ara", "❓", "kesif"), new("Ürün malzemesi topla", "📦", "topla", "📦,💡"), new("Yatırım teklifini ulaştır", "📜", "ulastir"), new("Ortaklardan sermaye topla", "💰", "topla"), new("Rakip ürünleri incele", "❓", "kesif"),
            new("Tanıtım malzemeleri", "❓", "kesif"), new("Dağıtıcıya mektup", "📦", "topla", "📦,💡"), new("Kâr paylarını topla", "📜", "ulastir"), new("Yeni şube yeri keşfi", "💰", "topla"), new("Büyük lansman günü", "❓", "kesif")),
        ["muhasebeci"] = Z("muhasebeci", "muhdef", "hazine", 2, new("Fatura ve fişleri topla", "📜", "topla", "📜,📃"), new("Bilançoyu ulaştır", "📜", "ulastir"), new("Kayıp kaydı ara", "❓", "kesif"), new("Gider makbuzları", "🧾", "topla"), new("Denetçiye belge", "📜", "ulastir"),
            new("Eski defterleri bul", "📜", "topla", "📜,📃"), new("Hesap hatasını araştır", "📜", "ulastir"), new("Vergi beyannamesi", "❓", "kesif"), new("Mali rapor haberi", "🧾", "topla"), new("Büyük bilanço günü", "📜", "ulastir")),
        ["yazilimci"] = Z("yazilimci", "kod", "kesif", 2, new("Hata kaynağını ara", "❓", "kesif"), new("Kod parçalarını topla", "💾", "topla", "💾,⚙️"), new("Güncellemeyi sunucuya ulaştır", "📜", "ulastir"), new("Donanım parçaları topla", "🔩", "topla"), new("Yeni sistem yeri keşfi", "❓", "kesif"),
            new("Veri disklerini topla", "❓", "kesif"), new("Kullanıcı bildirimini ulaştır", "💾", "topla", "💾,⚙️"), new("Yedek parçalar", "📜", "ulastir"), new("Ağ kablosu güzergâhı keşfi", "🔩", "topla"), new("Büyük sürüm günü", "❓", "kesif")),
        ["doktor"] = Z("doktor", "hasta", "ot", 3, new("İlaç otlarını topla", "🌿", "topla", "🌿,🍃"), new("Hasta çağrısını ulaştır", "📜", "ulastir"), new("Salgın kaynağını araştır", "❓", "kesif"), new("Aşı malzemesi topla", "💊", "topla", "💊,🌿"), new("Sargı için kabuk", "🌳", "kes"),
            new("Ameliyat ilaçları", "🌿", "topla", "🌿,🍃"), new("Uzak köye doktor haberi", "📜", "ulastir"), new("Karantina bölgesi keşfi", "❓", "kesif"), new("Şifalı ağaç kabuğu", "💊", "topla", "💊,🌿"), new("Büyük aşı kampanyası", "🌳", "kes")),
        ["ogretmen"] = Z("ogretmen", "okul", "kesif", 2, new("Ders kitaplarını topla", "📚", "topla", "📚,📜"), new("Öğrencilere ödev taşı", "📜", "ulastir"), new("Yeni okul yeri keşfi", "❓", "kesif"), new("Sıra için odun", "🪵", "topla"), new("Karne ve belgeler", "📜", "ulastir"),
            new("Tahta ve tebeşir", "📚", "topla", "📚,📜"), new("Veli mektupları", "📜", "ulastir"), new("Müfredat haberi", "❓", "kesif"), new("Köy okulu için malzeme", "🪵", "topla"), new("Büyük mezuniyet günü", "📜", "ulastir")),
        ["vergiuzmani"] = Z("vergiuzmani", "vplan", "hazine", 3, new("Mükellef bildirimini ulaştır", "📜", "ulastir"), new("Vergi belgelerini topla", "📜", "topla", "📜,📃"), new("Usulsüzlük izi ara", "❓", "kesif"), new("Denetim bulguları", "💰", "topla"), new("Mükellefe mektup", "📜", "ulastir"),
            new("Muafiyet dilekçeleri", "📜", "ulastir"), new("Gizli hesap keşfi", "📜", "topla", "📜,📃"), new("Vergi iadesi", "❓", "kesif"), new("Plan raporu haberi", "💰", "topla"), new("Büyük denetim günü", "📜", "ulastir")),
        ["cirak"] = Z("cirak", "yardim", "odun", 2,
            new("Köye odun topla", "🪵", "topla", null, "odun"), new("Meyve topla", "🍎", "topla", "🍎,🍐", "yiyecek"), new("Taş topla", "🪨", "topla", null, "tas"), new("Şifalı ot topla", "🌿", "topla", "🌿,🍃", "ot"),
            new("Ağaç kes", "🌳", "kes", null, "odun"), new("Yemek için geyik avla", "🦌", "av", null, "yiyecek"), new("Çevreyi keşfet", "❓", "kesif", null, "kesif"), new("Haber taşı", "📜", "ulastir", null, "diplomasi")),
    };

    public static AnlikGorev[]? Zincir(string meslek) => Zincirler.GetValueOrDefault(meslek);
    public static AnlikGorev? Bul(string? kod) => Zincirler.Values.SelectMany(z => z).FirstOrDefault(g => g.Kod == kod);

    /// <summary>Oyuncunun sıradaki görevi (zincir adımı + tur). Zincir bitince başa döner ve tur artar.</summary>
    public static (AnlikGorev Gorev, int Adim, int Toplam, int Tur, AnlikGorev? Sonraki)? Siradaki(string meslek, int tamamlanan)
    {
        if (Zincir(meslek) is not { Length: > 0 } z) return null;
        var i = tamamlanan % z.Length;
        return (z[i], i + 1, z.Length, tamamlanan / z.Length + 1, z[(i + 1) % z.Length]);
    }

    public static decimal TurCarpani(int tur) => 1m + TurArtisi * Math.Min(tur - 1, 5);

    /// <summary>İstemciye gösterilen durum.</summary>
    public static object? Durum(string meslek, int tamamlanan, string mevsim = "yaz")
    {
        if (Siradaki(meslek, tamamlanan) is not { } s) return null;
        var g = s.Gorev; var z = Zincir(meslek)!; var i0 = s.Adim - 1;
        return new
        {
            adim = s.Adim, toplam = s.Toplam, tur = s.Tur, sonraki = s.Adim < s.Toplam ? s.Sonraki?.Ad : "Yeni tur (daha çok ödül)",
            siradakiler = Enumerable.Range(1, 3).Where(n => i0 + n < z.Length).Select(n => z[i0 + n].Ad).ToArray(),
            gorev = new { kod = g.Kod, ad = g.Ad, mod = g.Mod, simge = g.Simge, simgeler = Mevsimler.Simgeler(mevsim, g.OdulTuru, g.Mod) ?? g.Simgeler, odulTuru = g.OdulTuru, odul = Math.Round(g.Odul * TurCarpani(s.Tur) * Mevsimler.Carpan(mevsim, g.OdulTuru, g.Mod), 2), sure = g.Sure, hedef = g.Hedef, aciklama = g.Aciklama },
        };
    }
}

/// <summary>Açık anlık görev oturumları ve saatlik hak (bellekte; tek sunucu örneği için yeterli).</summary>
public sealed class AnlikOturumlari
{
    public readonly ConcurrentDictionary<Guid, (Guid Kim, string Kod, DateTimeOffset Basla)> Acik = new();
    public readonly ConcurrentDictionary<Guid, List<DateTimeOffset>> Bitenler = new();
    /// <summary>Casusun aynı kabileye art arda sızmasını önler: (casus, hedef kabile) → son sızma.</summary>
    public readonly ConcurrentDictionary<(Guid, int), DateTimeOffset> SonSizma = new();
}

public sealed class AnlikGorevKurallari(DunyaDb db, TimeProvider saat, AnlikOturumlari oturumlar, IstekDeposu depo, IRastgele zar, Microsoft.Extensions.Configuration.IConfiguration ayar)
{
    /// <summary>Saatte en çok bu kadar anlık görev oynanabilir; ödüller küçük olduğu için bu sınır dengeyi korur.</summary>
    public const int SaattaEnCok = 30;
    public static readonly TimeSpan Pencere = TimeSpan.FromHours(1);

    Task KilitleOda(int id) => db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Odalar" WHERE "Id" = {id} FOR UPDATE""");

    int Kullanilan(Guid kim, DateTimeOffset simdi)
    {
        var l = oturumlar.Bitenler.GetOrAdd(kim, _ => []);
        lock (l) { l.RemoveAll(t => simdi - t >= Pencere); return l.Count; }
    }

    public async Task<(Sonuc, object?)> BaslatAsync(Guid kim, string? kod)
    {
        var o = await db.Oyuncular.AsNoTracking().SingleAsync(x => x.Id == kim);
        if (o.OdaId is null) return (Sonuc.Hatali(404, "Bir odada değilsin."), null);
        if (o.Durum is "ata" or "hasta") return (Sonuc.Hatali(403, o.Durum == "ata" ? "Ata ruhları görev yapamaz." : "Hastayken görev yapamazsın."), null);
        if (kod is not null && kod.StartsWith("istek:")) return IstekBaslat(o, kod);
        if (kod is not null && kod.StartsWith("sizma:")) return await SizmaBaslatAsync(o, kod);
        var g = AnlikGorevler.Bul(kod);
        if (g is null) return (Sonuc.Hatali(400, "Böyle bir anlık görev yok."), null);
        if (g.Meslek != o.Meslek) return (Sonuc.Hatali(403, "Bu görev mesleğine uygun değil."), null);
        if (AnlikGorevler.Siradaki(o.Meslek, o.AnlikAdim) is not { } s || s.Gorev.Kod != g.Kod) return (Sonuc.Hatali(409, "Bu görev şu an sıranda değil; önce sıradaki görevi yap."), null);
        var simdi = saat.GetUtcNow();
        if (Kullanilan(kim, simdi) >= SaattaEnCok) return (Sonuc.Hatali(429, $"Bu saat için anlık görev hakkın doldu (saatte {SaattaEnCok}). Biraz sonra yeniden dene."), null);
        foreach (var eski in oturumlar.Acik.Where(x => simdi - x.Value.Basla > TimeSpan.FromHours(24)).Select(x => x.Key).ToArray()) oturumlar.Acik.TryRemove(eski, out _);
        foreach (var eski in oturumlar.Acik.Where(x => x.Value.Kim == kim).Select(x => x.Key).ToArray()) oturumlar.Acik.TryRemove(eski, out _);   // aynı anda tek oturum
        var jeton = Guid.NewGuid();
        oturumlar.Acik[jeton] = (kim, g.Kod, simdi);
        return (Sonuc.Ok, new { token = jeton, sure = g.Sure });
    }

    const int SizmaSuresi = 30;
    static readonly TimeSpan SizmaBekleme = TimeSpan.FromMinutes(15);

    /// <summary>Casusun gizli operasyonu: başka bir kabileye sız (sandıklara ulaş), ambarından yağma yap, belge bul.</summary>
    async Task<(Sonuc, object?)> SizmaBaslatAsync(Oyuncu o, string kod)
    {
        if (o.Meslek != Meslekler.Casus) return (Sonuc.Hatali(403, "Gizli operasyonları yalnızca casuslar yapabilir."), null);
        if (!int.TryParse(kod["sizma:".Length..], out var hedef)) return (Sonuc.Hatali(400, "Geçersiz hedef."), null);
        if (hedef == o.OdaId) return (Sonuc.Hatali(400, "Kendi kabilene sızılmaz."), null);
        var h = await db.Odalar.AsNoTracking().Where(x => x.Id == hedef).Select(x => new { x.Ad }).SingleOrDefaultAsync();
        if (h is null) return (Sonuc.Hatali(404, "Böyle bir kabile yok."), null);
        var simdi = saat.GetUtcNow();
        if (oturumlar.SonSizma.TryGetValue((o.Id, hedef), out var son) && simdi - son < SizmaBekleme) return (Sonuc.Hatali(429, $"Bu kabileye az önce sızdın; {Math.Ceiling((SizmaBekleme - (simdi - son)).TotalMinutes)} dakika sonra yeniden dene."), null);
        if (Kullanilan(o.Id, simdi) >= SaattaEnCok) return (Sonuc.Hatali(429, $"Bu saat için görev hakkın doldu (saatte {SaattaEnCok})."), null);
        foreach (var eski in oturumlar.Acik.Where(x => x.Value.Kim == o.Id).Select(x => x.Key).ToArray()) oturumlar.Acik.TryRemove(eski, out _);
        var jeton = Guid.NewGuid(); oturumlar.Acik[jeton] = (o.Id, kod, simdi);
        return (Sonuc.Ok, new { token = jeton, sure = SizmaSuresi, gorev = new { kod, ad = $"Sızma: {h.Ad}", mod = "kesif", simge = "📦", simgeler = (string?)null, odulTuru = "yagma", odul = 0m, sure = SizmaSuresi, hedef = 5, aciklama = "Gizlice içeri sız: soru işaretli sandıklara ulaş. Kimse seni görmedi!" } });
    }

    async Task<(Sonuc, object?)> SizmaBitirAsync(Guid kim, (Guid Kim, string Kod, DateTimeOffset Basla) s, int skor)
    {
        var simdi = saat.GetUtcNow();
        if ((simdi - s.Basla).TotalSeconds < SizmaSuresi * 0.3) return (Sonuc.Hatali(400, "Görev bu kadar çabuk bitmez."), null);
        skor = Math.Clamp(skor, 0, 100);
        if (!int.TryParse(s.Kod["sizma:".Length..], out var hedefId)) return (Sonuc.Hatali(400, "Geçersiz hedef."), null);
        await using var tx = await db.Database.BeginTransactionAsync();
        var o = await db.Oyuncular.SingleAsync(x => x.Id == kim);
        if (o.OdaId is not { } odaId || o.Meslek != Meslekler.Casus || hedefId == odaId) return (Sonuc.Hatali(409, "Artık bu operasyonu yapamazsın."), null);
        foreach (var id in new[] { odaId, hedefId }.OrderBy(x => x)) await KilitleOda(id);                  // iki odayı hep aynı sırayla kilitle (kilitlenme olmasın)
        var kendi = await db.Odalar.SingleAsync(x => x.Id == odaId);
        var hedef = await db.Odalar.SingleOrDefaultAsync(x => x.Id == hedefId);
        if (hedef is null) return (Sonuc.Hatali(404, "Hedef kabile artık yok."), null);
        var basari = skor >= AnlikGorevler.BasariSkoru; decimal yiyecek = 0, odun = 0, tas = 0; var belge = 0;
        if (basari)
        {
            decimal Al(decimal stok) => Math.Max(0m, Math.Min(stok, Math.Min(Math.Round(stok * 0.10m * skor / 100m, 1), 30m * skor / 100m)));   // ambarın %10'u, en çok 30
            yiyecek = Al(hedef.Yiyecek); odun = Al(hedef.Odun); tas = Al(hedef.Tas);
            hedef.Yiyecek -= yiyecek; hedef.Odun -= odun; hedef.Tas -= tas;
            kendi.Yiyecek += yiyecek; kendi.Odun += odun; kendi.Tas += tas; kendi.YilUretimi += yiyecek + odun + tas;
            if (zar.Sonraki() < 0.15 + 0.35 * skor / 100.0) { kendi.Belge++; belge = 1; }
            if (yiyecek + odun + tas > 0) db.Kronikler.Add(new Kronik { OdaId = hedef.Id, Metin = "Ambardan gizemli şekilde eşya kayboldu; kabile çevresinde yabancı biri dolaşmış olabilir.", Zaman = simdi });   // kimin yaptığı belli değil
            o.YilGorev++;
        }
        oturumlar.SonSizma[(kim, hedefId)] = simdi;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        var l = oturumlar.Bitenler.GetOrAdd(kim, _ => []);
        lock (l) l.Add(simdi);
        return (Sonuc.Ok, new { skor, odulTuru = "yagma", miktar = yiyecek + odun + tas, basari, yiyecek, odun, tas, belge, sonraki = (string?)null, turTamam = false, yardim = false });
    }

    const int IstekSuresi = 25;
    const decimal IstekOdulu = 6m * 1.25m;   // yardım ödülü: normal görevden %25 fazla

    /// <summary>Yardım isteği için süresiz pencere: istemciye oyunun tanımı da döner (zincirdeki göreve bağlı değildir).</summary>
    (Sonuc, object?) IstekBaslat(Oyuncu o, string kod)
    {
        if (!int.TryParse(kod["istek:".Length..], out var id)) return (Sonuc.Hatali(400, "Geçersiz istek."), null);
        var simdi = saat.GetUtcNow();
        if (depo.Bul(id, simdi) is not { Acik: true } i || i.OdaId != o.OdaId) return (Sonuc.Hatali(409, "İstek artık geçerli değil (karşılandı ya da süresi doldu)."), null);
        if (i.Isteyen == o.Id) return (Sonuc.Hatali(400, "Kendi isteğine yardım edemezsin."), null);
        if (!IstekDeposu.YardimEdebilir(o.Meslek, i.Tur)) return (Sonuc.Hatali(403, "Bu isteğe mesleğin uygun değil."), null);
        if (Kullanilan(o.Id, simdi) >= SaattaEnCok) return (Sonuc.Hatali(429, $"Bu saat için görev hakkın doldu (saatte {SaattaEnCok})."), null);
        foreach (var eski in oturumlar.Acik.Where(x => x.Value.Kim == o.Id).Select(x => x.Key).ToArray()) oturumlar.Acik.TryRemove(eski, out _);
        var jeton = Guid.NewGuid(); oturumlar.Acik[jeton] = (o.Id, kod, simdi);
        var sure = i.Tur == "sure";
        return (Sonuc.Ok, new
        {
            token = jeton, sure = IstekSuresi,
            gorev = new { kod, ad = sure ? $"@{i.IsteyenAd} için yardım" : $"Yardım: {IstekDeposu.Etiket(i.Tur)} topla", mod = "topla", simge = IstekDeposu.Simge(i.Tur), simgeler = (string?)null, odulTuru = sure ? "yardim" : i.Tur, odul = sure ? 0m : IstekOdulu, sure = IstekSuresi, hedef = 10, aciklama = sure ? "Yardıma koş: topladıkça arkadaşının görev süresi kısalır." : $"@{i.IsteyenAd} {IstekDeposu.Etiket(i.Tur)} istiyor: dolaşıp topla, ambara girsin." },
        });
    }

    async Task<(Sonuc, object?)> IstekBitirAsync(Guid kim, (Guid Kim, string Kod, DateTimeOffset Basla) s, int skor)
    {
        var simdi = saat.GetUtcNow();
        if ((simdi - s.Basla).TotalSeconds < IstekSuresi * 0.3) return (Sonuc.Hatali(400, "Görev bu kadar çabuk bitmez."), null);
        skor = Math.Clamp(skor, 0, 100);
        if (!int.TryParse(s.Kod["istek:".Length..], out var id) || depo.Bul(id, simdi) is not { Acik: true } i) return (Sonuc.Hatali(409, "İstek artık geçerli değil (karşılandı ya da süresi doldu)."), null);
        await using var tx = await db.Database.BeginTransactionAsync();
        var o = await db.Oyuncular.SingleAsync(x => x.Id == kim);
        if (o.OdaId is not { } odaId || odaId != i.OdaId) return (Sonuc.Hatali(409, "Artık bu isteğe yardım edemezsin."), null);
        await KilitleOda(odaId);
        var oda = await db.Odalar.SingleAsync(x => x.Id == odaId);
        var basari = skor >= AnlikGorevler.BasariSkoru; decimal miktar = 0; var kapandi = false;
        var ad = await db.Users.Where(u => u.Id == kim).Select(u => u.UserName!).SingleAsync();
        if (i.Tur == "sure")
        {
            if (basari)
            {
                var gorev = await db.Gorevler.SingleOrDefaultAsync(x => x.Id == i.GorevId && !x.Toplandi);
                if (gorev is not null)
                {
                    var toplam = TimeSpan.FromHours(GorevTanimlari.Bul(gorev.Kod)?.Saat ?? 1);
                    var yeni = gorev.Bitis - toplam / 10;                                // her yardım süreyi %10 kısaltır
                    var enErken = gorev.Baslangic + toplam / 2;                          // en çok yarıya kadar
                    if (yeni < enErken) yeni = enErken;
                    if (yeni < simdi) yeni = simdi;
                    if (yeni < gorev.Bitis) { gorev.Bitis = yeni; Bildirimler.Ekle(db, i.Isteyen, "yardim", $"⏳ @{ad} görevine yardım etti: süre kısaldı.", simdi); }
                }
                kapandi = depo.Katki(i, 1);
            }
        }
        else
        {
            miktar = Math.Round(IstekOdulu * skor / 100m * Ustalik.Carpan(Ustalik.Seviye(o.Ustalik)), 2);
            switch (i.Tur) { case "yiyecek": oda.Yiyecek += miktar; break; case "odun": oda.Odun += miktar; break; case "tas": oda.Tas += miktar; break; case "ot": oda.Ot += miktar; break; }
            oda.YilUretimi += miktar;
            kapandi = depo.Katki(i, miktar);
        }
        if (kapandi) Bildirimler.Ekle(db, i.Isteyen, "yardim", i.Tur == "sure" ? "✅ Görev süren için yeterince yardım geldi, teşekkürler!" : $"✅ İsteğin karşılandı: {IstekDeposu.Etiket(i.Tur)}. Ambara girdi!", simdi);
        if (basari) o.YilGorev++;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        var l = oturumlar.Bitenler.GetOrAdd(kim, _ => []);
        lock (l) l.Add(simdi);
        return (Sonuc.Ok, new { skor, odulTuru = i.Tur, miktar, basari, sonraki = (string?)null, turTamam = false, yardim = true, kapandi });
    }

    /// <summary>Şefin ortak görevi varsa aynı türdeki başarılı görev ilerlemeyi bir artırır; hedef dolunca kabile ödül alır, süre dolduysa görev kapanır.</summary>
    async Task OrtakIlerlet(Dunya20.Veri.Oda oda, string tur, DateTimeOffset simdi)
    {
        if (oda.OrtakTur is not { } ot || oda.OrtakBitis is not { } bitis) return;
        if (simdi > bitis) { oda.OrtakTur = null; oda.OrtakBitis = bitis.AddHours(KoyKurallari.OrtakBeklemeSaat); oda.OrtakHedef = 0; oda.OrtakIlerleme = 0; return; }
        if (ot != tur) return;
        oda.OrtakIlerleme++;
        if (oda.OrtakIlerleme < oda.OrtakHedef) return;
        var bonus = oda.OrtakHedef * 2m;
        switch (ot)
        {
            case "yiyecek": oda.Yiyecek += bonus; break;
            case "odun": oda.Odun += bonus; break;
            case "tas": oda.Tas += bonus; break;
            case "ot": oda.Ot += bonus; break;
            case "kesif": oda.KesifPuani += oda.OrtakHedef; break;
            case "ordu": oda.OrduGucu += oda.OrtakHedef * 0.5m; break;
        }
        oda.Moral = Math.Min(100, oda.Moral + 5);
        await Bildirimler.OdayaAsync(db, oda.Id, "gorev", $"🎉 Ortak görev tamamlandı! Kabile ödül kazandı: {(ot is "kesif" ? oda.OrtakHedef : bonus)} {KoyKurallari.OrtakAd(ot)}, moral +5.", simdi);
        db.Kronikler.Add(new Dunya20.Veri.Kronik { OdaId = oda.Id, Metin = $"Ortak görev tamamlandı: {oda.OrtakHedef} {KoyKurallari.OrtakAd(ot)} görevi.", Zaman = simdi });
        oda.OrtakTur = null; oda.OrtakBitis = simdi.AddHours(KoyKurallari.OrtakBeklemeSaat); oda.OrtakHedef = 0; oda.OrtakIlerleme = 0;     // bir sonraki ortak görev 6 saat sonra
    }

    public async Task<(Sonuc, object?)> BitirAsync(Guid kim, Guid jeton, int skor)
    {
        if (!oturumlar.Acik.TryRemove(jeton, out var s) || s.Kim != kim) return (Sonuc.Hatali(400, "Anlık görev oturumu geçersiz ya da süresi dolmuş."), null);
        if (s.Kod.StartsWith("istek:")) return await IstekBitirAsync(kim, s, skor);
        if (s.Kod.StartsWith("sizma:")) return await SizmaBitirAsync(kim, s, skor);
        var g = AnlikGorevler.Bul(s.Kod)!;
        var simdi = saat.GetUtcNow(); var gecen = (simdi - s.Basla).TotalSeconds;
        if (gecen < g.Sure * 0.3) return (Sonuc.Hatali(400, "Görev bu kadar çabuk bitmez."), null);
        skor = Math.Clamp(skor, 0, 100);
        await using var tx = await db.Database.BeginTransactionAsync();
        var o = await db.Oyuncular.SingleAsync(x => x.Id == kim);
        if (o.OdaId is not { } odaId || o.Meslek != g.Meslek) return (Sonuc.Hatali(409, "Artık bu görevi yapamazsın."), null);
        if (AnlikGorevler.Siradaki(o.Meslek, o.AnlikAdim) is not { } sira || sira.Gorev.Kod != g.Kod) return (Sonuc.Hatali(409, "Bu görev artık sıranda değil."), null);
        await KilitleOda(odaId);
        var oda = await db.Odalar.SingleAsync(x => x.Id == odaId);
        var mevsim = Mevsimler.Bul(oda.YilBaslangic, simdi, Mevsimler.YilSuresi(ayar));
        var miktar = Math.Round(g.Odul * AnlikGorevler.TurCarpani(sira.Tur) * Mevsimler.Carpan(mevsim, g.OdulTuru, g.Mod) * skor / 100m * Ustalik.Carpan(Ustalik.Seviye(o.Ustalik)), 2);
        switch (g.OdulTuru)
        {
            case "yiyecek": oda.Yiyecek += miktar; break;
            case "odun": oda.Odun += miktar; break;
            case "tas": oda.Tas += miktar; break;
            case "ot": oda.Ot += miktar; break;
            case "kesif": oda.KesifPuani += miktar; break;
            case "diplomasi": oda.DiplomasiPuani += miktar; break;
            case "ordu": oda.OrduGucu += g.Meslek is "asker" or "komutan" or "zirhci" or "sovalye" ? miktar : Math.Round(miktar * 0.4m, 2); break;
            case "hazine": oda.Hazine += miktar; break;
        }
        var basari = skor >= AnlikGorevler.BasariSkoru;
        if (basari)
        {
            o.AnlikAdim++;                                                         // sıradaki (farklı) görev açılır
            o.YilGorev++;                                                           // çağ koşullarındaki "görev katılımı" ve "üretim" anlık görevlerle de dolar
            if (g.OdulTuru is "yiyecek" or "odun" or "tas" or "ot") oda.YilUretimi += miktar;
            await OrtakIlerlet(oda, g.OdulTuru, simdi);
        }                                                  // başarılı: sıradaki (farklı) görev açılır; başarısızsa aynı görev tekrarlanır
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        var l = oturumlar.Bitenler.GetOrAdd(kim, _ => []);
        lock (l) l.Add(simdi);
        var yeni = AnlikGorevler.Siradaki(o.Meslek, o.AnlikAdim);
        return (Sonuc.Ok, new { skor, odulTuru = g.OdulTuru, miktar, basari, sonraki = basari ? yeni?.Gorev.Ad : null, turTamam = basari && sira.Adim == sira.Toplam });
    }
}
