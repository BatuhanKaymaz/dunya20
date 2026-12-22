using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dunya20.Oyun;

/// <summary>Kabile puanı ve sıralaması: çağ, gelişim, nüfus, ordu, hazine ve bina seviyeleri birlikte sayılır.</summary>
public static class Siralama
{
    public const int SezonYili = 10;

    public static int Puan(string cag, int gelisim, int yasayan, decimal ordu, decimal hazine, int binaSeviyeToplam) =>
        Meslekler.CagSirasi(cag) * 1000 + gelisim + 10 * yasayan + (int)ordu + (int)(hazine / 10) + 5 * binaSeviyeToplam;

    /// <summary>Bütün kabilelerin puanı (oda id → puan).</summary>
    public static async Task<Dictionary<int, int>> PuanlarAsync(DunyaDb db)
    {
        var odalar = await db.Odalar.AsNoTracking().Select(o => new { o.Id, o.Cag, o.GelisimPuani, o.OrduGucu, o.Hazine }).ToListAsync();
        var halk = await db.Oyuncular.AsNoTracking().Where(p => p.OdaId != null && p.Durum != "ata").GroupBy(p => p.OdaId!.Value).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
        var bina = await db.Binalar.AsNoTracking().GroupBy(b => b.OdaId).Select(g => new { g.Key, T = g.Sum(x => x.Seviye) }).ToDictionaryAsync(x => x.Key, x => x.T);
        return odalar.ToDictionary(o => o.Id, o => Puan(o.Cag, o.GelisimPuani, halk.GetValueOrDefault(o.Id), o.OrduGucu, o.Hazine, bina.GetValueOrDefault(o.Id)));
    }

    public static string RozetTuru(int sira) => sira == 1 ? "altin" : sira <= 3 ? "gumus" : sira <= 10 ? "bronz" : "katilim";
}
