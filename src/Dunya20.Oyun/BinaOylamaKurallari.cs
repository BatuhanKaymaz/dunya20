using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dunya20.Oyun;

/// <summary>Bina oylaması: şef ya da inşaatçı açar, halk oy verir, süre dolunca (ya da şef kapatınca) kazanan emir olur.</summary>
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
        var v = await db.BinaOylamalari.SingleOrDefaultAsync(x => x.OdaId == odaId && x.Acik && x.Kapanis <= simdi);
        if (v is not null) await KapatIcAsync(v);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    async Task KapatIcAsync(BinaOylamasi v)
    {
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

    async Task<(Sonuc? hata, Oyuncu? oyuncu, Oda? oda)> Uye(Guid kim)
    {
        var o = await db.Oyuncular.SingleAsync(x => x.Id == kim);
        if (o.OdaId is not { } odaId) return (Sonuc.Hatali(404, "Bir odada değilsin."), null, null);
        if (o.Durum == "ata") return (Sonuc.Hatali(403, "Ata ruhları bu yıl oy veremez."), null, null);
        await KilitleOda(odaId);
        return (null, o, await db.Odalar.SingleAsync(x => x.Id == odaId));
    }

    public async Task<Sonuc> AcAsync(Guid kim)
    {
        var odaId = await db.Oyuncular.Where(x => x.Id == kim).Select(x => x.OdaId).SingleAsync();
        if (odaId is not null) await SuresiDolanlariKapatAsync(odaId.Value);
        await using var tx = await db.Database.BeginTransactionAsync();
        var (hata, o, oda) = await Uye(kim);
        if (hata is not null) return hata;
        if (oda!.SefId != kim && o!.Meslek != "insaatci") return Sonuc.Hatali(403, "Oylamayı şef ya da inşaatçı açabilir.");
        if (await db.BinaOylamalari.AnyAsync(x => x.OdaId == oda.Id && x.Acik)) return Sonuc.Hatali(409, "Zaten açık bir bina oylaması var.");
        if (oda.YukseltHedefi is not null) return Sonuc.Hatali(409, "Önce inşaatçılar mevcut emri tamamlamalı.");
        var seviye = await db.Binalar.Where(b => b.OdaId == oda.Id).ToDictionaryAsync(b => b.Tur, b => b.Seviye);
        var secenek = GorevTanimlari.BinaTurleri.Where(t => seviye.GetValueOrDefault(t) < KoyKurallari.MaxSeviye).ToList();
        if (secenek.Count == 0) return Sonuc.Hatali(409, "Yükseltilecek bina kalmadı.");
        var simdi = saat.GetUtcNow();
        db.BinaOylamalari.Add(new BinaOylamasi { OdaId = oda.Id, Acilis = simdi, Kapanis = simdi + Sure, Secenekler = secenek });
        db.Kronikler.Add(new Kronik { OdaId = oda.Id, Metin = "Bina oylaması açıldı: hangi bina kurulsun ya da yükseltilsin?", Zaman = simdi });
        if (oda.SefId == kim)                                                        // şefin görevi yoktur: oylama açmak danışma kurulu sayılır
        {
            oda.DiplomasiPuani += KoyKurallari.DanismaPuani;
            db.Kronikler.Add(new Kronik { OdaId = oda.Id, Metin = $"Şef danışma kurulunu topladı (+{KoyKurallari.DanismaPuani} diplomasi).", Zaman = simdi });
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Sonuc.Ok;
    }

    public async Task<Sonuc> OyAsync(Guid kim, string? tur)
    {
        var odaId = await db.Oyuncular.Where(x => x.Id == kim).Select(x => x.OdaId).SingleAsync();
        if (odaId is not null) await SuresiDolanlariKapatAsync(odaId.Value);
        await using var tx = await db.Database.BeginTransactionAsync();
        var (hata, _, oda) = await Uye(kim);
        if (hata is not null) return hata;
        var v = await db.BinaOylamalari.SingleOrDefaultAsync(x => x.OdaId == oda!.Id && x.Acik);
        if (v is null) return Sonuc.Hatali(409, "Açık bir bina oylaması yok.");
        if (tur is null || !v.Secenekler.Contains(tur)) return Sonuc.Hatali(400, "Bu bina oylamada yok.");
        if (await db.BinaOylari.AnyAsync(x => x.OylamaId == v.Id && x.OyuncuId == kim)) return Sonuc.Hatali(409, "Bu oylamada zaten oy verdin.");
        db.BinaOylari.Add(new BinaOyu { OylamaId = v.Id, OyuncuId = kim, Tur = tur });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Sonuc.Ok;
    }

    public async Task<Sonuc> KapatAsync(Guid kim)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var (hata, _, oda) = await Uye(kim);
        if (hata is not null) return hata;
        if (oda!.SefId != kim) return Sonuc.Hatali(403, "Oylamayı yalnızca şef erken kapatabilir.");
        var v = await db.BinaOylamalari.SingleOrDefaultAsync(x => x.OdaId == oda.Id && x.Acik);
        if (v is null) return Sonuc.Hatali(409, "Açık bir bina oylaması yok.");
        await KapatIcAsync(v);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Sonuc.Ok;
    }

    /// <summary>Köy ekranı için: açık (ya da son) oylama. Oy sayıları, oy verenlere ve kapanmış oylamada herkese görünür.</summary>
    public async Task<object?> DurumAsync(int odaId, Guid kim)
    {
        var v = await db.BinaOylamalari.AsNoTracking().Where(x => x.OdaId == odaId).OrderByDescending(x => x.Id).FirstOrDefaultAsync();
        if (v is null) return null;
        var oylar = await db.BinaOylari.AsNoTracking().Where(x => x.OylamaId == v.Id).ToListAsync();
        var benim = oylar.FirstOrDefault(x => x.OyuncuId == kim)?.Tur;
        var goster = !v.Acik || benim is not null;
        var seviye = await db.Binalar.AsNoTracking().Where(b => b.OdaId == odaId).ToDictionaryAsync(b => b.Tur, b => b.Seviye);
        return new
        {
            id = v.Id, acik = v.Acik, kapanis = v.Kapanis, sonuc = v.Sonuc, benimOyum = benim,
            secenekler = v.Secenekler.Select(t => new { tur = t, ad = KoyKurallari.BinaAdi(t), seviye = seviye.GetValueOrDefault(t), oy = goster ? (int?)oylar.Count(x => x.Tur == t) : null }),
        };
    }
}
