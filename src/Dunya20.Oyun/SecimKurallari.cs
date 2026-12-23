using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dunya20.Oyun;

/// <summary>Şef güvensizlik önergesi ve seçimi: önerge geçerse seçim açılır, kazanan şef olur. Her 3 yılda bir dönem seçimi de yapılır.</summary>
public sealed class SecimKurallari(DunyaDb db, TimeProvider saat)
{
    public static readonly TimeSpan Sure = TimeSpan.FromHours(24), GuvenBekleme = TimeSpan.FromDays(7);
    public const int EnAzUye = 3, EnCokAday = 8;

    Task KilitleOda(int id) => db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Odalar" WHERE "Id" = {id} FOR UPDATE""");
    void Yaz(int odaId, string metin) => db.Kronikler.Add(new Kronik { OdaId = odaId, Metin = metin, Zaman = saat.GetUtcNow() });

    async Task<string> Ad(Guid id) => await db.Users.Where(u => u.Id == id).Select(u => u.UserName!).SingleAsync();

    /// <summary>Dönem seçimini açar (yıl kapanışında çağrılır); çağıran SaveChanges yapar.</summary>
    public static void DonemSecimiAc(DunyaDb db, Oda oda, DateTimeOffset simdi)
    {
        db.Secimler.Add(new Secim { OdaId = oda.Id, Tip = "secim", Acilis = simdi, Kapanis = simdi + Sure });
        db.Kronikler.Add(new Kronik { OdaId = oda.Id, Metin = "Dönem seçimi açıldı: şef adaylığı için aday ol, oyunu kullan.", Zaman = simdi });
    }

    // ---------- süre dolunca kapanış (tembel) ----------
    public async Task SuresiDolanlariKapatAsync(int odaId)
    {
        var simdi = saat.GetUtcNow();
        if (!await db.Secimler.AnyAsync(x => x.OdaId == odaId && x.Acik && x.Kapanis <= simdi)) return;
        await using var tx = await db.Database.BeginTransactionAsync();
        await KilitleOda(odaId);
        var s = await db.Secimler.SingleOrDefaultAsync(x => x.OdaId == odaId && x.Acik && x.Kapanis <= simdi);
        if (s is not null) await KapatAsync(s);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    async Task KapatAsync(Secim s)
    {
        var oda = await db.Odalar.SingleAsync(x => x.Id == s.OdaId);
        var simdi = saat.GetUtcNow();
        var oylar = await db.SecimOylari.Where(x => x.SecimId == s.Id).ToListAsync();
        var uygun = await db.Oyuncular.CountAsync(x => x.OdaId == s.OdaId && x.Durum != "ata");
        s.Acik = false;
        if (s.Tip == "guven")
        {
            var evet = oylar.Count(x => x.Secilen == "evet"); var hayir = oylar.Count(x => x.Secilen == "hayir");
            if (oylar.Count * 2 < uygun) { s.Sonuc = "katilim yetersiz"; Yaz(s.OdaId, $"Güvensizlik önergesi: katılım yetersiz ({oylar.Count}/{uygun}); şef değişmedi."); return; }
            if (evet <= hayir) { s.Sonuc = "reddedildi"; Yaz(s.OdaId, $"Güvensizlik önergesi reddedildi ({evet} evet, {hayir} hayır); şef değişmedi."); return; }
            s.Sonuc = "kabul";
            db.Secimler.Add(new Secim { OdaId = s.OdaId, Tip = "secim", Acilis = simdi, Kapanis = simdi + Sure });
            Yaz(s.OdaId, $"Güvensizlik önergesi kabul edildi ({evet} evet, {hayir} hayır): şef seçimi açıldı. Aday ol ve oyunu kullan!");
            await Bildirimler.OdayaAsync(db, s.OdaId, "sef", "Şef seçimi açıldı: aday olabilir ve oy verebilirsin.", simdi);
            return;
        }
        // şef seçimi: mevcut şef kendiliğinden adaydır; kazanan en çok oyu alan, eşitlikte mevcut şef
        var sefVar = await db.Oyuncular.AnyAsync(x => x.Id == oda.SefId && x.OdaId == oda.Id);   // şef ayrıldıysa kabile şefsizdir: eski şef aday sayılmaz
        var adayListe = await db.SecimAdaylari.Where(x => x.SecimId == s.Id).Select(x => x.OyuncuId).ToListAsync();
        if (sefVar) adayListe.Add(oda.SefId);
        var adaylar = await db.Oyuncular.Where(x => x.OdaId == oda.Id && adayListe.Contains(x.Id)).Select(x => x.Id).ToListAsync();   // odadan ayrılan aday seçilemez
        if (adaylar.Count == 0) { s.Sonuc = "aday yok"; Yaz(s.OdaId, "Şef seçimi sona erdi: aday çıkmadı, kabile şefsiz. Bir üye yeni seçim açabilir."); return; }
        var sayim = adaylar.ToDictionary(a => a, a => oylar.Count(o => o.Secilen == a.ToString()));
        var enCok = sayim.Values.Max();
        if (!sefVar && enCok == 0) { s.Sonuc = "oy yok"; Yaz(s.OdaId, "Şef seçimi sona erdi: kimse oy kullanmadı, kabile şefsiz. Bir üye yeni seçim açabilir."); return; }
        var kazananlar = sayim.Where(x => x.Value == enCok).Select(x => x.Key).ToList();
        var kazanan = sefVar && kazananlar.Contains(oda.SefId) ? oda.SefId : (await db.Oyuncular.Where(x => kazananlar.Contains(x.Id)).OrderBy(x => x.OdayaKatilma).Select(x => x.Id).FirstAsync());
        if (sefVar && kazanan == oda.SefId) { s.Sonuc = "degismedi"; Yaz(s.OdaId, $"Şef seçimi sona erdi: {await Ad(oda.SefId)} şefliğini korudu ({enCok} oy)."); return; }
        var yeni = await db.Oyuncular.SingleAsync(x => x.Id == kazanan);
        if (sefVar) { var eski = await db.Oyuncular.SingleAsync(x => x.Id == oda.SefId); eski.Meslek = Meslekler.Cirak; eski.MeslekDegisimi = null; eski.Ustalik = 0; }
        oda.SefId = yeni.Id; yeni.Susturuldu = false; yeni.Meslek = Meslekler.Sef; yeni.MeslekDegisimi = null; yeni.Ustalik = 0;
        db.Gorevler.RemoveRange(db.Gorevler.Where(g => g.OyuncuId == yeni.Id && !g.Toplandi));                  // şefin görev çubuğu yoktur
        s.Sonuc = yeni.Id.ToString();
        var ad = await Ad(yeni.Id);
        Yaz(s.OdaId, $"Şef seçimi sona erdi: {ad} yeni şef oldu ({enCok} oy)." + (sefVar ? " Eski şef çırak oldu." : ""));
        await Bildirimler.OdayaAsync(db, s.OdaId, "sef", $"Yeni şef: {ad}!", simdi);
    }

    // ---------- işlemler ----------
    async Task<(Sonuc? hata, Oyuncu? o, Oda? oda)> Uye(Guid kim)
    {
        var o = await db.Oyuncular.SingleAsync(x => x.Id == kim);
        if (o.OdaId is not { } odaId) return (Sonuc.Hatali(404, "Bir odada değilsin."), null, null);
        if (o.Durum == "ata") return (Sonuc.Hatali(403, "Ata ruhları seçime katılamaz."), null, null);
        await KilitleOda(odaId);
        return (null, o, await db.Odalar.SingleAsync(x => x.Id == odaId));
    }

    async Task OnceKapat(Guid kim) { var id = await db.Oyuncular.Where(x => x.Id == kim).Select(x => x.OdaId).SingleAsync(); if (id is { } o) await SuresiDolanlariKapatAsync(o); }

    public async Task<Sonuc> GuvenAcAsync(Guid kim)
    {
        await OnceKapat(kim);
        await using var tx = await db.Database.BeginTransactionAsync();
        var (hata, _, oda) = await Uye(kim);
        if (hata is not null) return hata;
        if (oda!.SefId == kim) return Sonuc.Hatali(403, "Şef kendisi hakkında önerge açamaz.");
        if (!await db.Oyuncular.AnyAsync(x => x.Id == oda.SefId && x.OdaId == oda.Id)) return Sonuc.Hatali(409, "Kabilede şef yok; şef seçimi açabilirsin.");
        if (await db.Oyuncular.CountAsync(x => x.OdaId == oda.Id && x.Durum != "ata") < EnAzUye) return Sonuc.Hatali(409, $"Önerge için kabilede en az {EnAzUye} kişi olmalı.");
        if (await db.Secimler.AnyAsync(x => x.OdaId == oda.Id && x.Acik)) return Sonuc.Hatali(409, "Zaten açık bir oylama var.");
        var simdi = saat.GetUtcNow();
        if (oda.SonGuven is { } son && simdi - son < GuvenBekleme) return Sonuc.Hatali(409, "Güvensizlik önergesi 7 günde bir açılabilir.");
        oda.SonGuven = simdi;
        db.Secimler.Add(new Secim { OdaId = oda.Id, Tip = "guven", Acan = kim, Acilis = simdi, Kapanis = simdi + Sure });
        Yaz(oda.Id, $"{await Ad(kim)} güvensizlik önergesi verdi: şef görevden alınsın mı?");
        await Bildirimler.OdayaAsync(db, oda.Id, "sef", "Şef için güvensizlik önergesi açıldı: oyunu kullan.", simdi, haric: kim);
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return Sonuc.Ok;
    }

    /// <summary>Şefi ayrılmış (şefsiz) kabilede herhangi bir üye şef seçimi açabilir. Herkes oy verince seçim hemen kapanır.</summary>
    public async Task<Sonuc> SecimAcAsync(Guid kim)
    {
        await OnceKapat(kim);
        await using var tx = await db.Database.BeginTransactionAsync();
        var (hata, _, oda) = await Uye(kim);
        if (hata is not null) return hata;
        if (await db.Oyuncular.AnyAsync(x => x.Id == oda!.SefId && x.OdaId == oda.Id)) return Sonuc.Hatali(409, "Kabilenin şefi var; şefi değiştirmek için güvensizlik önergesi verilir.");
        if (await db.Secimler.AnyAsync(x => x.OdaId == oda!.Id && x.Acik)) return Sonuc.Hatali(409, "Zaten açık bir oylama var.");
        var simdi = saat.GetUtcNow();
        db.Secimler.Add(new Secim { OdaId = oda!.Id, Tip = "secim", Acan = kim, Acilis = simdi, Kapanis = simdi + Sure });
        Yaz(oda.Id, $"{await Ad(kim)} şef seçimi açtı: aday ol ve oyunu kullan.");
        await Bildirimler.OdayaAsync(db, oda.Id, "sef", "Şef seçimi açıldı: aday olabilir ve oy verebilirsin.", simdi, haric: kim);
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return Sonuc.Ok;
    }

    public async Task<Sonuc> AdayOlAsync(Guid kim)
    {
        await OnceKapat(kim);
        await using var tx = await db.Database.BeginTransactionAsync();
        var (hata, _, oda) = await Uye(kim);
        if (hata is not null) return hata;
        var s = await db.Secimler.SingleOrDefaultAsync(x => x.OdaId == oda!.Id && x.Acik && x.Tip == "secim");
        if (s is null) return Sonuc.Hatali(409, "Açık bir şef seçimi yok.");
        if (oda!.SefId == kim || await db.SecimAdaylari.AnyAsync(x => x.SecimId == s.Id && x.OyuncuId == kim)) return Sonuc.Hatali(409, "Zaten adaysın.");
        if (await db.SecimAdaylari.CountAsync(x => x.SecimId == s.Id) >= EnCokAday) return Sonuc.Hatali(409, $"En çok {EnCokAday} aday olabilir.");
        db.SecimAdaylari.Add(new SecimAday { SecimId = s.Id, OyuncuId = kim });
        Yaz(oda.Id, $"{await Ad(kim)} şef adayı oldu.");
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return Sonuc.Ok;
    }

    public async Task<Sonuc> OyAsync(Guid kim, string? secilen)
    {
        await OnceKapat(kim);
        await using var tx = await db.Database.BeginTransactionAsync();
        var (hata, _, oda) = await Uye(kim);
        if (hata is not null) return hata;
        var s = await db.Secimler.SingleOrDefaultAsync(x => x.OdaId == oda!.Id && x.Acik);
        if (s is null) return Sonuc.Hatali(409, "Açık bir oylama yok.");
        if (await db.SecimOylari.AnyAsync(x => x.SecimId == s.Id && x.OyuncuId == kim)) return Sonuc.Hatali(409, "Bu oylamada zaten oy verdin.");
        if (s.Tip == "guven") { if (secilen is not ("evet" or "hayir")) return Sonuc.Hatali(400, "Seçenek evet ya da hayır olmalı."); }
        else
        {
            var gecerli = Guid.TryParse(secilen, out var g) && ((g == oda!.SefId && await db.Oyuncular.AnyAsync(x => x.Id == g && x.OdaId == oda.Id)) || await db.SecimAdaylari.AnyAsync(x => x.SecimId == s.Id && x.OyuncuId == g));
            if (!gecerli) return Sonuc.Hatali(400, "Bu kişi aday değil.");
        }
        db.SecimOylari.Add(new SecimOyu { SecimId = s.Id, OyuncuId = kim, Secilen = secilen! });
        await db.SaveChangesAsync();
        if (s.Tip == "secim" && !await db.Oyuncular.AnyAsync(x => x.Id == oda!.SefId && x.OdaId == oda.Id)
            && await db.SecimOylari.CountAsync(x => x.SecimId == s.Id) >= await db.Oyuncular.CountAsync(x => x.OdaId == oda!.Id && x.Durum != "ata"))
        { await KapatAsync(s); await db.SaveChangesAsync(); }                      // şefsiz kabilede herkes oy verince seçim beklemeden biter
        await tx.CommitAsync();
        return Sonuc.Ok;
    }

    /// <summary>Köy ekranı için: açık (ya da son) oylama. Oy sayıları, oy verenlere ve kapanmış oylamada herkese görünür.</summary>
    public async Task<object?> DurumAsync(int odaId, Guid kim)
    {
        var s = await db.Secimler.AsNoTracking().Where(x => x.OdaId == odaId).OrderByDescending(x => x.Id).FirstOrDefaultAsync();
        if (s is null) return null;
        var oylar = await db.SecimOylari.AsNoTracking().Where(x => x.SecimId == s.Id).ToListAsync();
        var benim = oylar.FirstOrDefault(x => x.OyuncuId == kim)?.Secilen;
        var goster = !s.Acik || benim is not null;
        object[] secenekler;
        if (s.Tip == "guven")
            secenekler = [new { id = "evet", ad = "Evet, şef görevden alınsın", oy = goster ? (int?)oylar.Count(x => x.Secilen == "evet") : null }, new { id = "hayir", ad = "Hayır, şef kalsın", oy = goster ? (int?)oylar.Count(x => x.Secilen == "hayir") : null }];
        else
        {
            var sef = await db.Odalar.AsNoTracking().Where(x => x.Id == odaId).Select(x => x.SefId).SingleAsync();
            var sefVar = await db.Oyuncular.AsNoTracking().AnyAsync(x => x.Id == sef && x.OdaId == odaId);
            var adayListe = await db.SecimAdaylari.AsNoTracking().Where(x => x.SecimId == s.Id).Select(x => x.OyuncuId).ToListAsync();
            var adaylar = (sefVar ? adayListe.Prepend(sef) : adayListe).Distinct().ToList();
            var adlar = await db.Users.AsNoTracking().Where(u => adaylar.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.UserName!);
            secenekler = [.. adaylar.Select(a => new { id = a.ToString(), ad = adlar.GetValueOrDefault(a) ?? "?", oy = goster ? (int?)oylar.Count(x => x.Secilen == a.ToString()) : null })];
        }
        return new { id = s.Id, tip = s.Tip, acik = s.Acik, kapanis = s.Kapanis, sonuc = s.Sonuc, benimOyum = benim, secenekler, adayim = s.Tip == "secim" && await db.SecimAdaylari.AnyAsync(x => x.SecimId == s.Id && x.OyuncuId == kim) };
    }
}
