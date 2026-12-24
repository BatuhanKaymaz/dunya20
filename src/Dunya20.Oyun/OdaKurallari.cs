using System.Security.Cryptography;
using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dunya20.Oyun;

public record Sonuc(int Kod, string? Hata = null, Guid? Hedef = null, int? OdaId = null)
{
    public bool Tamam => Kod == 200;
    public static Sonuc Ok { get; } = new(200);
    public static Sonuc Hatali(int kod, string hata) => new(kod, hata);
}

/// <summary>Oda ve şef kuralları. Her işlem tek transaction'da, ilgili satırlar kilitlenerek yapılır.</summary>
public sealed class OdaKurallari(DunyaDb db)
{
    public const int Sinir = 100;
    /// <summary>Üye kendi mesleğini bu kadar çağda bir değiştirebilir (şef istediği zaman değiştirebilir).</summary>
    public const int KendiMeslekAraligi = 3;

    /// <summary>Kayıtta seçilen meslek (tercih) geçerli ve bu çağda açıksa odaya o meslekle girilir; değilse çırak.</summary>
    static string BaslangicMesleki(Oyuncu o, string cag) => o.Tercih is { } t && t != Meslekler.Sef && Meslekler.Gecerli(t) && Meslekler.Acik(t, cag) ? t : Meslekler.Cirak;
    public static readonly TimeSpan MeslekBekleme = TimeSpan.FromMinutes(5);   // şefin aynı oyuncuya art arda meslek vermesi (yanlış tıklama) için kısa bekleme
    const string Harf = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    static string YeniKod() => new(Enumerable.Range(0, 8).Select(_ => Harf[RandomNumberGenerator.GetInt32(Harf.Length)]).ToArray());
    static string KodDuzelt(string? k) => (k ?? "").Trim().ToUpperInvariant();

    Task KilitleOyuncu(Guid id) => db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Oyuncular" WHERE "Id" = {id} FOR UPDATE""");
    Task KilitleOda(int id) => db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Odalar" WHERE "Id" = {id} FOR UPDATE""");
    Task<string> Ad(Guid id) => db.Users.Where(u => u.Id == id).Select(u => u.UserName!).SingleAsync();
    void Yaz(int odaId, string metin) => db.Kronikler.Add(new Kronik { OdaId = odaId, Metin = metin });

    public async Task<Sonuc> KurAsync(Guid kim, string? ad)
    {
        ad = (ad ?? "").Trim();
        if (ad.Length is < 3 or > 40) return Sonuc.Hatali(400, "Oda adı 3 ile 40 karakter arasında olmalı.");
        await using var tx = await db.Database.BeginTransactionAsync();
        await KilitleOyuncu(kim);
        var o = await db.Oyuncular.SingleAsync(x => x.Id == kim);
        if (o.OdaId is not null) return Sonuc.Hatali(409, "Zaten bir odadasın.");
        var oda = new Oda { Ad = ad, SefId = kim, DavetKodu = YeniKod(), Yiyecek = 25, Odun = 10, KesifPuani = 10, Barinak = 1 };
        for (var deneme = 0; deneme < 5 && await db.Odalar.AnyAsync(x => x.DavetKodu == oda.DavetKodu); deneme++) oda.DavetKodu = YeniKod();
        db.Odalar.Add(oda);
        await db.SaveChangesAsync();
        o.OdaId = oda.Id; o.OdayaKatilma = DateTimeOffset.UtcNow; o.Meslek = Meslekler.Sef; o.SonOdaId = null;
        Yaz(oda.Id, $"{await Ad(kim)} kabileyi kurdu.");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Sonuc.Ok;
    }

    public async Task<Sonuc> KatilAsync(Guid kim, string? kod)
    {
        var oda = await db.Odalar.AsNoTracking().SingleOrDefaultAsync(x => x.DavetKodu == KodDuzelt(kod));
        if (oda is null) return Sonuc.Hatali(404, "Davet kodu geçersiz.");
        await using var tx = await db.Database.BeginTransactionAsync();
        await KilitleOyuncu(kim);
        var o = await db.Oyuncular.SingleAsync(x => x.Id == kim);
        if (o.OdaId is not null) return Sonuc.Hatali(409, "Zaten bir odadasın.");
        await KilitleOda(oda.Id);
        if (!await db.Odalar.AnyAsync(x => x.Id == oda.Id && x.DavetKodu == oda.DavetKodu)) return Sonuc.Hatali(404, "Davet kodu geçersiz.");
        if (await db.Oyuncular.CountAsync(x => x.OdaId == oda.Id) >= Sinir) return Sonuc.Hatali(409, "Oda dolu.");
        o.OdaId = oda.Id; o.OdayaKatilma = DateTimeOffset.UtcNow; o.Meslek = BaslangicMesleki(o, oda.Cag); o.MeslekCagi = o.Meslek == Meslekler.Cirak ? null : Meslekler.CagSirasi(oda.Cag); o.Susturuldu = false; o.Ustalik = 0; o.SonOdaId = null;
        // her yeni kişi kendi payını getirir: kişi başı 25 yiyecek, 10 odun, 1 barınak
        await db.Database.ExecuteSqlAsync($"""UPDATE "Odalar" SET "Yiyecek" = "Yiyecek" + 25, "Odun" = "Odun" + 10, "Barinak" = "Barinak" + 1 WHERE "Id" = {oda.Id}""");
        Yaz(oda.Id, $"{await Ad(kim)} kabileye katıldı.");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Sonuc.Ok;
    }

    public async Task<Sonuc> AyrilAsync(Guid kim)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await KilitleOyuncu(kim);
        var o = await db.Oyuncular.SingleAsync(x => x.Id == kim);
        if (o.OdaId is not { } odaId) return Sonuc.Hatali(404, "Bir odada değilsin.");
        await KilitleOda(odaId);
        var oda = await db.Odalar.SingleAsync(x => x.Id == odaId);
        if (oda.SefId == kim)                                                                    // şef ayrılırsa oda silinmez, şefsiz kalır; üyeler seçim açar, eski şef dönerse (oda hâlâ şefsizse) yine şef olur
        {
            Yaz(odaId, $"{await Ad(kim)} şef olarak kabileden ayrıldı: kabile şefsiz kaldı. Bir üye şef seçimi açabilir.");
            await Bildirimler.OdayaAsync(db, odaId, "sef", "Şef ayrıldı: kabile şefsiz kaldı. Kabile panelinden şef seçimi açabilirsin.", DateTimeOffset.UtcNow, haric: kim);
        }
        else Yaz(odaId, $"{await Ad(kim)} kabileden ayrıldı.");                                // üye ayrılınca yalnızca kendi mesleğindeki kişi sayısı azalır
        await db.Gorevler.Where(g => g.OyuncuId == kim && !g.Toplandi).ExecuteDeleteAsync();      // açık görev eski odaya ödül yazamasın
        o.SonOdaId = odaId; o.OdaId = null; o.Meslek = Meslekler.Cirak; o.Susturuldu = false; o.Ustalik = 0;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Sonuc.Ok;
    }

    /// <summary>Odadan ayrılan oyuncunun ana ekranda göreceği "eski oda" (oda hâlâ varsa).</summary>
    public async Task<object?> EskiOdaAsync(Guid kim)
    {
        var o = await db.Oyuncular.AsNoTracking().SingleAsync(x => x.Id == kim);
        if (o.OdaId is not null || o.SonOdaId is not { } id) return null;
        var oda = await db.Odalar.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (oda is null) return null;
        var halk = await db.Oyuncular.CountAsync(x => x.OdaId == id);
        return new { ad = oda.Ad, sef = oda.SefId == kim, halk, dolu = halk >= Sinir };
    }

    /// <summary>Eski odaya döner: odanın şefiyse yeniden şef olur, değilse çırak olarak katılır (kaynak payı yeniden eklenmez).</summary>
    public async Task<Sonuc> GeriDonAsync(Guid kim)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await KilitleOyuncu(kim);
        var o = await db.Oyuncular.SingleAsync(x => x.Id == kim);
        if (o.OdaId is not null) return Sonuc.Hatali(409, "Zaten bir odadasın.");
        if (o.SonOdaId is not { } id) return Sonuc.Hatali(404, "Dönülecek bir eski oda yok.");
        await KilitleOda(id);
        var oda = await db.Odalar.SingleOrDefaultAsync(x => x.Id == id);
        if (oda is null) { o.SonOdaId = null; await db.SaveChangesAsync(); await tx.CommitAsync(); return Sonuc.Hatali(404, "Eski oda artık yok."); }
        var sef = oda.SefId == kim;
        if (!sef && await db.Oyuncular.CountAsync(x => x.OdaId == id) >= Sinir) return Sonuc.Hatali(409, "Oda dolu.");
        o.OdaId = id; o.OdayaKatilma = DateTimeOffset.UtcNow; o.Meslek = sef ? Meslekler.Sef : BaslangicMesleki(o, oda.Cag); o.MeslekCagi = o.Meslek is Meslekler.Cirak or Meslekler.Sef ? null : Meslekler.CagSirasi(oda.Cag); o.Susturuldu = false; o.Ustalik = 0; o.SonOdaId = null;
        Yaz(id, $"{await Ad(kim)} kabileye geri döndü.");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Sonuc.Ok;
    }

    public async Task<object?> DurumAsync(Guid kim)
    {
        var odaId = await db.Oyuncular.Where(x => x.Id == kim).Select(x => x.OdaId).SingleAsync();
        if (odaId is null) return null;
        var oda = await db.Odalar.AsNoTracking().SingleAsync(x => x.Id == odaId);
        var uyeler = await db.Oyuncular.Where(x => x.OdaId == odaId)
            .Join(db.Users, o => o.Id, u => u.Id, (o, u) => new { o.Id, Ad = u.UserName!, o.Meslek, o.Tercih, o.Susturuldu, o.Durum, o.OdayaKatilma })
            .OrderBy(x => x.OdayaKatilma).ToListAsync();
        var kronik = await db.Kronikler.Where(k => k.OdaId == odaId).OrderByDescending(k => k.Id).Take(20)
            .Select(k => new { k.Metin, k.Zaman }).ToListAsync();
        var sef = oda.SefId == kim;
        return new
        {
            id = oda.Id, ad = oda.Ad, sef = uyeler.FirstOrDefault(u => u.Id == oda.SefId)?.Ad, sefsiz = !uyeler.Any(u => u.Id == oda.SefId), benSef = sef,
            davetKodu = sef ? oda.DavetKodu : null, sinir = Sinir,
            uyeler = uyeler.Select(u => new { ad = u.Ad, meslek = KoyKurallari.Gorunen(u.Meslek, u.Id == kim), tercih = u.Tercih == Meslekler.Casus ? null : u.Tercih, susturuldu = u.Susturuldu, durum = u.Durum, sef = u.Id == oda.SefId }),
            kronik,
        };
    }

    // ---------- şef işlemleri: yalnızca kendi odasında ----------
    async Task<(Sonuc? hata, Oda? oda)> SefDogrula(Guid kim)
    {
        var odaId = await db.Oyuncular.Where(x => x.Id == kim).Select(x => x.OdaId).SingleAsync();
        if (odaId is null) return (Sonuc.Hatali(403, "Bu işlem için odanın şefi olmalısın."), null);
        await KilitleOda(odaId.Value);
        var oda = await db.Odalar.SingleAsync(x => x.Id == odaId);
        return oda.SefId == kim ? (null, oda) : (Sonuc.Hatali(403, "Bu işlem için odanın şefi olmalısın."), null);
    }

    async Task<(Sonuc? hata, Oyuncu? hedef, string ad)> Hedef(Oda oda, string? adi)
    {
        var ad = (adi ?? "").Trim().TrimStart('@').ToLowerInvariant();
        var h = await db.Oyuncular.Join(db.Users, o => o.Id, u => u.Id, (o, u) => new { o, u.UserName })
            .Where(x => x.o.OdaId == oda.Id && x.UserName == ad).Select(x => x.o).SingleOrDefaultAsync();
        return h is null ? (Sonuc.Hatali(404, "Oyuncu bu odada yok."), null, ad) : (null, h, ad);
    }

    async Task<Sonuc> SefIslemi(Guid kim, string? hedefAd, Func<Oda, Oyuncu?, string, Task<Sonuc>> yap, bool hedefGerekli = true)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var (hata, oda) = await SefDogrula(kim);
        if (hata is not null) return hata;
        Oyuncu? hedef = null; var ad = "";
        if (hedefGerekli) { var (h, o, a) = await Hedef(oda!, hedefAd); if (h is not null) return h; hedef = o; ad = a; }
        var s = await yap(oda!, hedef, ad);
        if (!s.Tamam) return s;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return s;
    }

    public Task<Sonuc> MeslekVerAsync(Guid kim, string? hedefAd, string? meslek) => SefIslemi(kim, hedefAd, (oda, h, ad) =>
    {
        if (meslek is null || !Meslekler.Gecerli(meslek)) return Task.FromResult(Sonuc.Hatali(400, "Geçersiz meslek."));
        if (h!.Id == oda.SefId) return Task.FromResult(Sonuc.Hatali(409, "Şef üretim mesleği edinemez: şef ve elçiler diplomasiyle ilgilenir."));
        if (!Meslekler.Acik(meslek, oda.Cag)) return Task.FromResult(Sonuc.Hatali(409, "Bu meslek bu çağda henüz açılmadı."));
        if (h!.MeslekDegisimi is { } son && DateTimeOffset.UtcNow - son < MeslekBekleme)
            return Task.FromResult(Sonuc.Hatali(409, "Bu oyuncunun mesleği az önce değiştirildi; birkaç dakika sonra yeniden deneyebilirsin."));
        h.Meslek = meslek; h.MeslekDegisimi = DateTimeOffset.UtcNow; h.MeslekCagi = Meslekler.CagSirasi(oda.Cag); h.Ustalik = 0; h.AnlikAdim = 0;
        Yaz(oda.Id, $"{ad} artık {meslek}.");
        return Task.FromResult(Sonuc.Ok);
    });

    /// <summary>Üye kendi mesleğini seçer/değiştirir: mesleği yoksa (çırak) istediği zaman; mesleği varsa 3 çağda bir. Şef meslek edinemez.</summary>
    public async Task<Sonuc> MesleginiSecAsync(Guid kim, string? meslek)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await KilitleOyuncu(kim);
        var o = await db.Oyuncular.SingleAsync(x => x.Id == kim);
        if (o.OdaId is not { } odaId) return Sonuc.Hatali(404, "Bir odada değilsin.");
        await KilitleOda(odaId);
        var oda = await db.Odalar.SingleAsync(x => x.Id == odaId);
        if (oda.SefId == kim) return Sonuc.Hatali(409, "Şef üretim mesleği edinemez.");
        if (meslek is null || meslek is Meslekler.Cirak or Meslekler.Sef || !Meslekler.Gecerli(meslek)) return Sonuc.Hatali(400, "Geçersiz meslek.");
        if (!Meslekler.Acik(meslek, oda.Cag)) return Sonuc.Hatali(409, "Bu meslek bu çağda henüz açılmadı.");
        if (o.Meslek == meslek) return Sonuc.Hatali(409, "Zaten bu mesleksin.");
        var sira = Meslekler.CagSirasi(oda.Cag);
        if (o.Meslek != Meslekler.Cirak && o.MeslekCagi is { } son && sira - son < KendiMeslekAraligi)
            return Sonuc.Hatali(409, $"Mesleğini kendin {KendiMeslekAraligi - (sira - son)} çağ sonra değiştirebilirsin; ya da şefinden iste.");
        o.Meslek = meslek; o.MeslekDegisimi = DateTimeOffset.UtcNow; o.MeslekCagi = sira; o.Ustalik = 0; o.AnlikAdim = 0;
        Yaz(odaId, $"{await Ad(kim)} mesleğini değiştirdi: {meslek}.");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Sonuc.Ok;
    }

    /// <summary>Meslek evrimi: çağ ilerleyince mesleğin yerini sonraki çağın mesleği alabilir. 3 çağ bekleme yoktur; ustalık puanı korunur, görev zinciri yeniden başlar.</summary>
    public async Task<Sonuc> MeslekEvrimiAsync(Guid kim, string? meslek)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await KilitleOyuncu(kim);
        var o = await db.Oyuncular.SingleAsync(x => x.Id == kim);
        if (o.OdaId is not { } odaId) return Sonuc.Hatali(404, "Bir odada değilsin.");
        await KilitleOda(odaId);
        var oda = await db.Odalar.SingleAsync(x => x.Id == odaId);
        if (oda.SefId == kim) return Sonuc.Hatali(409, "Şef üretim mesleği edinemez.");
        if (meslek is null || !Meslekler.EvrimSecenekleri(o.Meslek, oda.Cag).Any(x => x.Kod == meslek)) return Sonuc.Hatali(409, "Mesleğin bu mesleğe evrimleşemez ya da bu çağda henüz açılmadı.");
        var eski = o.Meslek;
        o.Meslek = meslek; o.MeslekDegisimi = DateTimeOffset.UtcNow; o.MeslekCagi = Meslekler.CagSirasi(oda.Cag); o.AnlikAdim = 0;      // ustalık puanı korunur
        Yaz(odaId, $"{await Ad(kim)} mesleğini evrimleştirdi: {eski} → {meslek}.");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Sonuc.Ok;
    }

    /// <summary>Şef, casusların ele geçirdiği belgeleri harcar: köy planı (barınak), keşif notları, yol haritası (gelişim) ya da savaş planı (ordu).</summary>
    public Task<Sonuc> BelgeKullanAsync(Guid kim, string? tur) => SefIslemi(kim, null, (oda, _, _) =>
    {
        var (bedel, ad) = tur switch { "barinak" => (2, "köy planı: barınak +3"), "kesif" => (1, "keşif notları: +15 keşif puanı"), "gelisim" => (3, "gizli yol haritası: +30 gelişim puanı"), "ordu" => (2, "savaş planı: +15 ordu gücü"), _ => (0, "") };
        if (bedel == 0) return Task.FromResult(Sonuc.Hatali(400, "Geçersiz seçim."));
        if (oda.Belge < bedel) return Task.FromResult(Sonuc.Hatali(409, $"Belge yetmiyor ({bedel} belge gerekir)."));
        oda.Belge -= bedel;
        switch (tur) { case "barinak": oda.Barinak += 3; break; case "kesif": oda.KesifPuani += 15; break; case "gelisim": oda.GelisimPuani += 30; break; case "ordu": oda.OrduGucu += 15; break; }
        Yaz(oda.Id, $"Şef ele geçirilen belgeleri değerlendirdi: {ad}.");
        return Task.FromResult(Sonuc.Ok);
    }, hedefGerekli: false);

    public Task<Sonuc> DavetYenileAsync(Guid kim) => SefIslemi(kim, null, async (oda, _, _) =>
    {
        do oda.DavetKodu = YeniKod(); while (await db.Odalar.AnyAsync(x => x.DavetKodu == oda.DavetKodu));
        return Sonuc.Ok;
    }, hedefGerekli: false);

    public Task<Sonuc> SusturAsync(Guid kim, string? hedefAd, bool sustur) => SefIslemi(kim, hedefAd, (oda, h, ad) =>
    {
        if (h!.Id == oda.SefId) return Task.FromResult(Sonuc.Hatali(409, "Şefi susturamazsın."));
        h.Susturuldu = sustur;
        Yaz(oda.Id, sustur ? $"{ad} susturuldu." : $"{ad} yeniden konuşabilir.");
        return Task.FromResult(new Sonuc(200, null, h.Id, oda.Id));
    });

    public Task<Sonuc> CikarAsync(Guid kim, string? hedefAd) => SefIslemi(kim, hedefAd, (oda, h, ad) =>
    {
        if (h!.Id == oda.SefId) return Task.FromResult(Sonuc.Hatali(409, "Şef kendini çıkaramaz; şefliği devret."));
        h.OdaId = null; h.Meslek = Meslekler.Cirak; h.Susturuldu = false; h.Ustalik = 0;
        db.Gorevler.RemoveRange(db.Gorevler.Where(g => g.OyuncuId == h.Id && !g.Toplandi));      // atılanın açık görevi silinir
        Yaz(oda.Id, $"{ad} kabileden çıkarıldı.");
        return Task.FromResult(new Sonuc(200, null, h.Id, oda.Id));
    });

    public Task<Sonuc> DevretAsync(Guid kim, string? hedefAd) => SefIslemi(kim, hedefAd, async (oda, h, ad) =>
    {
        if (h!.Id == oda.SefId) return Sonuc.Hatali(409, "Zaten şefsin.");
        var eski = await db.Oyuncular.SingleAsync(x => x.Id == oda.SefId);
        eski.Meslek = Meslekler.Cirak; eski.MeslekDegisimi = null; eski.Ustalik = 0;          // eski şef çırak olur, yeni mesleğini şef seçer
        oda.SefId = h.Id; h.Susturuldu = false; h.Meslek = Meslekler.Sef; h.MeslekDegisimi = null; h.Ustalik = 0;
        Yaz(oda.Id, $"Şeflik {ad} adlı oyuncuya devredildi.");
        return Sonuc.Ok;
    });
}
