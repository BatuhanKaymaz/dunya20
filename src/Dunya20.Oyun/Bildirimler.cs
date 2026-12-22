using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dunya20.Oyun;

/// <summary>Oyun içi bildirimler: bir oyuncuya, bir kabilenin üyelerine ya da şefine kısa haber bırakır. Çağıran SaveChanges yapar.</summary>
public static class Bildirimler
{
    public const int KisiBasiEnCok = 100;

    public static void Ekle(DunyaDb db, Guid oyuncu, string tur, string metin, DateTimeOffset zaman) =>
        db.Bildirimler.Add(new Bildirim { OyuncuId = oyuncu, Tur = tur, Metin = metin.Length > 200 ? metin[..200] : metin, Zaman = zaman });

    public static async Task OdayaAsync(DunyaDb db, int odaId, string tur, string metin, DateTimeOffset zaman, Guid? haric = null)
    {
        foreach (var id in await db.Oyuncular.Where(x => x.OdaId == odaId && x.Id != haric).Select(x => x.Id).ToListAsync()) Ekle(db, id, tur, metin, zaman);
    }

    /// <summary>Okunmuş eski bildirimleri temizler (her oyuncu için en yeni 100 kalır; 30 günden eskiler gider).</summary>
    public static async Task TemizleAsync(DunyaDb db, Guid oyuncu, DateTimeOffset simdi)
    {
        var esik = simdi.AddDays(-30);
        await db.Bildirimler.Where(b => b.OyuncuId == oyuncu && b.Okundu && b.Zaman < esik).ExecuteDeleteAsync();
        var eski = await db.Bildirimler.Where(b => b.OyuncuId == oyuncu).OrderByDescending(b => b.Id).Skip(KisiBasiEnCok).Select(b => b.Id).ToListAsync();
        if (eski.Count > 0) await db.Bildirimler.Where(b => eski.Contains(b.Id)).ExecuteDeleteAsync();
    }
}
