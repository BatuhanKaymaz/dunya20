using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dunya20.Oyun;

/// <summary>Yardım isteği: bir oyuncu kabileden ot/yiyecek/odun/taş ya da görev süresi için yardım ister; uygun meslekler süresiz bir pencereyle yardım eder.</summary>
public sealed class Istek
{
    public int Id { get; init; }
    public int OdaId { get; init; }
    public Guid Isteyen { get; init; }
    public string IsteyenAd { get; init; } = "";
    /// <summary>ot, yiyecek, odun, tas ya da sure (görev süresini kısaltma).</summary>
    public string Tur { get; init; } = "";
    public decimal Miktar { get; init; }
    public decimal Karsilanan { get; set; }
    public DateTimeOffset Zaman { get; init; }
    public long? GorevId { get; init; }
    public bool Acik { get; set; } = true;
}

/// <summary>Açık istekler bellekte tutulur (kısa ömürlüdür; sunucu yeniden başlarsa kaybolur).</summary>
public sealed class IstekDeposu
{
    public static readonly TimeSpan Omur = TimeSpan.FromMinutes(30);
    public const int OdaBasinaEnCok = 12, SureYardimSayisi = 5;
    public static readonly string[] Turler = ["ot", "yiyecek", "odun", "tas"];
    static readonly Dictionary<string, string[]> TurMeslekleri = new() { ["ot"] = ["sifaci", "toplayici"], ["yiyecek"] = ["avci", "toplayici", "ciftci"], ["odun"] = ["oduncu", "insaatci"], ["tas"] = ["tasusta", "madenci"] };

    /// <summary>İlgili meslekler ve (mesleği olmayan) çıraklar yardım edebilir; süre yardımına şef dışında herkes yardım eder.</summary>
    public static bool YardimEdebilir(string meslek, string tur) => meslek != Meslekler.Sef && (tur == "sure" || meslek == Meslekler.Cirak || (TurMeslekleri.TryGetValue(tur, out var m) && m.Contains(meslek)));
    public static string Etiket(string tur) => tur switch { "ot" => "şifalı ot", "yiyecek" => "yiyecek", "odun" => "odun", "tas" => "taş", _ => "yardım" };
    public static string Simge(string tur) => tur switch { "ot" => "🌿", "yiyecek" => "🍎", "odun" => "🪵", "tas" => "🪨", _ => "🤝" };

    readonly object kilit = new(); readonly List<Istek> liste = []; int sayac;

    void Temizle(DateTimeOffset simdi) => liste.RemoveAll(x => !x.Acik || simdi - x.Zaman > Omur);

    public Istek? Ekle(int odaId, Guid kim, string ad, string tur, decimal miktar, long? gorevId, DateTimeOffset simdi, out string? hata)
    {
        lock (kilit)
        {
            Temizle(simdi);
            if (liste.Count(x => x.OdaId == odaId) >= OdaBasinaEnCok) { hata = "Kabilede çok fazla açık istek var; biraz bekle."; return null; }
            if (liste.Any(x => x.Isteyen == kim && x.Tur == tur)) { hata = "Bu isteğin zaten açık."; return null; }
            var i = new Istek { Id = ++sayac, OdaId = odaId, Isteyen = kim, IsteyenAd = ad, Tur = tur, Miktar = miktar, Zaman = simdi, GorevId = gorevId };
            liste.Add(i); hata = null; return i;
        }
    }

    public List<Istek> Acik(int odaId, DateTimeOffset simdi) { lock (kilit) { Temizle(simdi); return liste.Where(x => x.OdaId == odaId).OrderBy(x => x.Id).ToList(); } }
    public Istek? Bul(int id, DateTimeOffset simdi) { lock (kilit) { Temizle(simdi); return liste.FirstOrDefault(x => x.Id == id); } }

    /// <summary>Yardımı kaydeder; istek karşılandıysa kapatır ve true döner.</summary>
    public bool Katki(Istek i, decimal miktar) { lock (kilit) { i.Karsilanan += miktar; if (i.Karsilanan >= i.Miktar) { i.Acik = false; return true; } return false; } }
}

public sealed class YardimKurallari(DunyaDb db, IstekDeposu depo, TimeProvider saat)
{
    async Task<(Oyuncu? o, string ad, Sonuc? hata)> Isteyen(Guid kim)
    {
        var o = await db.Oyuncular.AsNoTracking().SingleAsync(x => x.Id == kim);
        if (o.OdaId is null) return (null, "", Sonuc.Hatali(404, "Bir odada değilsin."));
        if (o.Durum is "ata" or "hasta") return (null, "", Sonuc.Hatali(403, "Şu an yardım isteyemezsin."));
        return (o, await db.Users.Where(u => u.Id == kim).Select(u => u.UserName!).SingleAsync(), null);
    }

    /// <summary>Malzeme isteği: uygun mesleklerdeki üyelere bildirim gider; canlı gönderim için hedef kişiler ve metin döner.</summary>
    public async Task<(Sonuc, IReadOnlyList<Guid>?, string?)> IsteAsync(Guid kim, string? tur, decimal? miktar)
    {
        var (o, ad, hata) = await Isteyen(kim); if (hata is not null) return (hata, null, null);
        if (tur is null || !IstekDeposu.Turler.Contains(tur)) return (Sonuc.Hatali(400, "Geçersiz istek (ot, yiyecek, odun, taş)."), null, null);
        var simdi = saat.GetUtcNow(); var m = Math.Clamp(miktar ?? 10, 5, 30);
        var i = depo.Ekle(o!.OdaId!.Value, kim, ad, tur, m, null, simdi, out var h);
        if (i is null) return (Sonuc.Hatali(409, h!), null, null);
        var adaylar = await db.Oyuncular.Where(x => x.OdaId == o.OdaId && x.Id != kim && x.Durum != "ata" && x.Durum != "hasta").Select(x => new { x.Id, x.Meslek }).ToListAsync();
        var hedefler = adaylar.Where(x => IstekDeposu.YardimEdebilir(x.Meslek, tur)).Select(x => x.Id).ToList();
        var metin = $"🙋 @{ad} {IstekDeposu.Etiket(tur)} istiyor ({m:0}). Görevler → Yardımlaşma'dan yardım et!";
        foreach (var id in hedefler) Bildirimler.Ekle(db, id, "yardim", metin, simdi);
        await db.SaveChangesAsync();
        return (Sonuc.Ok, hedefler, metin);
    }

    /// <summary>Açık süreli görevin için kabileden yardım ister: her yardım görev süresini %10 kısaltır (en çok yarıya kadar).</summary>
    public async Task<(Sonuc, IReadOnlyList<Guid>?, string?)> SureIsteAsync(Guid kim)
    {
        var (o, ad, hata) = await Isteyen(kim); if (hata is not null) return (hata, null, null);
        var simdi = saat.GetUtcNow();
        var gorev = await db.Gorevler.AsNoTracking().Where(g => g.OyuncuId == kim && !g.Toplandi && g.Bitis > simdi).OrderByDescending(g => g.Id).FirstOrDefaultAsync();
        if (gorev is null) return (Sonuc.Hatali(409, "Yardım istemek için devam eden bir süreli görevin olmalı."), null, null);
        var i = depo.Ekle(o!.OdaId!.Value, kim, ad, "sure", IstekDeposu.SureYardimSayisi, gorev.Id, simdi, out var h);
        if (i is null) return (Sonuc.Hatali(409, h!), null, null);
        var hedefler = await db.Oyuncular.Where(x => x.OdaId == o.OdaId && x.Id != kim && x.Durum != "ata" && x.Durum != "hasta" && x.Meslek != Meslekler.Sef).Select(x => x.Id).ToListAsync();
        var metin = $"⏳ @{ad} görevi için yardım istiyor. Görevler → Yardımlaşma'dan yardım et, süresi kısalsın!";
        foreach (var id in hedefler) Bildirimler.Ekle(db, id, "yardim", metin, simdi);
        await db.SaveChangesAsync();
        return (Sonuc.Ok, hedefler, metin);
    }

    public object Liste(int odaId, Guid kim, string meslek)
        => depo.Acik(odaId, saat.GetUtcNow()).Select(i => new { id = i.Id, isteyen = i.IsteyenAd, tur = i.Tur, miktar = i.Miktar, karsilanan = Math.Round(i.Karsilanan, 1), benim = i.Isteyen == kim, yardimEdebilir = i.Isteyen != kim && IstekDeposu.YardimEdebilir(meslek, i.Tur) }).ToList();
}
