using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dunya20.Oyun;

/// <summary>Halk oylamaları (bina ve keşif): bina için şef ya da inşaatçı, keşif için şef ya da taş ustası açar, halk oy verir, süre dolunca (ya da şef kapatınca) kazanan emir olur.</summary>
public sealed class BinaOylamaKurallari(DunyaDb db, TimeProvider saat)
{
    public static readonly TimeSpan Sure = TimeSpan.FromHours(24);

    Task KilitleOda(int id) => db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Odalar" WHERE "Id" = {id} FOR UPDATE""");

    /// <summary>Süresi dolmuş oylamayı kapatır. Sunucu saatine bakar; zamanlayıcı gerekmez.</summary>
    public async Task SuresiDolanlariKapatAsync(int odaId)
    {
        var simdi = saat.GetUtcNow();
        var dolan = await db.BinaOylamalari.Where(x => x.OdaId == odaId && x.Acik && x.Kapanis <= simdi).AnyAsync();
        if (!dolan) return;
        await using var tx = await db.Database.BeginTransactionAsync();
        await KilitleOda(odaId);
        foreach (var v in await db.BinaOylamalari.Where(x => x.OdaId == odaId && x.Acik && x.Kapanis <= simdi).ToListAsync()) await KapatIcAsync(v);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    async Task KapatIcAsync(BinaOylamasi v)
    {
        if (v.Tip == "kesif") { await KesifKapatAsync(v); return; }
        var oy = await db.BinaOylari.Where(x => x.OylamaId == v.Id).ToListAsync();
        var seviye = await db.Binalar.Where(b => b.OdaId == v.OdaId).ToDictionaryAsync(b => b.Tur, b => b.Seviye);
        // en çok oy; eşitlikte seviyesi düşük bina; sonra katalog sırası
        var kazanan = oy.GroupBy(x => x.Tur).Select(g => new { Tur = g.Key, Oy = g.Count() })
            .OrderByDescending(x => x.Oy).ThenBy(x => seviye.GetValueOrDefault(x.Tur)).ThenBy(x => Array.IndexOf(GorevTanimlari.BinaTurleri, x.Tur)).FirstOrDefault();
        v.Acik = false; v.Sonuc = kazanan?.Tur;
        var oda = await db.Odalar.SingleAsync(x => x.Id == v.OdaId);
        if (kazanan is null) db.Kronikler.Add(new Kronik { OdaId = v.OdaId, Metin = "Bina oylamasında oy çıkmadı; emir verilmedi.", Zaman = saat.GetUtcNow() });
        else
        {
            oda.YukseltHedefi = kazanan.Tur;
            db.Kronikler.Add(new Kronik { OdaId = v.OdaId, Metin = $"Halk oyladı: {KoyKurallari.BinaAdi(kazanan.Tur)} ({kazanan.Oy} oy). İnşaatçılara görev düştü.", Zaman = saat.GetUtcNow() });
        }
    }

    /// <summary>Keşif oylaması: en çok oy alan keşif, puan yetiyorsa yapılır (eşitlikte ucuz olan).</summary>
    async Task KesifKapatAsync(BinaOylamasi v)
    {
        var oy = await db.BinaOylari.Where(x => x.OylamaId == v.Id).ToListAsync();
        var kazanan = oy.GroupBy(x => x.Tur).Select(g => new { Tur = g.Key, Oy = g.Count() })
            .OrderByDescending(x => x.Oy).ThenBy(x => Kesifler.Bul(x.Tur)?.Bedel ?? 999).ThenBy(x => Array.IndexOf(Kesifler.Hepsi.Select(k => k.Kod).ToArray(), x.Tur)).FirstOrDefault();
        v.Acik = false; v.Sonuc = kazanan?.Tur;
        var oda = await db.Odalar.SingleAsync(x => x.Id == v.OdaId);
        var zaman = saat.GetUtcNow();
        if (kazanan is null) { db.Kronikler.Add(new Kronik { OdaId = v.OdaId, Metin = "Keşif oylamasında oy çıkmadı.", Zaman = zaman }); return; }
        var k = Kesifler.Bul(kazanan.Tur)!;
        if (oda.KesifPuani < k.Bedel || oda.Kesifler.Contains(k.Kod) || (k.OnKosul is { } on && !oda.Kesifler.Contains(on)))
        { db.Kronikler.Add(new Kronik { OdaId = v.OdaId, Metin = $"Halk {k.Ad} keşfini seçti ama koşullar yetmedi; keşif yapılmadı.", Zaman = zaman }); return; }
        oda.KesifPuani -= k.Bedel; oda.Kesifler = [.. oda.Kesifler, k.Kod]; oda.GelisimPuani += 15; oda.YilGelisimEylemi++;
        db.Kronikler.Add(new Kronik { OdaId = v.OdaId, Metin = $"Halk oyladı, keşif yapıldı: {k.Ad} ({kazanan.Oy} oy).", Zaman = zaman });
    }

    async Task<(Sonuc? hata, Oyuncu? oyuncu, Oda? oda)> Uye(Guid kim)
    {
        var o = await db.Oyuncular.SingleAsync(x => x.Id == kim);
        if (o.OdaId is not { } odaId) return (Sonuc.Hatali(404, "Bir odada değilsin."), null, null);
        if (o.Durum == "ata") return (Sonuc.Hatali(403, "Ata ruhları bu yıl oy veremez."), null, null);
        await KilitleOda(odaId);
        return (null, o, await db.Odalar.SingleAsync(x => x.Id == odaId));
    }

    public async Task<Sonuc> AcAsync(Guid kim, string tip = "bina")
    {
        var odaId = await db.Oyuncular.Where(x => x.Id == kim).Select(x => x.OdaId).SingleAsync();
        if (odaId is not null) await SuresiDolanlariKapatAsync(odaId.Value);
        await using var tx = await db.Database.BeginTransactionAsync();
        var (hata, o, oda) = await Uye(kim);
        if (hata is not null) return hata;
        var acan = tip == "kesif" ? "tasusta" : "insaatci";
        if (oda!.SefId != kim && o!.Meslek != acan) return Sonuc.Hatali(403, tip == "kesif" ? "Oylamayı şef ya da taş ustası açabilir." : "Oylamayı şef ya da inşaatçı açabilir.");
        if (await db.BinaOylamalari.AnyAsync(x => x.OdaId == oda.Id && x.Acik && x.Tip == tip)) return Sonuc.Hatali(409, $"Zaten açık bir {(tip == "kesif" ? "keşif" : "bina")} oylaması var.");
        var simdi = saat.GetUtcNow();
        List<string> secenek;
        if (tip == "kesif")
        {
            secenek = [.. Kesifler.Hepsi.Where(k => !oda.Kesifler.Contains(k.Kod) && (k.OnKosul is null || oda.Kesifler.Contains(k.OnKosul)) && oda.KesifPuani >= k.Bedel).Select(k => k.Kod)];
            if (secenek.Count == 0) return Sonuc.Hatali(409, "Şu an keşfedilebilecek bir şey yok (keşif puanı ya da ön koşul eksik).");
        }
        else
        {
        if (oda.YukseltHedefi is not null) return Sonuc.Hatali(409, "Önce inşaatçılar mevcut emri tamamlamalı.");
        var seviye = await db.Binalar.Where(b => b.OdaId == oda.Id).ToDictionaryAsync(b => b.Tur, b => b.Seviye);
        secenek = GorevTanimlari.BinaTurleri.Where(t => seviye.GetValueOrDefault(t) < KoyKurallari.MaxSeviye).ToList();
        if (secenek.Count == 0) return Sonuc.Hatali(409, "Yükseltilecek bina kalmadı.");
        }
        db.BinaOylamalari.Add(new BinaOylamasi { OdaId = oda.Id, Acilis = simdi, Kapanis = simdi + Sure, Secenekler = secenek, Tip = tip });
        await Bildirimler.OdayaAsync(db, oda.Id, "oylama", tip == "kesif" ? "Yeni keşif oylaması açıldı: oyunu kullan!" : "Yeni bina oylaması açıldı: oyunu kullan!", simdi, haric: kim);
        db.Kronikler.Add(new Kronik { OdaId = oda.Id, Metin = tip == "kesif" ? "Keşif oylaması açıldı: hangi keşif yapılsın?" : "Bina oylaması açıldı: hangi bina kurulsun ya da yükseltilsin?", Zaman = simdi });
        if (oda.SefId == kim)                                                        // şefin görevi yoktur: oylama açmak danışma kurulu sayılır
        {
            oda.DiplomasiPuani += KoyKurallari.DanismaPuani;
            db.Kronikler.Add(new Kronik { OdaId = oda.Id, Metin = $"Şef danışma kurulunu topladı (+{KoyKurallari.DanismaPuani} diplomasi).", Zaman = simdi });
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Sonuc.Ok;
    }

    public async Task<Sonuc> OyAsync(Guid kim, string? tur, string tip = "bina")
    {
        var odaId = await db.Oyuncular.Where(x => x.Id == kim).Select(x => x.OdaId).SingleAsync();
        if (odaId is not null) await SuresiDolanlariKapatAsync(odaId.Value);
        await using var tx = await db.Database.BeginTransactionAsync();
        var (hata, _, oda) = await Uye(kim);
        if (hata is not null) return hata;
        var v = await db.BinaOylamalari.SingleOrDefaultAsync(x => x.OdaId == oda!.Id && x.Acik && x.Tip == tip);
        if (v is null) return Sonuc.Hatali(409, $"Açık bir {(tip == "kesif" ? "keşif" : "bina")} oylaması yok.");
        if (tur is null || !v.Secenekler.Contains(tur)) return Sonuc.Hatali(400, "Bu seçenek oylamada yok.");
        if (await db.BinaOylari.AnyAsync(x => x.OylamaId == v.Id && x.OyuncuId == kim)) return Sonuc.Hatali(409, "Bu oylamada zaten oy verdin.");
        db.BinaOylari.Add(new BinaOyu { OylamaId = v.Id, OyuncuId = kim, Tur = tur });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Sonuc.Ok;
    }

    /// <summary>Şef, anketi beklemeden bir binanın inşaatını/yükseltmesini doğrudan onaylar; açık bina anketi varsa iptal edilir.</summary>
    public async Task<Sonuc> DogrudanAsync(Guid kim, string? tur)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var (hata, _, oda) = await Uye(kim);
        if (hata is not null) return hata;
        if (oda!.SefId != kim) return Sonuc.Hatali(403, "Binayı oylamasız yalnızca şef onaylayabilir.");
        if (tur is null || !GorevTanimlari.BinaTurleri.Contains(tur)) return Sonuc.Hatali(400, "Geçersiz bina.");
        if (oda.YukseltHedefi is not null) return Sonuc.Hatali(409, "Önce inşaatçılar mevcut emri tamamlamalı.");
        var seviye = await db.Binalar.Where(b => b.OdaId == oda.Id && b.Tur == tur).Select(b => b.Seviye).FirstOrDefaultAsync();
        if (seviye >= KoyKurallari.MaxSeviye) return Sonuc.Hatali(409, "Bu bina en üst seviyede.");
        var acik = await db.BinaOylamalari.SingleOrDefaultAsync(x => x.OdaId == oda.Id && x.Acik && x.Tip == "bina");
        if (acik is not null) { acik.Acik = false; acik.Sonuc = tur; }
        oda.YukseltHedefi = tur;
        var simdi = saat.GetUtcNow();
        db.Kronikler.Add(new Kronik { OdaId = oda.Id, Metin = $"Şef emretti: {KoyKurallari.BinaAdi(tur)} (oylamasız). İnşaatçılara görev düştü.", Zaman = simdi });
        await Bildirimler.OdayaAsync(db, oda.Id, "oylama", $"Şef emretti: {KoyKurallari.BinaAdi(tur)} inşa edilsin.", simdi, haric: kim);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Sonuc.Ok;
    }

    public async Task<Sonuc> KapatAsync(Guid kim, string tip = "bina")
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var (hata, _, oda) = await Uye(kim);
        if (hata is not null) return hata;
        if (oda!.SefId != kim) return Sonuc.Hatali(403, "Oylamayı yalnızca şef erken kapatabilir.");
        var v = await db.BinaOylamalari.SingleOrDefaultAsync(x => x.OdaId == oda.Id && x.Acik && x.Tip == tip);
        if (v is null) return Sonuc.Hatali(409, $"Açık bir {(tip == "kesif" ? "keşif" : "bina")} oylaması yok.");
        await KapatIcAsync(v);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Sonuc.Ok;
    }

    /// <summary>Köy ekranı için: açık (ya da son) oylama. Oy sayıları, oy verenlere ve kapanmış oylamada herkese görünür.</summary>
    public async Task<object?> DurumAsync(int odaId, Guid kim, string tip = "bina")
    {
        var v = await db.BinaOylamalari.AsNoTracking().Where(x => x.OdaId == odaId && x.Tip == tip).OrderByDescending(x => x.Id).FirstOrDefaultAsync();
        if (v is null) return null;
        var oylar = await db.BinaOylari.AsNoTracking().Where(x => x.OylamaId == v.Id).ToListAsync();
        var benim = oylar.FirstOrDefault(x => x.OyuncuId == kim)?.Tur;
        var goster = !v.Acik || benim is not null;
        var seviye = await db.Binalar.AsNoTracking().Where(b => b.OdaId == odaId).ToDictionaryAsync(b => b.Tur, b => b.Seviye);
        return new
        {
            id = v.Id, acik = v.Acik, kapanis = v.Kapanis, sonuc = v.Sonuc, benimOyum = benim,
            secenekler = v.Secenekler.Select(t => new { tur = t, ad = tip == "kesif" ? Kesifler.Bul(t)?.Ad ?? t : KoyKurallari.BinaAdi(t), seviye = tip == "kesif" ? Kesifler.Bul(t)?.Bedel ?? 0 : seviye.GetValueOrDefault(t), oy = goster ? (int?)oylar.Count(x => x.Tur == t) : null }),
        };
    }
}
