using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dunya20.Oyun;

/// <summary>Kabileler arası diplomasi: ittifak, takas ve savaş. Yalnızca şef yapar; ilgili iki oda satırı sıralı kilitlenir.</summary>
public sealed class DiplomasiKurallari(DunyaDb db, TimeProvider saat, IRastgele zar)
{
    public const decimal IttifakPuani = 3, TakasPuani = 1, SavasPuani = 5, Ganimet = 0.2m;
    public static readonly TimeSpan SavasBekleme = TimeSpan.FromHours(8), KalkanSuresi = TimeSpan.FromHours(24), TakasSuresi = TimeSpan.FromHours(48);
    static readonly string[] Turler = ["yiyecek", "odun", "tas", "ot", "hazine"];

    static decimal Mevcut(Oda o, string t) => t switch { "yiyecek" => o.Yiyecek, "odun" => o.Odun, "tas" => o.Tas, "hazine" => o.Hazine, _ => o.Ot };
    static void Ekle(Oda o, string t, decimal m) { switch (t) { case "yiyecek": o.Yiyecek += m; break; case "odun": o.Odun += m; break; case "tas": o.Tas += m; break; case "hazine": o.Hazine += m; break; default: o.Ot += m; break; } }
    void Yaz(int odaId, string metin) => db.Kronikler.Add(new Kronik { OdaId = odaId, Metin = metin, Zaman = saat.GetUtcNow() });

    /// <summary>İki odayı id sırasıyla kilitler (kilit sırası aynı olduğu için kilitlenme olmaz).</summary>
    async Task Kilitle(params int[] ids)
    {
        foreach (var id in ids.Distinct().OrderBy(x => x)) await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Odalar" WHERE "Id" = {id} FOR UPDATE""");
    }

    async Task<int?> SefOdasi(Guid kim) => await db.Odalar.Where(o => o.SefId == kim).Select(o => (int?)o.Id).SingleOrDefaultAsync();

    // ---------- ittifak ----------
    public async Task<Sonuc> IttifakTeklifAsync(Guid kim, int hedef)
    {
        if (await SefOdasi(kim) is not { } benim) return Sonuc.Hatali(403, "Bu işlem için odanın şefi olmalısın.");
        if (hedef == benim) return Sonuc.Hatali(400, "Kendinle ittifak kuramazsın.");
        await using var tx = await db.Database.BeginTransactionAsync();
        await Kilitle(benim, hedef);
        var a = await db.Odalar.SingleAsync(o => o.Id == benim);
        var b = await db.Odalar.SingleOrDefaultAsync(o => o.Id == hedef);
        if (b is null) return Sonuc.Hatali(404, "Böyle bir kabile yok.");
        if (await db.Ittifaklar.AnyAsync(x => (x.OdaA == benim && x.OdaB == hedef) || (x.OdaA == hedef && x.OdaB == benim))) return Sonuc.Hatali(409, "Bu kabileyle zaten bir ittifak ya da teklif var.");
        if (a.DiplomasiPuani < IttifakPuani) return Sonuc.Hatali(409, $"Diplomasi puanı yetmiyor ({IttifakPuani} gerekir).");
        a.DiplomasiPuani -= IttifakPuani;
        db.Ittifaklar.Add(new Ittifak { OdaA = benim, OdaB = hedef, Zaman = saat.GetUtcNow() });
        Yaz(benim, $"İttifak teklifi gönderildi: {b.Ad}."); Yaz(hedef, $"{a.Ad} kabilesi ittifak teklif etti.");
        Bildirimler.Ekle(db, b.SefId, "ittifak", $"{a.Ad} kabilesi ittifak teklif etti. Diplomasi panelinden yanıtla.", saat.GetUtcNow());
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return Sonuc.Ok;
    }

    public async Task<Sonuc> IttifakKabulAsync(Guid kim, int id)
    {
        if (await SefOdasi(kim) is not { } benim) return Sonuc.Hatali(403, "Bu işlem için odanın şefi olmalısın.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var t = await db.Ittifaklar.SingleOrDefaultAsync(x => x.Id == id);
        if (t is null) return Sonuc.Hatali(404, "Teklif bulunamadı.");
        await Kilitle(t.OdaA, t.OdaB);
        t = await db.Ittifaklar.SingleAsync(x => x.Id == id);
        if (t.OdaB != benim) return Sonuc.Hatali(403, "Bu teklifi yalnızca teklif alan kabilenin şefi kabul edebilir.");
        if (t.Durum != "teklif") return Sonuc.Hatali(409, "Bu teklif artık geçerli değil.");
        t.Durum = "aktif";
        var a = await db.Odalar.SingleAsync(o => o.Id == t.OdaA); var b = await db.Odalar.SingleAsync(o => o.Id == t.OdaB);
        Yaz(a.Id, $"{b.Ad} ile ittifak kuruldu!"); Yaz(b.Id, $"{a.Ad} ile ittifak kuruldu!");
        Bildirimler.Ekle(db, a.SefId, "ittifak", $"{b.Ad} ittifak teklifini kabul etti!", saat.GetUtcNow());
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return Sonuc.Ok;
    }

    /// <summary>Teklifi reddeder/geri çeker ya da aktif ittifaktan çıkar; iki tarafın şefi de yapabilir.</summary>
    public async Task<Sonuc> IttifakBitirAsync(Guid kim, int id)
    {
        if (await SefOdasi(kim) is not { } benim) return Sonuc.Hatali(403, "Bu işlem için odanın şefi olmalısın.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var t = await db.Ittifaklar.SingleOrDefaultAsync(x => x.Id == id);
        if (t is null || (t.OdaA != benim && t.OdaB != benim)) return Sonuc.Hatali(404, "Teklif bulunamadı.");
        await Kilitle(t.OdaA, t.OdaB);
        var aktifti = t.Durum == "aktif";
        db.Ittifaklar.Remove(t);
        if (aktifti) { Yaz(t.OdaA, "İttifak sona erdi."); Yaz(t.OdaB, "İttifak sona erdi."); }
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return Sonuc.Ok;
    }

    // ---------- takas ----------
    public async Task<Sonuc> TakasTeklifAsync(Guid kim, int hedef, string? verTur, decimal verMik, string? isteTur, decimal isteMik)
    {
        if (verTur is null || isteTur is null || !Turler.Contains(verTur) || !Turler.Contains(isteTur) || verTur == isteTur || verMik is <= 0 or > 1000 || isteMik is <= 0 or > 1000)
            return Sonuc.Hatali(400, "Geçersiz takas teklifi.");
        if (await SefOdasi(kim) is not { } benim) return Sonuc.Hatali(403, "Bu işlem için odanın şefi olmalısın.");
        if (hedef == benim) return Sonuc.Hatali(400, "Kendinle takas yapamazsın.");
        await using var tx = await db.Database.BeginTransactionAsync();
        await Kilitle(benim, hedef);
        var a = await db.Odalar.SingleAsync(o => o.Id == benim);
        var b = await db.Odalar.SingleOrDefaultAsync(o => o.Id == hedef);
        if (b is null) return Sonuc.Hatali(404, "Böyle bir kabile yok.");
        if (await db.Takaslar.CountAsync(x => x.VerenOda == benim && x.Durum == "acik") >= 5) return Sonuc.Hatali(409, "En çok 5 açık takas teklifin olabilir.");
        if (a.DiplomasiPuani < TakasPuani) return Sonuc.Hatali(409, $"Diplomasi puanı yetmiyor ({TakasPuani} gerekir).");
        if (Mevcut(a, verTur) < verMik) return Sonuc.Hatali(409, "Ambarında bu kadar yok.");
        a.DiplomasiPuani -= TakasPuani; Ekle(a, verTur, -verMik);                       // mal emanete alınır
        db.Takaslar.Add(new Takas { VerenOda = benim, AlanOda = hedef, VerTur = verTur, VerMiktar = verMik, IsteTur = isteTur, IsteMiktar = isteMik, Zaman = saat.GetUtcNow() });
        Yaz(hedef, $"{a.Ad} kabilesi takas teklif etti: {verMik:0} {verTur} karşılığı {isteMik:0} {isteTur}.");
        Bildirimler.Ekle(db, b.SefId, "takas", $"{a.Ad} takas teklif etti: {verMik:0} {verTur} ⇄ {isteMik:0} {isteTur}.", saat.GetUtcNow());
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return Sonuc.Ok;
    }

    public async Task<Sonuc> TakasKabulAsync(Guid kim, int id)
    {
        if (await SefOdasi(kim) is not { } benim) return Sonuc.Hatali(403, "Bu işlem için odanın şefi olmalısın.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var t = await db.Takaslar.SingleOrDefaultAsync(x => x.Id == id);
        if (t is null) return Sonuc.Hatali(404, "Teklif bulunamadı.");
        await Kilitle(t.VerenOda, t.AlanOda);
        t = await db.Takaslar.SingleAsync(x => x.Id == id);
        if (t.AlanOda != benim) return Sonuc.Hatali(403, "Bu teklifi yalnızca teklif alan kabilenin şefi kabul edebilir.");
        if (t.Durum != "acik") return Sonuc.Hatali(409, "Bu teklif artık geçerli değil.");
        var veren = await db.Odalar.SingleAsync(o => o.Id == t.VerenOda); var alan = await db.Odalar.SingleAsync(o => o.Id == t.AlanOda);
        if (Mevcut(alan, t.IsteTur) < t.IsteMiktar) return Sonuc.Hatali(409, "Ambarında istenen mal yetmiyor.");
        Ekle(alan, t.IsteTur, -t.IsteMiktar); Ekle(alan, t.VerTur, t.VerMiktar);
        Ekle(veren, t.IsteTur, t.IsteMiktar);                                            // verdiği mal zaten emanetteydi
        t.Durum = "kabul"; veren.YilTakas++; alan.YilTakas++;                                // ticaret sayacı (çağ atlama koşulu)
        Yaz(veren.Id, $"{alan.Ad} takas teklifini kabul etti."); Yaz(alan.Id, $"{veren.Ad} ile takas yapıldı.");
        Bildirimler.Ekle(db, veren.SefId, "takas", $"{alan.Ad} takas teklifini kabul etti.", saat.GetUtcNow());
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return Sonuc.Ok;
    }

    /// <summary>Teklif alan reddeder ya da teklif eden geri çeker; emanet geri verilir.</summary>
    public async Task<Sonuc> TakasReddetAsync(Guid kim, int id)
    {
        if (await SefOdasi(kim) is not { } benim) return Sonuc.Hatali(403, "Bu işlem için odanın şefi olmalısın.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var t = await db.Takaslar.SingleOrDefaultAsync(x => x.Id == id);
        if (t is null || (t.VerenOda != benim && t.AlanOda != benim)) return Sonuc.Hatali(404, "Teklif bulunamadı.");
        await Kilitle(t.VerenOda, t.AlanOda);
        t = await db.Takaslar.SingleAsync(x => x.Id == id);
        if (t.Durum != "acik") return Sonuc.Hatali(409, "Bu teklif artık geçerli değil.");
        Ekle(await db.Odalar.SingleAsync(o => o.Id == t.VerenOda), t.VerTur, t.VerMiktar);
        t.Durum = t.VerenOda == benim ? "iptal" : "red";
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return Sonuc.Ok;
    }

    /// <summary>48 saati geçen açık teklifler kendiliğinden iptal olur, emanet iade edilir.</summary>
    public async Task TakasSuresiAsync(int odaId)
    {
        var esik = saat.GetUtcNow() - TakasSuresi;
        if (!await db.Takaslar.AnyAsync(x => x.VerenOda == odaId && x.Durum == "acik" && x.Zaman < esik)) return;
        await using var tx = await db.Database.BeginTransactionAsync();
        await Kilitle(odaId);
        var oda = await db.Odalar.SingleAsync(o => o.Id == odaId);
        foreach (var t in await db.Takaslar.Where(x => x.VerenOda == odaId && x.Durum == "acik" && x.Zaman < esik).ToListAsync()) { Ekle(oda, t.VerTur, t.VerMiktar); t.Durum = "sure"; }
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }

    // ---------- savaş ----------
    static decimal Guc(Oda o) => o.OrduGucu;

    /// <summary>Savaş kaybı/kazancı: ordu gücü ile birlikte asker sayısı da aynı oranda değişir.</summary>
    static void Olcekle(Oda o, decimal carpan) { o.OrduGucu *= carpan; o.Asker = (int)Math.Floor(o.Asker * carpan); }

    /// <summary>Taktik: (saldırı çarpanı, saldıran ordunun kayıp çarpanı, saldıranın askerlerinin yaralanma oranı).</summary>
    static readonly Dictionary<string, (decimal Saldiri, decimal Kayip, decimal Yarali)> Taktikler = new() { ["dengeli"] = (1m, 1m, 0m), ["baskin"] = (1.2m, 1.5m, 0.3m), ["temkinli"] = (0.9m, 0.5m, 0m) };

    async Task Yarala(Oda oda, decimal oran)
    {
        if (oran <= 0) return;
        var askerler = await db.Oyuncular.Where(x => x.OdaId == oda.Id && x.Meslek == "asker" && x.Durum == "yasiyor").OrderBy(x => x.Id).ToListAsync();
        foreach (var o in askerler.OrderBy(_ => zar.Sonraki()).Take((int)Math.Ceiling(askerler.Count * oran)))
        {
            o.Durum = "hasta";                                                          // yaralı: şifacı/doktor iyileştirene kadar göreve çıkamaz
            Yaz(oda.Id, $"{await db.Users.Where(u => u.Id == o.Id).Select(u => u.UserName!).SingleAsync()} savaşta yaralandı.");
        }
    }

    public async Task<Sonuc> SavasAsync(Guid kim, int hedef, string? taktik = null)
    {
        if (!Taktikler.TryGetValue(taktik ?? "dengeli", out var tk)) return Sonuc.Hatali(400, "Geçersiz taktik (dengeli, baskin, temkinli).");
        if (await SefOdasi(kim) is not { } benim) return Sonuc.Hatali(403, "Bu işlem için odanın şefi olmalısın.");
        if (hedef == benim) return Sonuc.Hatali(400, "Kendi kabilene savaş açamazsın.");
        await using var tx = await db.Database.BeginTransactionAsync();
        await Kilitle(benim, hedef);
        var a = await db.Odalar.SingleAsync(o => o.Id == benim);
        var b = await db.Odalar.SingleOrDefaultAsync(o => o.Id == hedef);
        if (b is null) return Sonuc.Hatali(404, "Böyle bir kabile yok.");
        var simdi = saat.GetUtcNow();
        if (await db.Ittifaklar.AnyAsync(x => x.Durum == "aktif" && ((x.OdaA == benim && x.OdaB == hedef) || (x.OdaA == hedef && x.OdaB == benim)))) return Sonuc.Hatali(409, "Müttefikine saldıramazsın; önce ittifakı bitirmelisin.");
        if (a.Kalkan > simdi) return Sonuc.Hatali(409, "Kalkanın sürerken saldıramazsın.");
        if (a.SonSaldiri is { } son && simdi - son < SavasBekleme) return Sonuc.Hatali(409, $"Yeni saldırı için {Math.Ceiling((SavasBekleme - (simdi - son)).TotalMinutes)} dakika beklenmeli.");
        if (b.Kalkan > simdi) return Sonuc.Hatali(409, "Bu kabilenin kalkanı var; saldırılamaz.");
        if (a.DiplomasiPuani < SavasPuani) return Sonuc.Hatali(409, $"Savaş ilanı için {SavasPuani} diplomasi puanı gerekir.");
        if (Guc(a) <= 0) return Sonuc.Hatali(409, "Ordun yok; önce askerler talim yapmalı.");
        a.DiplomasiPuani -= SavasPuani; a.SonSaldiri = simdi; a.YilSavasi++; b.YilSavasi++;
        var saldiri = Guc(a) * tk.Saldiri * (0.8m + 0.4m * (decimal)zar.Sonraki());
        var sur = await db.Binalar.Where(x => x.OdaId == hedef && x.Tur == "sur").Select(x => x.Seviye).FirstOrDefaultAsync();
        var savunma = Guc(b) * (1.1m + 0.15m * sur) * (0.8m + 0.4m * (decimal)zar.Sonraki());   // savunana %10 avantaj; sur her seviyede %15 ekler
        var kazanan = saldiri > savunma ? a : b; var yenilen = kazanan == a ? b : a;
        var yiyecek = Math.Floor(yenilen.Yiyecek * Ganimet); var odun = Math.Floor(yenilen.Odun * Ganimet);
        yenilen.Yiyecek -= yiyecek; yenilen.Odun -= odun; kazanan.Yiyecek += yiyecek; kazanan.Odun += odun;
        yenilen.Kalkan = simdi + KalkanSuresi; Olcekle(yenilen, 0.7m); Olcekle(kazanan, kazanan == a ? 1m - 0.15m * tk.Kayip : 0.85m);
        if (a != kazanan) Olcekle(a, Math.Min(1m, 1m - 0.3m * (tk.Kayip - 1m)));          // baskın saldırıda yenilen saldırgan ek kayıp verir
        yenilen.YilSavasKaybi++; yenilen.GelisimPuani = Math.Max(0, yenilen.GelisimPuani - 25);     // yenilgi gelişimi geriletir ve yıllık karneye yazılır
        await Yarala(yenilen, 0.3m);                                                    // yenilenin askerlerinin %30'u yaralanır
        await Yarala(a, tk.Yarali);                                                     // baskın saldırıda saldıranın askerleri de yaralanabilir
        yenilen.Moral = Math.Max(0, yenilen.Moral - 10); kazanan.Moral = Math.Min(100, kazanan.Moral + 5);
        // Cephe raporu: 1. tur öncü çarpışma (baskın taktik saldırana avantaj), 2. tur ana kuvvetler, 3. tur karar turu (genel sonucu belirleyen taraf kazanır).
        var tur1 = saldiri * (taktik == "baskin" ? 1.15m : 1m) > savunma ? a : b;
        var tur2 = saldiri > savunma ? a : b;
        string Kim(Oda x) => x == a ? "saldıran" : "savunan";
        var turlar = $" 1. tur: {Kim(tur1)}, 2. tur: {Kim(tur2)}, 3. tur: {Kim(kazanan)}.";
        var ozet = $"{a.Ad} → {b.Ad}: {kazanan.Ad} kazandı ({taktik ?? "dengeli"}).{turlar} Ganimet {yiyecek:0} yiyecek, {odun:0} odun.";
        Yaz(a.Id, ozet); Yaz(b.Id, ozet);
        await Bildirimler.OdayaAsync(db, a.Id, "savas", ozet, simdi); await Bildirimler.OdayaAsync(db, b.Id, "savas", ozet, simdi);
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return Sonuc.Ok;
    }

    /// <summary>Saldırmadan önce komşu kabilenin anlık durumu (keşif bilgisi: asker, ordu, silah, moral yaklaşık değerlerdir). Kabilesi olan herkes bakabilir.</summary>
    public async Task<(Sonuc, object?)> KabileDurumAsync(Guid kim, int id)
    {
        var benimOda = await db.Oyuncular.Where(x => x.Id == kim).Select(x => x.OdaId).SingleAsync();
        if (benimOda is null) return (Sonuc.Hatali(404, "Bir odada değilsin."), null);
        if (benimOda == id) return (Sonuc.Hatali(400, "Bu senin kendi kabilen."), null);
        var o = await db.Odalar.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (o is null) return (Sonuc.Hatali(404, "Böyle bir kabile yok."), null);
        var simdi = saat.GetUtcNow();
        var halk = await db.Oyuncular.CountAsync(x => x.OdaId == id);
        var binalar = await db.Binalar.AsNoTracking().Where(b => b.OdaId == id).Select(b => new { b.Tur, b.Seviye }).ToListAsync();
        var sonraki = KoyKurallari.SonrakiCag(o);
        static int Yuvarla(decimal v, int adim) => (int)(Math.Round(v / adim) * adim);
        return (Sonuc.Ok, new
        {
            id = o.Id, ad = o.Ad, cag = o.Cag, cagAdi = KoyKurallari.Caglar.First(c => c.Kod == o.Cag).Ad, halk,
            gelisim = o.GelisimPuani, gelisimHedef = sonraki?.Esik,
            asker = Yuvarla(o.Asker, 5), ordu = Yuvarla(o.OrduGucu, 10), silah = Yuvarla(o.Silah, 5),
            sur = binalar.FirstOrDefault(b => b.Tur == "sur")?.Seviye ?? 0, binaToplam = binalar.Sum(b => b.Seviye), moral = Yuvarla(o.Moral, 5),
            kalkan = o.Kalkan > simdi, aciklama = o.Aciklama,
        });
    }

    // ---------- vitrin ve kabile arama ----------
    public async Task<Sonuc> VitrinAsync(Guid kim, string? aciklama, bool ittifagaAcik)
    {
        aciklama = KufurFiltresi.Temizle((aciklama ?? "").Trim());
        if (aciklama.Length > 140) return Sonuc.Hatali(400, "Tanıtım en çok 140 karakter olabilir.");
        if (await SefOdasi(kim) is not { } id) return Sonuc.Hatali(403, "Bu işlem için odanın şefi olmalısın.");
        var oda = await db.Odalar.SingleAsync(o => o.Id == id);
        oda.Aciklama = aciklama == "" ? null : aciklama; oda.IttifagaAcik = ittifagaAcik;
        await db.SaveChangesAsync();
        return Sonuc.Ok;
    }

    public const int AramaSayfa = 20;

    /// <summary>Diğer kabilelerde ada, çağa ve ittifaka açıklığa göre arama (yalnızca şef). Sayfa 1'den başlar.</summary>
    public async Task<(Sonuc, object?)> KabileAraAsync(Guid kim, string? ara, string? cag, bool? ittifagaAcik, int sayfa)
    {
        if (await SefOdasi(kim) is not { } ben) return (Sonuc.Hatali(403, "Bu işlem için odanın şefi olmalısın."), null);
        var simdi = saat.GetUtcNow();
        var q = db.Odalar.AsNoTracking().Where(o => o.Id != ben);
        if (!string.IsNullOrWhiteSpace(ara))
        {
            var desen = "%" + ara.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            q = q.Where(o => EF.Functions.ILike(o.Ad, desen, "\\"));
        }
        if (!string.IsNullOrEmpty(cag)) q = q.Where(o => o.Cag == cag);
        if (ittifagaAcik == true) q = q.Where(o => o.IttifagaAcik);
        var toplam = await q.CountAsync();
        var sayfaNo = Math.Max(1, sayfa);
        var odalar = await q.OrderByDescending(o => o.Id).Skip((sayfaNo - 1) * AramaSayfa).Take(AramaSayfa)
            .Select(o => new { o.Id, o.Ad, o.Cag, o.OrduGucu, o.Kalkan, o.Aciklama, o.IttifagaAcik, Halk = db.Oyuncular.Count(p => p.OdaId == o.Id) }).ToListAsync();
        var ittifaklar = await db.Ittifaklar.AsNoTracking().Where(x => x.OdaA == ben || x.OdaB == ben).ToListAsync();
        string Durum(int id) { var t = ittifaklar.FirstOrDefault(x => x.OdaA == id || x.OdaB == id); return t is null ? "yok" : t.Durum == "aktif" ? "aktif" : t.OdaA == ben ? "gonderdin" : "geldi"; }
        return (Sonuc.Ok, new
        {
            toplam, sayfa = sayfaNo, sayfaBoyu = AramaSayfa,
            kabileler = odalar.Select(o => new { id = o.Id, ad = o.Ad, cag = o.Cag, halk = o.Halk, ordu = (int)(Math.Round(o.OrduGucu / 10) * 10), kalkan = o.Kalkan > simdi, aciklama = o.Aciklama, ittifagaAcik = o.IttifagaAcik, ittifak = Durum(o.Id) }),
        });
    }

    // ---------- köy ekranı için ----------
    public static object Bos() => new { komsular = Array.Empty<object>(), ittifaklar = new { aktif = Array.Empty<object>(), gelen = Array.Empty<object>(), gonderilen = Array.Empty<object>() }, takaslar = new { gelen = Array.Empty<object>(), gonderilen = Array.Empty<object>() }, kalkanBitis = (DateTimeOffset?)null };

    public async Task<object> DurumAsync(Oda oda)
    {
        var simdi = saat.GetUtcNow();
        var ben = oda.Id;
        var ittifaklar = await db.Ittifaklar.AsNoTracking().Where(x => x.OdaA == ben || x.OdaB == ben).ToListAsync();
        var odalar = await db.Odalar.AsNoTracking().Where(o => o.Id != ben).OrderByDescending(o => o.Id).Take(50)
            .Select(o => new { o.Id, o.Ad, o.Cag, o.OrduGucu, o.Kalkan, Halk = db.Oyuncular.Count(p => p.OdaId == o.Id) }).ToListAsync();
        var adlar = odalar.ToDictionary(o => o.Id, o => o.Ad);
        string Ad(int id) => adlar.GetValueOrDefault(id) ?? db.Odalar.AsNoTracking().Where(o => o.Id == id).Select(o => o.Ad).FirstOrDefault() ?? "?";
        string Durum(int id)
        {
            var t = ittifaklar.FirstOrDefault(x => x.OdaA == id || x.OdaB == id);
            return t is null ? "yok" : t.Durum == "aktif" ? "aktif" : t.OdaA == ben ? "gonderdin" : "geldi";
        }
        var takaslar = await db.Takaslar.AsNoTracking().Where(x => x.Durum == "acik" && (x.VerenOda == ben || x.AlanOda == ben)).ToListAsync();
        object Tk(Takas t, int diger) => new { id = t.Id, oda = diger, ad = Ad(diger), verTur = t.VerTur, verMiktar = t.VerMiktar, isteTur = t.IsteTur, isteMiktar = t.IsteMiktar };
        return new
        {
            vitrin = new { aciklama = oda.Aciklama, ittifagaAcik = oda.IttifagaAcik },
            komsular = odalar.Select(o => new { id = o.Id, ad = o.Ad, cag = o.Cag, halk = o.Halk, ordu = (int)(Math.Round(o.OrduGucu / 10) * 10), kalkan = o.Kalkan > simdi, ittifak = Durum(o.Id) }),
            ittifaklar = new
            {
                aktif = ittifaklar.Where(x => x.Durum == "aktif").Select(x => new { id = x.Id, oda = x.OdaA == ben ? x.OdaB : x.OdaA, ad = Ad(x.OdaA == ben ? x.OdaB : x.OdaA) }),
                gelen = ittifaklar.Where(x => x.Durum == "teklif" && x.OdaB == ben).Select(x => new { id = x.Id, oda = x.OdaA, ad = Ad(x.OdaA) }),
                gonderilen = ittifaklar.Where(x => x.Durum == "teklif" && x.OdaA == ben).Select(x => new { id = x.Id, oda = x.OdaB, ad = Ad(x.OdaB) }),
            },
            takaslar = new { gelen = takaslar.Where(x => x.AlanOda == ben).Select(x => Tk(x, x.VerenOda)), gonderilen = takaslar.Where(x => x.VerenOda == ben).Select(x => Tk(x, x.AlanOda)) },
            kalkanBitis = oda.Kalkan > simdi ? oda.Kalkan : null,
        };
    }
}
