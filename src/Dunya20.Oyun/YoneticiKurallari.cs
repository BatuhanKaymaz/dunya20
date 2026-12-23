using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dunya20.Oyun;

/// <summary>Şikâyet, engelleme ve duyuru. Yönetici denetimi (yetki) uç noktada yapılır; burada yalnızca kurallar vardır.</summary>
public sealed class YoneticiKurallari(DunyaDb db, TimeProvider saat)
{
    public const int NedenEn = 300, DuyuruEn = 300, AcikSikayetSiniri = 10;

    Task<Guid?> Bul(string? ad) => db.Users.Where(u => u.NormalizedUserName == (ad ?? "").Trim().TrimStart('@').ToUpperInvariant()).Select(u => (Guid?)u.Id).FirstOrDefaultAsync();

    // ---------- şikâyet ----------
    public async Task<Sonuc> SikayetEtAsync(Guid kim, string? hedefAd, string? neden, long? mesajId)
    {
        neden = (neden ?? "").Trim();
        if (neden.Length < 3 || neden.Length > NedenEn) return Sonuc.Hatali(400, $"Şikâyet nedeni 3 ile {NedenEn} karakter arasında olmalı.");
        if (await Bul(hedefAd) is not { } hedef) return Sonuc.Hatali(404, "Böyle bir oyuncu yok.");
        if (hedef == kim) return Sonuc.Hatali(400, "Kendini şikâyet edemezsin.");
        if (await db.Sikayetler.AnyAsync(x => x.Kimden == kim && x.Hedef == hedef && x.Acik)) return Sonuc.Hatali(409, "Bu oyuncu için zaten açık bir şikâyetin var.");
        if (await db.Sikayetler.CountAsync(x => x.Kimden == kim && x.Acik) >= AcikSikayetSiniri) return Sonuc.Hatali(429, "Çok fazla açık şikâyetin var; yöneticilerin incelemesini bekle.");
        if (mesajId is { } m && !await db.Mesajlar.AnyAsync(x => x.Id == m && x.OyuncuId == hedef)) return Sonuc.Hatali(400, "Mesaj bu oyuncuya ait değil.");
        db.Sikayetler.Add(new Sikayet { Kimden = kim, Hedef = hedef, Neden = neden, MesajId = mesajId, Zaman = saat.GetUtcNow() });
        try { await db.SaveChangesAsync(); } catch (DbUpdateException) { return Sonuc.Hatali(409, "Bu oyuncu için zaten açık bir şikâyetin var."); }
        return Sonuc.Ok;
    }

    public async Task<object> SikayetleriAsync() =>
        await db.Sikayetler.AsNoTracking().Where(x => x.Acik).OrderBy(x => x.Id).Take(200)
            .Select(x => new
            {
                id = x.Id, kimden = db.Users.Where(u => u.Id == x.Kimden).Select(u => u.UserName).FirstOrDefault(), hedef = db.Users.Where(u => u.Id == x.Hedef).Select(u => u.UserName).FirstOrDefault(),
                neden = x.Neden, zaman = x.Zaman, mesaj = x.MesajId == null ? null : db.Mesajlar.Where(m => m.Id == x.MesajId).Select(m => m.Metin).FirstOrDefault(),
                hedefEngelli = db.Users.Where(u => u.Id == x.Hedef).Select(u => u.Engelli).FirstOrDefault(),
                hedefSikayetSayisi = db.Sikayetler.Count(y => y.Hedef == x.Hedef),
            }).ToListAsync();

    public async Task<Sonuc> SikayetKapatAsync(int id, string? karar)
    {
        var s = await db.Sikayetler.SingleOrDefaultAsync(x => x.Id == id && x.Acik);
        if (s is null) return Sonuc.Hatali(404, "Açık şikâyet bulunamadı.");
        karar = (karar ?? "").Trim(); if (karar.Length > 200) return Sonuc.Hatali(400, "Karar en çok 200 karakter olabilir.");
        s.Acik = false; s.Karar = karar == "" ? null : karar;
        Bildirimler.Ekle(db, s.Kimden, "yonetici", "Şikâyetin incelendi" + (karar == "" ? "." : ": " + karar) + " Teşekkürler.", saat.GetUtcNow());   // şikâyetçiye sonuç bildirilir
        await db.SaveChangesAsync();
        return Sonuc.Ok;
    }

    // ---------- engelleme ----------
    /// <summary>Hesabı engeller (saat 0 = süresiz) ve oyuncuyu odasından çıkarır; şefse şeflik sıradaki üyeye geçer, yalnızsa oda kapanır.</summary>
    public async Task<Sonuc> EngelleAsync(string? hedefAd, string? sebep, int saatSayisi, IReadOnlySet<string> yoneticiler)
    {
        if (saatSayisi is < 0 or > 24 * 365) return Sonuc.Hatali(400, "Süre 0 (süresiz) ile 8760 saat arasında olmalı.");
        sebep = (sebep ?? "").Trim(); if (sebep.Length > 200) return Sonuc.Hatali(400, "Sebep en çok 200 karakter olabilir.");
        if (await Bul(hedefAd) is not { } id) return Sonuc.Hatali(404, "Böyle bir oyuncu yok.");
        var k = await db.Users.SingleAsync(u => u.Id == id);
        if (yoneticiler.Contains(k.UserName!)) return Sonuc.Hatali(400, "Yöneticiler engellenemez.");
        await using var tx = await db.Database.BeginTransactionAsync();
        await OdadanCikar(id);
        k.Engelli = true; k.EngelSebebi = sebep == "" ? "Kurallara aykırı davranış" : sebep;
        k.EngelBitis = saatSayisi == 0 ? null : saat.GetUtcNow().AddHours(saatSayisi);
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return Sonuc.Ok;
    }

    public async Task<Sonuc> EngelKaldirAsync(string? hedefAd)
    {
        if (await Bul(hedefAd) is not { } id) return Sonuc.Hatali(404, "Böyle bir oyuncu yok.");
        var k = await db.Users.SingleAsync(u => u.Id == id);
        k.Engelli = false; k.EngelBitis = null; k.EngelSebebi = null;
        await db.SaveChangesAsync();
        return Sonuc.Ok;
    }

    public bool AktifEngel(Kullanici k) => k.Engelli && (k.EngelBitis is null || k.EngelBitis > saat.GetUtcNow());

    public async Task<object> EngellileriAsync() =>
        await db.Users.AsNoTracking().Where(u => u.Engelli).OrderBy(u => u.UserName).Select(u => new { ad = u.UserName, sebep = u.EngelSebebi, bitis = u.EngelBitis }).ToListAsync();

    async Task OdadanCikar(Guid kim)
    {
        var o = await db.Oyuncular.SingleOrDefaultAsync(x => x.Id == kim);
        if (o?.OdaId is not { } odaId) return;
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Odalar" WHERE "Id" = {odaId} FOR UPDATE""");
        var oda = await db.Odalar.SingleAsync(x => x.Id == odaId);
        var ad = await db.Users.Where(u => u.Id == kim).Select(u => u.UserName!).SingleAsync();
        if (oda.SefId == kim)
        {
            var yeni = await db.Oyuncular.Where(x => x.OdaId == odaId && x.Id != kim).OrderBy(x => x.OdayaKatilma).FirstOrDefaultAsync();
            if (yeni is null) { db.Kronikler.RemoveRange(db.Kronikler.Where(x => x.OdaId == odaId)); db.Odalar.Remove(oda); }
            else
            {
                oda.SefId = yeni.Id; yeni.Meslek = Meslekler.Sef; yeni.MeslekDegisimi = null; yeni.Ustalik = 0; yeni.Susturuldu = false;
                db.Kronikler.Add(new Kronik { OdaId = odaId, Metin = $"{ad} engellendi; şeflik {await db.Users.Where(u => u.Id == yeni.Id).Select(u => u.UserName!).SingleAsync()} adlı oyuncuya geçti.", Zaman = saat.GetUtcNow() });
            }
        }
        else db.Kronikler.Add(new Kronik { OdaId = odaId, Metin = $"{ad} kabileden ayrıldı.", Zaman = saat.GetUtcNow() });
        db.Gorevler.RemoveRange(db.Gorevler.Where(g => g.OyuncuId == kim && !g.Toplandi));
        o.OdaId = null; o.Meslek = Meslekler.Cirak; o.Susturuldu = false; o.Ustalik = 0;
    }

    // ---------- hesap silme (KVKK: kişisel verilerin silinmesi) ----------
    /// <summary>Oyuncunun kişisel verilerini siler: odadan çıkarır (şefse devreder), mesajlarını, görevlerini, oylarını, şikâyetlerini siler, adını kronikten arındırır. Kimlik kaydını uç nokta siler.</summary>
    public async Task<Sonuc> HesapSilAsync(Guid kim)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var ad = await db.Users.Where(u => u.Id == kim).Select(u => u.UserName).SingleOrDefaultAsync();
        if (ad is null) return Sonuc.Hatali(404, "Hesap bulunamadı.");
        var odaId = await db.Oyuncular.Where(x => x.Id == kim).Select(x => x.OdaId).SingleOrDefaultAsync();
        await OdadanCikar(kim);
        await db.SaveChangesAsync();                                                     // ayrılma kaydı yazıldı; aşağıda ad temizlenecek
        if (odaId is { } oda)
        {
            var desen = "(^|[^a-z0-9_.])" + ad.Replace(".", "\\.") + "([^a-z0-9_.]|$)";
            await db.Database.ExecuteSqlAsync($"""UPDATE "Kronikler" SET "Metin" = regexp_replace("Metin", {desen}, '\1silinmiş-hesap\2', 'g') WHERE "OdaId" = {oda}""");
        }
        await db.Mesajlar.Where(m => m.OyuncuId == kim).ExecuteDeleteAsync();
        await db.Gorevler.Where(g => g.OyuncuId == kim).ExecuteDeleteAsync();
        await db.BinaOylari.Where(o => o.OyuncuId == kim).ExecuteDeleteAsync();
        await db.Sikayetler.Where(s => s.Kimden == kim || s.Hedef == kim).ExecuteDeleteAsync();
        await db.Bildirimler.Where(b => b.OyuncuId == kim).ExecuteDeleteAsync();
        await db.OyuncuEngelleri.Where(e => e.Engelleyen == kim || e.Engellenen == kim).ExecuteDeleteAsync();
        await db.Rozetler.Where(r => r.OyuncuId == kim).ExecuteDeleteAsync();
        await db.SecimOylari.Where(o => o.OyuncuId == kim).ExecuteDeleteAsync();
        await db.SecimAdaylari.Where(a => a.OyuncuId == kim).ExecuteDeleteAsync();
        await db.Oyuncular.Where(o => o.Id == kim).ExecuteDeleteAsync();
        await tx.CommitAsync();
        db.ChangeTracker.Clear();                                                        // silinen satırlar takipte kalmasın (kimlik kaydı silinirken çakışır)
        return Sonuc.Ok;
    }

    // ---------- duyuru ----------
    public async Task<string?> DuyuruAsync() => await db.Duyurular.AsNoTracking().Where(x => x.Id == 1).Select(x => x.Metin).FirstOrDefaultAsync();

    public async Task<Sonuc> DuyuruKoyAsync(string? metin)
    {
        metin = (metin ?? "").Trim();
        if (metin.Length > DuyuruEn) return Sonuc.Hatali(400, $"Duyuru en çok {DuyuruEn} karakter olabilir.");
        var d = await db.Duyurular.SingleOrDefaultAsync(x => x.Id == 1);
        if (d is null) db.Duyurular.Add(d = new Duyuru { Id = 1 });
        d.Metin = metin == "" ? null : metin; d.Zaman = saat.GetUtcNow();
        await db.SaveChangesAsync();
        return Sonuc.Ok;
    }
}
