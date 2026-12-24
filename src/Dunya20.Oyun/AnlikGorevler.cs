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
            var hedef = o.Mod switch { "topla" => 8 + i / 2, "av" => 4 + i / 3, "kes" => 4 + i / 3, "kesif" => 3 + i / 3, _ => 1 + i / 3 } + (i == ogeler.Length - 1 ? 2 : 0);
            var odul = Math.Round(baz * (1 + 0.3m * i) * (i == ogeler.Length - 1 ? 1.8m : 1m), baz < 1 ? 2 : 1);
            var yonerge = o.Mod switch { "topla" => "Dolaş ve topla.", "av" => "Yaklaşınca kaçarlar: köşeye sıkıştırıp yakala.", "kes" => "Yanında bekleyip işi bitir, sonra sıradakine geç.", "kesif" => "Soru işaretli yerlere ulaş.", _ => "Haberi karşı bayrağa ulaştır; kurtlardan kaç." };
            return new AnlikGorev($"{on}_{i + 1}", meslek, o.Ad, o.Mod, o.Simge, o.Tur ?? tur, odul, 25 + i, hedef, yonerge, o.Simgeler);
        }).ToArray();

    public static readonly Dictionary<string, AnlikGorev[]> Zincirler = new()
    {
        ["sifaci"] = Z("sifaci", "ot", "ot", 3,
            new("Çayır otları", "🌿", "topla"), new("Dere kenarı nane ve ısırgan", "🍃", "topla", "🍃,🌿"), new("Dağ çiçekleri", "🌼", "topla", "🌼,🌸,🌺"), new("Nadir kökler", "🪴", "kes"),
            new("Orman mantarları", "🍄", "topla"), new("Kaya yosunu", "🌱", "kes"), new("Sedir kozalakları", "🌲", "topla", "🌲,🌰"), new("Bataklık otları", "🌾", "topla", "🌾,🍃"),
            new("Gece çiçeği", "🌸", "kes"), new("Büyük şifa seferi", "🌿", "topla", "🌿,🍃,🌼")),
        ["toplayici"] = Z("toplayici", "meyve", "yiyecek", 3,
            new("Meyve topla", "🍎", "topla", "🍎,🍐"), new("Mantar ve kök", "🍄", "topla", "🍄,🥔"), new("Fındık ve ceviz", "🌰", "topla", "🌰,🥜"), new("Yaban arısı balı", "🍯", "kes"),
            new("Böğürtlen çalıları", "🫐", "topla", "🫐,🍓"), new("Kuş yumurtaları", "🥚", "topla"), new("Nehir kıyısı kökleri", "🥔", "topla"), new("Elma bahçesi", "🍏", "topla", "🍏,🍎"),
            new("Bal kovanları", "🍯", "kes"), new("Büyük hasat günü", "🍇", "topla", "🍎,🍇,🍐,🍄")),
        ["avci"] = Z("avci", "av", "yiyecek", 3,
            new("Tavşan avı", "🐇", "av"), new("Geyik sürüsü", "🦌", "av"), new("Yaban domuzu", "🐗", "av"), new("Kuş sürüsü", "🦆", "av", "🦆,🐇"),
            new("Keklik avı", "🐦", "av"), new("Yaban keçisi", "🐐", "av"), new("Ceylan sürüsü", "🦌", "av", "🦌,🐇"), new("Ayı izi", "🐻", "av"),
            new("Göl kenarı", "🐟", "av", "🐟,🦆"), new("Büyük av seferi", "🦬", "av", "🦬,🦌,🐗")),
        ["oduncu"] = Z("oduncu", "agac", "odun", 3,
            new("Çalılık temizliği", "🌳", "kes"), new("Meşe ormanı", "🌳", "kes"), new("Çam ağaçları", "🌲", "kes"), new("Dağınık kütükler", "🪵", "topla"),
            new("Huş ağaçları", "🌳", "kes"), new("Kuru dallar", "🪵", "topla"), new("Kayın ormanı", "🌳", "kes"), new("Yıkılmış ağaçlar", "🪵", "topla"),
            new("Kalın gövdeler", "🌲", "kes"), new("Dev ağaç", "🌲", "kes", "🌲,🌳")),
        ["tasusta"] = Z("tasusta", "tas", "tas", 3,
            new("Çakıl topla", "🪨", "topla"), new("Küçük kayalar", "🪨", "kes"), new("Büyük kayalar", "⛰️", "kes", "⛰️,🪨"), new("Taş ocağı", "🪨", "kes"),
            new("Dere taşları", "🪨", "topla"), new("Kireç taşı", "⛰️", "kes"), new("Yassı taşlar", "🪨", "topla"), new("Mermer damarı", "⛰️", "kes"),
            new("Duvar taşları", "🪨", "topla"), new("Anıt taşı", "🗿", "kes", "🗿,⛰️")),
        ["insaatci"] = Z("insaatci", "kereste", "odun", 2,
            new("Dal topla", "🪵", "topla"), new("Kereste yığını", "🪵", "topla"), new("Halat ve bağ", "🧵", "topla", "🧵,🌾"), new("Kazık ve direk", "🪓", "topla", "🪵,🪓"),
            new("Kamış demetleri", "🌾", "topla"), new("Kil topla", "🧱", "topla"), new("Çatı dalları", "🪵", "topla"), new("Taş temel", "🪨", "topla"),
            new("Kereste testeresi", "🪚", "kes", "🪵"), new("Büyük şantiye", "🏗️", "topla", "🪵,🧵,🪓,🧱")),
        ["izci"] = Z("izci", "kesif", "kesif", 1,
            new("Yakın mağaralar", "❓", "kesif"), new("Vadi keşfi", "❓", "kesif"), new("Dağ geçidi", "❓", "kesif"), new("Uzak ormanlar", "❓", "kesif"),
            new("Nehir kaynağı", "❓", "kesif"), new("Kayıp patika", "❓", "kesif"), new("Sisli bataklık", "❓", "kesif"), new("Yüksek tepe", "❓", "kesif"),
            new("Terk edilmiş kamp", "❓", "kesif"), new("Efsanevi mağara", "❓", "kesif")),
        ["elci"] = Z("elci", "haber", "diplomasi", 0.4m,
            new("Yakın köye haber", "📜", "ulastir"), new("Komşu vadiye haber", "📜", "ulastir"), new("Pazar yeri haberi", "📜", "ulastir"), new("Uzak boy haberi", "📜", "ulastir"),
            new("Dağ kabilesi", "📜", "ulastir"), new("Nehir boyu", "📜", "ulastir"), new("Orman halkı", "📜", "ulastir"), new("Ticaret kervanı", "📜", "ulastir"),
            new("Barış mesajı", "🕊️", "ulastir"), new("Büyük elçilik", "📜", "ulastir")),
        ["ciftci"] = Z("ciftci", "hasat", "yiyecek", 3,
            new("Arpa hasadı", "🌾", "topla"), new("Sebze bahçesi", "🥕", "topla", "🥕,🌽"), new("Buğday hasadı", "🌾", "topla"), new("Üzüm bağı", "🍇", "topla"),
            new("Mısır tarlası", "🌽", "topla"), new("Havuç sökümü", "🥕", "topla"), new("Zeytin toplama", "🫒", "topla"), new("Bal kabağı", "🎃", "topla"),
            new("Meyve bahçesi", "🍎", "topla", "🍎,🍐"), new("Büyük hasat bayramı", "🌽", "topla", "🌾,🌽,🥕,🍇")),
        ["madenci"] = Z("madenci", "maden", "tas", 4,
            new("Cevher kırıntıları", "⛏️", "topla"), new("Bakır damarı", "⛏️", "kes"), new("Kalay damarı", "⛏️", "kes"), new("Derin galeri", "⛏️", "kes"),
            new("Kömür damarı", "⛏️", "kes"), new("Demir cevheri", "⛏️", "kes"), new("Gümüş damarı", "⛏️", "kes"), new("Kristal mağara", "💎", "kes", "💎,⛏️"),
            new("Eski maden", "⛏️", "topla"), new("Zengin cevher yatağı", "💎", "kes", "💎,⛏️")),
        ["asker"] = Z("asker", "devriye", "ordu", 1,
            new("Köy devriyesi", "🚩", "kesif"), new("Talim hedefleri", "🎯", "kes"), new("Sınır nöbeti", "🚩", "ulastir"), new("Kurt avı", "🐺", "av"),
            new("Gözcü kulesi", "👁️", "kesif"), new("Silah talimi", "🎯", "kes"), new("Gece devriyesi", "🚩", "kesif"), new("Büyük tatbikat", "🎯", "kes")),
        ["komutan"] = Z("komutan", "talim", "ordu", 1.5m,
            new("Birlik yoklaması", "🎯", "kes"), new("Gönüllüleri topla", "🪖", "topla", "🪖,🛡️"), new("Silah sayımı", "🗡️", "topla"), new("Strateji haberi", "📜", "ulastir"),
            new("Saha keşfi", "🚩", "kesif"), new("Kışla talimi", "🎯", "kes"), new("Askerleri toplama", "🪖", "topla", "🪖,🛡️"), new("Büyük tatbikat", "🎯", "kes")),
        ["casus"] = Z("casus", "gizli", "kesif", 1,
            new("Pazarda kulak kabart", "❓", "kesif"), new("Gizli mesaj taşı", "📜", "ulastir", null, "diplomasi"), new("Evrak topla", "📜", "topla", "📜,📃", "diplomasi"), new("Geceyi gözle", "❓", "kesif"),
            new("İz sür", "❓", "kesif"), new("Sınır ötesi haber", "📜", "ulastir", null, "diplomasi"), new("Gizli yolları bul", "❓", "kesif"), new("Büyük keşif", "❓", "kesif")),
        ["cirak"] = Z("cirak", "yardim", "odun", 2,
            new("Köye odun topla", "🪵", "topla", null, "odun"), new("Meyve topla", "🍎", "topla", "🍎,🍐", "yiyecek"), new("Taş topla", "🪨", "topla", null, "tas"), new("Şifalı ot topla", "🌿", "topla", "🌿,🍃", "ot"),
            new("Ağaç kes", "🌳", "kes", null, "odun"), new("Tavşan avla", "🐇", "av", null, "yiyecek"), new("Çevreyi keşfet", "❓", "kesif", null, "kesif"), new("Haber taşı", "📜", "ulastir", null, "diplomasi")),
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
        foreach (var eski in oturumlar.Acik.Where(x => simdi - x.Value.Basla > TimeSpan.FromMinutes(10)).Select(x => x.Key).ToArray()) oturumlar.Acik.TryRemove(eski, out _);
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
            case "ordu": oda.OrduGucu += miktar; break;
        }
        var basari = skor >= AnlikGorevler.BasariSkoru;
        if (basari)
        {
            o.AnlikAdim++;                                                         // sıradaki (farklı) görev açılır
            o.YilGorev++;                                                           // çağ koşullarındaki "görev katılımı" ve "üretim" anlık görevlerle de dolar
            if (g.OdulTuru is "yiyecek" or "odun" or "tas" or "ot") oda.YilUretimi += miktar;
        }                                                  // başarılı: sıradaki (farklı) görev açılır; başarısızsa aynı görev tekrarlanır
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        var l = oturumlar.Bitenler.GetOrAdd(kim, _ => []);
        lock (l) l.Add(simdi);
        var yeni = AnlikGorevler.Siradaki(o.Meslek, o.AnlikAdim);
        return (Sonuc.Ok, new { skor, odulTuru = g.OdulTuru, miktar, basari, sonraki = basari ? yeni?.Gorev.Ad : null, turTamam = basari && sira.Adim == sira.Toplam });
    }
}
