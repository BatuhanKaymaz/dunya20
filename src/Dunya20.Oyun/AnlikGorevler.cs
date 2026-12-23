using System.Collections.Concurrent;
using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dunya20.Oyun;

/// <summary>Anlık görev: bekleme süresi yoktur; açılan pencerede karakter elle oynanır (ot toplar, avlanır, ağaç keser…). Ödül küçüktür ve skora göre verilir.</summary>
public record AnlikGorev(string Kod, string Meslek, string Ad, string Mod, string Simge, string OdulTuru, decimal Odul, int Sure, string Aciklama);

public static class AnlikGorevler
{
    public static readonly AnlikGorev[] Hepsi =
    [
        new("ot_topla", "sifaci", "Şifalı ot topla", "topla", "🌿", "ot", 4, 25, "Çayırda dolaş, şifalı otları topla."),
        new("meyve_topla", "toplayici", "Meyve ve kök topla", "topla", "🍎", "yiyecek", 4, 25, "Ormanda dolaş, meyve ve kökleri topla."),
        new("av_pesinde", "avci", "Av peşinde", "av", "🦌", "yiyecek", 5, 25, "Hayvanların peşinden koş: yaklaşınca kaçarlar, yakala!"),
        new("agac_kes", "oduncu", "Ağaç kes", "kes", "🌳", "odun", 5, 25, "Bir ağacın yanında bekleyip baltayı salla; sonra sıradakine geç."),
        new("tas_topla", "tasusta", "Taş yont", "kes", "🪨", "tas", 5, 25, "Kayaların yanında durup taş yont."),
        new("kereste_topla", "insaatci", "Kereste topla", "topla", "🪵", "odun", 3, 25, "Dağınık keresteleri topla."),
        new("kesfe_cik", "izci", "Keşfe çık", "kesif", "❓", "kesif", 1.5m, 30, "Soru işaretli mağaralara ulaş: neyin saklı olduğunu gör."),
        new("haber_ulastir", "elci", "Haber ulaştır", "ulastir", "📜", "diplomasi", 0.6m, 30, "Haberi karşı bayrağa ulaştır; yoldaki kurtlardan kaç."),
        new("hasat_topla", "ciftci", "Hasat topla", "topla", "🌾", "yiyecek", 5, 25, "Tarlada olgunlaşan ürünleri topla."),
        new("maden_kaz", "madenci", "Cevher kaz", "kes", "⛏️", "tas", 6, 25, "Cevher damarlarının yanında durup kaz."),
    ];

    public static AnlikGorev? Bul(string? kod) => Hepsi.FirstOrDefault(g => g.Kod == kod);
    public static IEnumerable<AnlikGorev> Mesleginki(string meslek) => Hepsi.Where(g => g.Meslek == meslek);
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
        await KilitleOda(odaId);
        var oda = await db.Odalar.SingleAsync(x => x.Id == odaId);
        var miktar = Math.Round(g.Odul * skor / 100m * Ustalik.Carpan(Ustalik.Seviye(o.Ustalik)), 2);
        switch (g.OdulTuru)
        {
            case "yiyecek": oda.Yiyecek += miktar; break;
            case "odun": oda.Odun += miktar; break;
            case "tas": oda.Tas += miktar; break;
            case "ot": oda.Ot += miktar; break;
            case "kesif": oda.KesifPuani += miktar; break;
            case "diplomasi": oda.DiplomasiPuani += miktar; break;
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        var l = oturumlar.Bitenler.GetOrAdd(kim, _ => []);
        lock (l) l.Add(simdi);
        return (Sonuc.Ok, new { skor, odulTuru = g.OdulTuru, miktar });
    }
}
