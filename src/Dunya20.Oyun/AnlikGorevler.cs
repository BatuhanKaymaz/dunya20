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

    static AnlikGorev G(string kod, string meslek, string ad, string mod, string simge, string tur, decimal odul, int sure, int hedef, string aciklama, string? simgeler = null)
        => new(kod, meslek, ad, mod, simge, tur, odul, sure, hedef, aciklama, simgeler);

    public static readonly Dictionary<string, AnlikGorev[]> Zincirler = new()
    {
        ["sifaci"] = [
            G("ot_1", "sifaci", "Çayır otları", "topla", "🌿", "ot", 3, 25, 8, "Çayırda dolaş, şifalı otları topla."),
            G("ot_2", "sifaci", "Dere kenarı nane ve ısırgan", "topla", "🍃", "ot", 4, 25, 10, "Dere boyunca yürü, nemli yerdeki otları topla.", "🍃,🌿"),
            G("ot_3", "sifaci", "Dağ çiçekleri", "topla", "🌼", "ot", 5, 28, 12, "Yüksek yamaçtaki şifalı çiçekleri topla.", "🌼,🌸,🌺"),
            G("ot_4", "sifaci", "Nadir kökler", "kes", "🪴", "ot", 6, 28, 4, "Kökün yanında bekleyip dikkatle sök, sonra sıradakine geç."),
            G("ot_5", "sifaci", "Büyük şifa seferi", "topla", "🌿", "ot", 12, 32, 16, "Büyük bir sefer: ne kadar çok ot, o kadar çok ilaç!", "🌿,🍃,🌼"),
        ],
        ["toplayici"] = [
            G("meyve_1", "toplayici", "Meyve topla", "topla", "🍎", "yiyecek", 3, 25, 8, "Ormanda dolaş, olgun meyveleri topla.", "🍎,🍐"),
            G("meyve_2", "toplayici", "Mantar ve kök", "topla", "🍄", "yiyecek", 4, 25, 10, "Gölgelik yerlerde mantar ve kök ara.", "🍄,🥔"),
            G("meyve_3", "toplayici", "Fındık ve ceviz", "topla", "🌰", "yiyecek", 5, 28, 12, "Ağaç altlarına dökülen kuruyemişleri topla.", "🌰,🥜"),
            G("meyve_4", "toplayici", "Yaban arısı balı", "kes", "🍯", "yiyecek", 6, 28, 4, "Kovanın yanında sabırla bekleyip balı al."),
            G("meyve_5", "toplayici", "Büyük hasat günü", "topla", "🍇", "yiyecek", 12, 32, 16, "Tüm kabile için büyük bir toplama seferi!", "🍎,🍇,🍐,🍄"),
        ],
        ["avci"] = [
            G("av_1", "avci", "Tavşan avı", "av", "🐇", "yiyecek", 3, 25, 4, "Hızlı tavşanları köşeye sıkıştır.", "🐇"),
            G("av_2", "avci", "Geyik sürüsü", "av", "🦌", "yiyecek", 5, 25, 5, "Geyiklere yaklaşınca kaçarlar: sessiz ve akıllı ol.", "🦌"),
            G("av_3", "avci", "Yaban domuzu", "av", "🐗", "yiyecek", 6, 28, 5, "Domuzlar güçlüdür; sıkıştırıp yakala.", "🐗"),
            G("av_4", "avci", "Kuş sürüsü", "av", "🦆", "yiyecek", 7, 28, 6, "Göl kenarındaki kuşları avla.", "🦆,🐇"),
            G("av_5", "avci", "Büyük av seferi", "av", "🦬", "yiyecek", 14, 32, 7, "Büyük sürüyü izle: bütün kabile için av!", "🦬,🦌,🐗"),
        ],
        ["oduncu"] = [
            G("agac_1", "oduncu", "Çalılık temizliği", "kes", "🌳", "odun", 3, 25, 4, "Genç ağaçların yanında durup baltayı salla."),
            G("agac_2", "oduncu", "Meşe ormanı", "kes", "🌳", "odun", 5, 25, 5, "Kalın meşeleri devir."),
            G("agac_3", "oduncu", "Çam ağaçları", "kes", "🌲", "odun", 6, 28, 5, "Uzun çamları kes; reçine kokusu seni bulur.", "🌲"),
            G("agac_4", "oduncu", "Dağınık kütükler", "topla", "🪵", "odun", 7, 28, 12, "Devrilmiş kütükleri toplayıp yığ.", "🪵"),
            G("agac_5", "oduncu", "Dev ağaç", "kes", "🌲", "odun", 14, 32, 6, "Kabilenin en büyük ağaçları: bol odun!", "🌲,🌳"),
        ],
        ["tasusta"] = [
            G("tas_1", "tasusta", "Çakıl topla", "topla", "🪨", "tas", 3, 25, 10, "Dere yatağındaki iyi taşları topla."),
            G("tas_2", "tasusta", "Küçük kayalar", "kes", "🪨", "tas", 5, 25, 4, "Kayanın yanında durup keskiyi vur."),
            G("tas_3", "tasusta", "Büyük kayalar", "kes", "⛰️", "tas", 6, 28, 5, "Büyük kayaları parçalara ayır.", "⛰️,🪨"),
            G("tas_4", "tasusta", "Taş ocağı", "kes", "🪨", "tas", 8, 28, 6, "Ocaktaki taş damarlarını işle."),
            G("tas_5", "tasusta", "Anıt taşı", "kes", "🗿", "tas", 14, 32, 6, "Kabilenin kutsal taşları: büyük bir iş!", "🗿,⛰️"),
        ],
        ["insaatci"] = [
            G("kereste_1", "insaatci", "Dal topla", "topla", "🪵", "odun", 2, 25, 8, "Çit ve çatı için sağlam dalları topla."),
            G("kereste_2", "insaatci", "Kereste yığını", "topla", "🪵", "odun", 3, 25, 10, "Kesilmiş keresteleri şantiyeye topla."),
            G("kereste_3", "insaatci", "Halat ve bağ", "topla", "🧵", "odun", 4, 28, 10, "Bağlamak için halat ve kamış topla.", "🧵,🌾"),
            G("kereste_4", "insaatci", "Kazık ve direk", "topla", "🪓", "odun", 5, 28, 12, "Direk ve kazıkları taşı.", "🪵,🪓"),
            G("kereste_5", "insaatci", "Büyük şantiye", "topla", "🏗️", "odun", 9, 32, 16, "Büyük inşaat için malzeme seferi!", "🪵,🧵,🪓"),
        ],
        ["izci"] = [
            G("kesif_1", "izci", "Yakın mağaralar", "kesif", "❓", "kesif", 1, 30, 3, "Köye yakın mağaralara ulaş: içinde ne var?"),
            G("kesif_2", "izci", "Vadi keşfi", "kesif", "❓", "kesif", 1.5m, 30, 4, "Vadideki gizli girişleri bul."),
            G("kesif_3", "izci", "Dağ geçidi", "kesif", "❓", "kesif", 2, 32, 5, "Dağ geçidindeki mağaraları keşfet."),
            G("kesif_4", "izci", "Uzak ormanlar", "kesif", "❓", "kesif", 2.5m, 32, 5, "Uzak ormanların derinine in."),
            G("kesif_5", "izci", "Efsanevi mağara", "kesif", "❓", "kesif", 5, 36, 6, "Atalardan kalan efsanevi mağaralar!"),
        ],
        ["elci"] = [
            G("haber_1", "elci", "Yakın köye haber", "ulastir", "📜", "diplomasi", 0.4m, 30, 1, "Haberi karşı bayrağa ulaştır; kurtlara değme!"),
            G("haber_2", "elci", "Komşu vadiye haber", "ulastir", "📜", "diplomasi", 0.5m, 30, 2, "İki kez gidip gel: yol tehlikeli."),
            G("haber_3", "elci", "Pazar yeri haberi", "ulastir", "📜", "diplomasi", 0.7m, 32, 2, "Pazara haber taşı."),
            G("haber_4", "elci", "Uzak boy haberi", "ulastir", "📜", "diplomasi", 0.9m, 32, 3, "Uzak boylara üç haber ulaştır."),
            G("haber_5", "elci", "Büyük elçilik", "ulastir", "📜", "diplomasi", 1.8m, 36, 3, "Önemli bir elçilik: kabilen sana güveniyor!"),
        ],
        ["ciftci"] = [
            G("hasat_1", "ciftci", "Arpa hasadı", "topla", "🌾", "yiyecek", 3, 25, 8, "Tarlada olgunlaşan başakları topla."),
            G("hasat_2", "ciftci", "Sebze bahçesi", "topla", "🥕", "yiyecek", 4, 25, 10, "Bahçedeki sebzeleri topla.", "🥕,🌽"),
            G("hasat_3", "ciftci", "Buğday hasadı", "topla", "🌾", "yiyecek", 5, 28, 12, "Geniş buğday tarlasını biç."),
            G("hasat_4", "ciftci", "Üzüm bağı", "topla", "🍇", "yiyecek", 6, 28, 12, "Bağdaki üzümleri topla.", "🍇"),
            G("hasat_5", "ciftci", "Büyük hasat bayramı", "topla", "🌽", "yiyecek", 12, 32, 16, "Bütün ürünlerin toplandığı bayram!", "🌾,🌽,🥕,🍇"),
        ],
        ["madenci"] = [
            G("maden_1", "madenci", "Cevher kırıntıları", "topla", "⛏️", "tas", 4, 25, 10, "Galeri girişindeki cevherleri topla."),
            G("maden_2", "madenci", "Bakır damarı", "kes", "⛏️", "tas", 6, 25, 4, "Damarın yanında durup kaz."),
            G("maden_3", "madenci", "Kalay damarı", "kes", "⛏️", "tas", 7, 28, 5, "Kalay damarlarını işle."),
            G("maden_4", "madenci", "Derin galeri", "kes", "⛏️", "tas", 9, 28, 6, "Derin galerinin ucuna in."),
            G("maden_5", "madenci", "Zengin cevher yatağı", "kes", "💎", "tas", 16, 32, 6, "Madenin kalbi: çok değerli cevherler!", "💎,⛏️"),
        ],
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
    public static object? Durum(string meslek, int tamamlanan)
    {
        if (Siradaki(meslek, tamamlanan) is not { } s) return null;
        var g = s.Gorev;
        return new
        {
            adim = s.Adim, toplam = s.Toplam, tur = s.Tur, sonraki = s.Adim < s.Toplam ? s.Sonraki?.Ad : "Yeni tur (daha çok ödül)",
            gorev = new { kod = g.Kod, ad = g.Ad, mod = g.Mod, simge = g.Simge, simgeler = g.Simgeler, odulTuru = g.OdulTuru, odul = Math.Round(g.Odul * TurCarpani(s.Tur), 2), sure = g.Sure, hedef = g.Hedef, aciklama = g.Aciklama },
        };
    }
}

/// <summary>Açık anlık görev oturumları ve saatlik hak (bellekte; tek sunucu örneği için yeterli).</summary>
public sealed class AnlikOturumlari
{
    public readonly ConcurrentDictionary<Guid, (Guid Kim, string Kod, DateTimeOffset Basla)> Acik = new();
    public readonly ConcurrentDictionary<Guid, List<DateTimeOffset>> Bitenler = new();
}

public sealed class AnlikGorevKurallari(DunyaDb db, TimeProvider saat, AnlikOturumlari oturumlar)
{
    /// <summary>Saatte en çok bu kadar anlık görev oynanabilir; ödüller küçük olduğu için bu sınır dengeyi korur.</summary>
    public const int SaattaEnCok = 12;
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

    public async Task<(Sonuc, object?)> BitirAsync(Guid kim, Guid jeton, int skor)
    {
        if (!oturumlar.Acik.TryRemove(jeton, out var s) || s.Kim != kim) return (Sonuc.Hatali(400, "Anlık görev oturumu geçersiz ya da süresi dolmuş."), null);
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
        var miktar = Math.Round(g.Odul * AnlikGorevler.TurCarpani(sira.Tur) * skor / 100m * Ustalik.Carpan(Ustalik.Seviye(o.Ustalik)), 2);
        switch (g.OdulTuru)
        {
            case "yiyecek": oda.Yiyecek += miktar; break;
            case "odun": oda.Odun += miktar; break;
            case "tas": oda.Tas += miktar; break;
            case "ot": oda.Ot += miktar; break;
            case "kesif": oda.KesifPuani += miktar; break;
            case "diplomasi": oda.DiplomasiPuani += miktar; break;
        }
        var basari = skor >= AnlikGorevler.BasariSkoru;
        if (basari) o.AnlikAdim++;                                                  // başarılı: sıradaki (farklı) görev açılır; başarısızsa aynı görev tekrarlanır
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        var l = oturumlar.Bitenler.GetOrAdd(kim, _ => []);
        lock (l) l.Add(simdi);
        var yeni = AnlikGorevler.Siradaki(o.Meslek, o.AnlikAdim);
        return (Sonuc.Ok, new { skor, odulTuru = g.OdulTuru, miktar, basari, sonraki = basari ? yeni?.Gorev.Ad : null, turTamam = basari && sira.Adim == sira.Toplam });
    }
}
