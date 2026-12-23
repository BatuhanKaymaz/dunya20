using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dunya20.Oyun;

public record MesajGorunumu(long Id, string Ad, string? Metin, DateTimeOffset Zaman, string Kanal = "oda");

/// <summary>Sohbet kuralları: üyelik, susturma, uzunluk ve hız sınırı veritabanından denetlenir.</summary>
public sealed class SohbetKurallari(DunyaDb db)
{
    public const int Uzunluk = 500, SinirAdet = 3;
    public static readonly TimeSpan Pencere = TimeSpan.FromSeconds(10);

    public async Task<(Sonuc sonuc, int odaId, MesajGorunumu? mesaj)> GonderAsync(Guid kim, string? metin, string? kanal = null)
    {
        metin = KufurFiltresi.Temizle((metin ?? "").Trim());
        kanal = string.IsNullOrEmpty(kanal) ? "oda" : kanal;
        if (kanal is not ("oda" or "atalar" or "genel")) return (Sonuc.Hatali(400, "Geçersiz sohbet kanalı."), 0, null);
        if (metin.Length is 0 or > Uzunluk) return (Sonuc.Hatali(400, "Mesaj 1 ile 500 karakter arasında olmalı."), 0, null);
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Oyuncular" WHERE "Id" = {kim} FOR UPDATE""");
        var o = await db.Oyuncular.SingleAsync(x => x.Id == kim);
        if (o.OdaId is not { } odaId) return (Sonuc.Hatali(403, "Bir odada değilsin."), 0, null);
        if (o.Susturuldu) return (Sonuc.Hatali(403, "Bu odada susturuldun."), 0, null);
        if (kanal == "atalar" && o.Durum != "ata") return (Sonuc.Hatali(403, "Atalar kanalına yalnızca ata ruhları yazabilir."), 0, null);
        var esik = DateTimeOffset.UtcNow - Pencere;
        if (await db.Mesajlar.CountAsync(m => m.OyuncuId == kim && m.Zaman > esik) >= SinirAdet)
            return (Sonuc.Hatali(429, "Çok hızlı yazıyorsun."), 0, null);
        var mesaj = new Mesaj { OdaId = odaId, OyuncuId = kim, Metin = metin, Kanal = kanal };
        db.Mesajlar.Add(mesaj);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        var ad = await db.Users.Where(u => u.Id == kim).Select(u => u.UserName!).SingleAsync();
        return (Sonuc.Ok, odaId, new MesajGorunumu(mesaj.Id, ad, mesaj.Metin, mesaj.Zaman, mesaj.Kanal));
    }

    public async Task<List<MesajGorunumu>?> SonMesajlarAsync(Guid kim)
    {
        var odaId = await db.Oyuncular.Where(x => x.Id == kim).Select(x => x.OdaId).SingleAsync();
        if (odaId is null) return null;
        var engelli = await db.OyuncuEngelleri.Where(e => e.Engelleyen == kim).Select(e => e.Engellenen).ToListAsync();                  // engellediklerimin mesajları gizlenir
        var liste = await db.Mesajlar.Where(m => m.OdaId == odaId && m.Kanal != "genel" && !engelli.Contains(m.OyuncuId)).OrderByDescending(m => m.Id).Take(50)
            .Join(db.Users, m => m.OyuncuId, u => u.Id, (m, u) => new MesajGorunumu(m.Id, u.UserName!, m.Silindi ? null : m.Metin, m.Zaman, m.Kanal)).ToListAsync();
        liste.Reverse();
        return liste;
    }

    /// <summary>Genel sohbet: bir odada olan herkesin okuyup yazabildiği, odalar arası herkese açık kanal. Son 50 mesaj (engellediklerim gizli).</summary>
    public async Task<List<MesajGorunumu>?> SonGenelMesajlarAsync(Guid kim)
    {
        var odaId = await db.Oyuncular.Where(x => x.Id == kim).Select(x => x.OdaId).SingleAsync();
        if (odaId is null) return null;
        var engelli = await db.OyuncuEngelleri.Where(e => e.Engelleyen == kim).Select(e => e.Engellenen).ToListAsync();
        var liste = await db.Mesajlar.Where(m => m.Kanal == "genel" && !engelli.Contains(m.OyuncuId)).OrderByDescending(m => m.Id).Take(50)
            .Join(db.Users, m => m.OyuncuId, u => u.Id, (m, u) => new MesajGorunumu(m.Id, u.UserName!, m.Silindi ? null : m.Metin, m.Zaman, m.Kanal)).ToListAsync();
        liste.Reverse();
        return liste;
    }

    public async Task<Sonuc> SilAsync(Guid kim, long id)
    {
        var m = await db.Mesajlar.SingleOrDefaultAsync(x => x.Id == id);
        var sef = m is not null && await db.Odalar.AnyAsync(o => o.Id == m.OdaId && o.SefId == kim);
        if (!sef) return Sonuc.Hatali(403, "Bu işlem için odanın şefi olmalısın.");
        m!.Silindi = true;
        await db.SaveChangesAsync();
        return Sonuc.Ok;
    }
}
