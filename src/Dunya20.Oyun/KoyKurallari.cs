using Dunya20.Veri;
using Microsoft.EntityFrameworkCore;

namespace Dunya20.Oyun;

/// <summary>Görevler, ortak ambar, bina yükseltme, keşif ve çağ. Süreler sunucu saatiyle; her değişiklik oda satırı kilitlenerek yapılır.</summary>
public sealed class KoyKurallari(DunyaDb db, TimeProvider saat, IRastgele zar, BinaOylamaKurallari binaOylama, DiplomasiKurallari diplomasi, SecimKurallari secim, Microsoft.Extensions.Configuration.IConfiguration ayar, YardimKurallari yardim)
{
    /// <summary>Bir oyun yılının gerçek süresi (varsayılan 1 hafta; test döneminde kısaltılır).</summary>
    TimeSpan YilSuresi => TimeSpan.FromHours(double.TryParse(ayar["Oyun:YilSaati"], System.Globalization.CultureInfo.InvariantCulture, out var sa) && sa > 0 ? sa : 168);
    public const int KisiBasiYiyecek = 25, KisiBasiOdun = 8, EnCokGecikmisYil = 4;

    /// <summary>Gizli olaylar: sezonun belirli yılında, olasılıkla çıkar. Olasılıklar söylenir, sonuçlar söylenmez.</summary>
    public static readonly (string Kod, string Ad, int Yil, double Ihtimal)[] OlayTablosu = [("sertkis", "Sert kış", 3, 0.6), ("kuraklik", "Kuraklık", 6, 0.4), ("salgin", "Salgın", 8, 0.25)];
    static int SezonYili(int yil) => (yil - 1) % 10 + 1;                                   // sezon = 10 yıl
    static bool OlayVar(Oda o, string kod) => o.Olaylar.Contains(kod) && OlayTablosu.First(x => x.Kod == kod).Yil == SezonYili(o.Yil);
    void OlayAt(Oda o)
    {
        var sezon = (o.Yil - 1) / 10;
        if (o.OlaySezonu == sezon) return;
        o.OlaySezonu = sezon; o.Olaylar = [.. OlayTablosu.Where(x => zar.Sonraki() < x.Ihtimal).Select(x => x.Kod)];
    }

    public const int GunlukHak = 2, MaxSeviye = 3, CagPuani = 300;
    public const decimal DanismaPuani = 2, ToplantiPuani = 6;
    /// <summary>Gelişim dengesi (tools/denge-simulasyonu.py ile ölçüldü): görev başına 120 + 15×saat birim; 100 birim = 1 gelişim puanı.</summary>
    public const decimal GorevGelisimi = 120, GorevGelisimiSaat = 15;
    public static readonly TimeSpan ToplantiBekleme = TimeSpan.FromHours(7), EkipEmriBekleme = TimeSpan.FromHours(7);
    static readonly TimeSpan Gun = TimeSpan.FromHours(24), MiniEnAz = TimeSpan.FromSeconds(3);

    Task<string> Ad(Guid id) => db.Users.Where(u => u.Id == id).Select(u => u.UserName!).SingleAsync();
    Task KilitleOyuncu(Guid id) => db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Oyuncular" WHERE "Id" = {id} FOR UPDATE""");
    Task KilitleOda(int id) => db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Odalar" WHERE "Id" = {id} FOR UPDATE""");
    void Yaz(int odaId, string metin) => db.Kronikler.Add(new Kronik { OdaId = odaId, Metin = metin, Zaman = saat.GetUtcNow() });
    static string Ad(string tur) => tur switch { "yiyecek" => "Yiyecek", "odun" => "Odun", "tas" => "Taş", "ot" => "Şifalı ot", "hazine" => "Hazine", "silah" => "Silah", _ => tur };

    /// <summary>Casus, kendisi dışında herkese çırak görünür.</summary>
    public static string Gorunen(string meslek, bool kendisi) => meslek == Meslekler.Casus && !kendisi ? Meslekler.Cirak : meslek;

    static decimal Mevcut(Oda o, string tur) => tur switch { "yiyecek" => o.Yiyecek, "odun" => o.Odun, "tas" => o.Tas, "ot" => o.Ot, "hazine" => o.Hazine, "silah" => o.Silah, _ => 0 };
    static void Dus(Oda o, string tur, decimal m) { switch (tur) { case "yiyecek": o.Yiyecek -= m; break; case "odun": o.Odun -= m; break; case "tas": o.Tas -= m; break; case "ot": o.Ot -= m; break; case "hazine": o.Hazine -= m; break; case "silah": o.Silah -= m; break; } }

    static int Seviye(List<Bina> binalar, string? tur) => binalar.FirstOrDefault(b => b.Tur == tur)?.Seviye ?? 0;

    // ---------- görev başlat ----------
    public async Task<Sonuc> BaslatAsync(Guid kim, string? kod)
    {
        var onceki = await db.Oyuncular.Where(x => x.Id == kim).Select(x => x.OdaId).SingleAsync();
        if (onceki is not null) await binaOylama.SuresiDolanlariKapatAsync(onceki.Value);
        await using var tx = await db.Database.BeginTransactionAsync();
        await KilitleOyuncu(kim);
        var o = await db.Oyuncular.SingleAsync(x => x.Id == kim);
        if (o.OdaId is not { } odaId) return Sonuc.Hatali(404, "Bir odada değilsin.");
        await KilitleOda(odaId);
        var oda = await db.Odalar.SingleAsync(x => x.Id == odaId);
        var r = await GorevBaslat(o, oda, kod);
        if (!r.Tamam) return r;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Sonuc.Ok;
    }

    /// <summary>Görevi başlatır (kaydetmez); çağıran oda satırını kilitlemiş ve işlemi açmış olmalı.</summary>
    async Task<Sonuc> GorevBaslat(Oyuncu o, Oda oda, string? kod, bool sefVerdi = false)
    {
        var t = GorevTanimlari.Bul(kod);
        if (t is null) return Sonuc.Hatali(404, "Böyle bir görev yok.");
        if (o.Durum == "ata") return Sonuc.Hatali(409, "Ata ruhusun: ertesi yıl yeni doğan olarak döneceksin.");
        if (o.Durum == "hasta") return Sonuc.Hatali(409, "Hastasın: bir şifacının tedavisini bekle.");
        if (!GorevTanimlari.Mesleginki(o.Meslek).Any(g => g.Kod == t.Kod)) return Sonuc.Hatali(403, "Bu görev mesleğine ait değil.");
        if (t.Kesif is { } k && !oda.Kesifler.Contains(k)) return Sonuc.Hatali(409, $"Önce {Kesifler.Bul(k)!.Ad} keşfedilmeli.");
        if (t.Seviye > Ustalik.Seviye(o.Ustalik)) return Sonuc.Hatali(409, $"Ustalık {t.Seviye}. seviye gerekir.");
        if (await db.Gorevler.AnyAsync(g => g.OyuncuId == o.Id && !g.Toplandi)) return Sonuc.Hatali(409, "Önce açık görevini topla.");
        var simdi = saat.GetUtcNow();
        var esik = simdi - Gun;
        if (await db.Gorevler.CountAsync(g => g.OyuncuId == o.Id && g.Baslangic > esik) >= GunlukHak)
            return Sonuc.Hatali(409, $"Bugünlük görev hakkın bitti (günde en fazla {GunlukHak}).");

        string? hedef = null;
        if (t.Kod == "bina_yukselt")
        {
            hedef = oda.YukseltHedefi;
            if (hedef is null) return Sonuc.Hatali(409, "Önce halk oylamasıyla bina seçilmeli.");
            var seviye = Seviye(await db.Binalar.Where(b => b.OdaId == oda.Id).ToListAsync(), hedef);
            if (seviye >= MaxSeviye) return Sonuc.Hatali(409, "Bu bina en üst seviyede.");
            var (odun, tas) = (20m * (seviye + 1), 10m * (seviye + 1));
            if (oda.Odun < odun) return Sonuc.Hatali(409, $"Odun yetmiyor ({odun} gerekir).");
            if (oda.Tas < tas) return Sonuc.Hatali(409, $"Taş yetmiyor ({tas} gerekir).");
            oda.Odun -= odun; oda.Tas -= tas;
        }
        else if (t.BedelTuru is { } bt)
        {
            if (Mevcut(oda, bt) < t.Bedel) return Sonuc.Hatali(409, $"{Ad(bt)} yetmiyor ({t.Bedel} gerekir).");
            Dus(oda, bt, t.Bedel);
        }
        db.Gorevler.Add(new Gorev { OyuncuId = o.Id, OdaId = oda.Id, Kod = t.Kod, Hedef = hedef, Baslangic = simdi, Bitis = simdi.AddHours(t.Saat), SefVerdi = sefVerdi });
        return Sonuc.Ok;
    }

    /// <summary>Şef tek hamlede, açık görevi olmayan her üyeye görev verir (meslek başına seçtiği, yoksa ilk uygun görev); 7 saatte bir.</summary>
    public async Task<Sonuc> EkipGoreviAsync(Guid kim, Dictionary<string, string>? secimler = null)
    {
        if (secimler is { Count: > 30 } || (secimler?.Any(x => x.Key.Length > 40 || x.Value.Length > 40) ?? false)) return Sonuc.Hatali(400, "Geçersiz görev seçimi.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var (hata, oda) = await Sef(kim);
        if (hata is not null) return hata;
        await binaOylama.SuresiDolanlariKapatAsync(oda!.Id);
        var simdi = saat.GetUtcNow();
        if (oda.SonEkipEmri is { } son && simdi - son < EkipEmriBekleme)
            return Sonuc.Hatali(409, $"Ekibe yeniden görev vermek için {Math.Ceiling((EkipEmriBekleme - (simdi - son)).TotalMinutes)} dakika beklenmeli.");
        var uyeler = await db.Oyuncular.Where(x => x.OdaId == oda.Id && x.Id != kim).OrderBy(x => x.Id).ToListAsync();
        var verilen = 0;
        foreach (var u in uyeler)
        {
            // görev kendiliğinden verilmez: yalnızca şefin o meslek için açıkça seçtiği görev denenir; seçilmeyen ya da boş seçilen meslek atlanır
            List<string> adaylar = secimler is not null && secimler.TryGetValue(u.Meslek, out var secilen) && !string.IsNullOrEmpty(secilen) ? [secilen] : [];
            foreach (var kod in adaylar)
            {
                var r = await GorevBaslat(u, oda, kod, sefVerdi: true);
                if (r.Tamam) { verilen++; Bildirimler.Ekle(db, u.Id, "gorev", $"Şef sana görev verdi: {GorevTanimlari.Bul(kod)?.Ad}.", simdi); break; }
            }
        }
        if (verilen == 0) return Sonuc.Hatali(409, "Görev verilemedi: en az bir meslek için görev seçmelisin; ayrıca kimse başlayamıyor olabilir (herkes görevde, hakkı bitmiş ya da ambar yetmiyor).");
        oda.SonEkipEmri = simdi;
        Yaz(oda.Id, $"Şef tüm ekibe görev dağıttı ({verilen} kişi).");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Sonuc.Ok;
    }

    // ---------- yıl kapanışı ----------
    /// <summary>Yıl süresi dolduysa (tembel olarak, ilk bakışta) tüketimi, moralı ve raporu işler; en çok 4 gecikmiş yıl.</summary>
    public async Task YilKapanisiAsync(int odaId)
    {
        var simdi = saat.GetUtcNow();
        var temel = await db.Odalar.AsNoTracking().Where(x => x.Id == odaId).Select(x => x.YilBaslangic).SingleOrDefaultAsync();
        if (temel is { } t0 && simdi - t0 < YilSuresi) return;
        await using var tx = await db.Database.BeginTransactionAsync();
        await KilitleOda(odaId);
        var oda = await db.Odalar.SingleOrDefaultAsync(x => x.Id == odaId);
        if (oda is null) return;
        if (oda.YilBaslangic is not { } baslangic) { oda.YilBaslangic = simdi; OlayAt(oda); await db.SaveChangesAsync(); await tx.CommitAsync(); return; }
        var sonCag = oda.SonCagGecisi;   // çağ sayaçları yıl sonunda sıfırlanmaz; yıl raporundaki üretim, önceki yılların payı çıkarılarak bulunur
        var uretimOnceki = await db.YilRaporlari.Where(r => r.OdaId == odaId && (sonCag == null || r.Zaman > sonCag)).SumAsync(r => (decimal?)r.Uretim) ?? 0m;
        for (var n = 0; n < EnCokGecikmisYil && simdi - baslangic >= YilSuresi; n++)
        {
            baslangic += YilSuresi;
            OlayAt(oda);
            var uyeler = await db.Oyuncular.Where(x => x.OdaId == odaId).OrderBy(x => x.Id).ToListAsync();
            var eskiAtalar = uyeler.Where(x => x.Durum == "ata").ToList();
            var yasayan = uyeler.Where(x => x.Durum != "ata").ToList();
            var halk = yasayan.Count;
            var gerekenY = halk * KisiBasiYiyecek; var gerekenO = halk * KisiBasiOdun * (OlayVar(oda, "sertkis") ? 1.6m : 1m);
            var aclikMik = Math.Max(0, gerekenY - oda.Yiyecek); var sogukMik = Math.Max(0, gerekenO - oda.Odun);
            var aclik = aclikMik > 0; var soguk = sogukMik > 0;
            var yiyecekTuk = Math.Min(oda.Yiyecek, gerekenY); var odunTuk = Math.Min(oda.Odun, gerekenO); var moralOnce = oda.Moral;
            oda.Yiyecek = Math.Max(0, oda.Yiyecek - gerekenY); oda.Odun = Math.Max(0, oda.Odun - gerekenO);
            decimal moral = aclik ? -12 : oda.Yiyecek >= gerekenY ? 3 : -1;            // açlık −12, stok rahat +3, kıt −1
            moral += soguk ? -6 : 2;                                                    // ateş yeterli +2, yetersiz −6
            if (halk > 0) moral -= Math.Max(0, halk - oda.Barinak) / (decimal)halk * 40;   // barınaksız oranı
            // ölümler: tedavisiz hastalar, sonra kıtlıktan kayıplar (şef ölmez; en çok %20)
            var adaylar = yasayan.Where(x => x.Id != oda.SefId).ToList();
            var olenler = adaylar.Where(x => x.Durum == "hasta").ToList();
            var kayip = (int)Math.Round(aclikMik / 50 + sogukMik / 24, MidpointRounding.AwayFromZero);
            kayip = Math.Min(kayip, (int)Math.Ceiling(adaylar.Count * 0.2));
            olenler.AddRange(adaylar.Where(x => !olenler.Contains(x)).OrderBy(_ => zar.Sonraki()).Take(kayip));
            foreach (var o in olenler)
            {
                o.Durum = "ata"; db.Gorevler.RemoveRange(db.Gorevler.Where(g => g.OyuncuId == o.Id && !g.Toplandi));
                Yaz(odaId, $"{await Ad(o.Id)} yaşamını yitirdi; ata ruhu oldu.");
                Bildirimler.Ekle(db, o.Id, "yasam", "Yaşamını yitirdin: ata ruhu oldun. Ertesi yıl yeni doğan olarak döneceksin.", simdi);
                moral -= 2;
            }
            // salgın: yaşayanların %25'i hasta olur (şifacılar tedavi eder)
            if (OlayVar(oda, "salgin"))
            {
                var saglam = yasayan.Where(x => x.Id != oda.SefId && x.Durum == "yasiyor").ToList();
                foreach (var o in saglam.OrderBy(_ => zar.Sonraki()).Take((int)Math.Ceiling(saglam.Count * 0.25))) o.Durum = "hasta";
                Yaz(odaId, "Kabilede hastalık yayıldı! Şifacılar tedaviye çağrılıyor.");
            }
            // doğum: geçen yılın ata ruhları yeni doğan olarak döner
            foreach (var o in eskiAtalar)
            {
                o.Durum = "yasiyor"; o.Meslek = Meslekler.Cirak; o.Ustalik = 0; o.MeslekDegisimi = null;
                Yaz(odaId, $"{await Ad(o.Id)} yeni doğan olarak döndü; şef ona meslek verecek.");
                Bildirimler.Ekle(db, o.Id, "yasam", "Yeni doğan olarak döndün! Şef sana yeni bir meslek verecek.", simdi);
            }
            oda.Moral = Math.Clamp(oda.Moral + moral, 0, 100);
            decimal bozulan = 0;                                                            // çömlek yoksa artan yiyeceğin %40'ı bozulur
            if (!oda.Kesifler.Contains("comlek")) { bozulan = Math.Floor(oda.Yiyecek * 0.4m); oda.Yiyecek -= bozulan; }
            oda.Suru = Math.Min(1m, oda.Suru + 0.08m);                                  // sürü yılda biraz toparlanır
            Yaz(odaId, $"{oda.Yil}. yıl kapandı: {(aclik ? "KITLIK! " : "")}{(soguk ? "Odun yetmedi. " : "")}yiyecek {oda.Yiyecek:0}, odun {oda.Odun:0}, moral {oda.Moral:0}.");
            // çağ değerlendirmesi: yalnızca yıl sonunda; üretim, savaş kaybı, moral, gelişim, keşif ve bekleme birlikte aranır
            string? cagNotu = null; var cagGecti = false; var yilUretimi = Math.Max(0m, oda.YilUretimi - uretimOnceki);
            if (SonrakiCag(oda) is { } sonraki)
            {
                var iscilar = yasayan.Where(x => x.Id != oda.SefId).Select(x => x.YilGorev).ToList();
                var eksik = CagEksikleri(oda, sonraki, iscilar, YilSuresi, simdi, await db.Odalar.AnyAsync(x => x.Id != odaId), await db.Ittifaklar.AnyAsync(x => x.Durum == "aktif" && (x.OdaA == odaId || x.OdaB == odaId)));
                if (eksik.Count == 0) { oda.Cag = sonraki.Kod; oda.SonCagGecisi = simdi; cagGecti = true; Yaz(odaId, $"Kabile yeni bir çağa geçti: {sonraki.Ad}! Köy dönüşüyor, yeni meslekler açıldı."); await Bildirimler.OdayaAsync(db, odaId, "cag", $"Kabilen yeni bir çağa geçti: {sonraki.Ad}!", simdi); cagNotu = $"Yeni çağa geçildi: {sonraki.Ad}"; }
                else if (oda.GelisimPuani >= sonraki.Esik) { Yaz(odaId, $"{sonraki.Ad} için çağ atlamak için eksik: {string.Join(", ", eksik)}."); cagNotu = $"{sonraki.Ad} için eksik: {string.Join(", ", eksik)}"; }
            }
            await Bildirimler.OdayaAsync(db, odaId, "yil", $"{oda.Yil}. yıl kapandı. Kronikten yıl raporuna bak.", simdi);
            var olaylar = string.Join(", ", OlayTablosu.Where(x => OlayVar(oda, x.Kod)).Select(x => x.Ad));
            db.YilRaporlari.Add(new YilRaporu { OdaId = odaId, Yil = oda.Yil, Uretim = yilUretimi, YiyecekTuketim = yiyecekTuk, OdunTuketim = odunTuk, Bozulan = bozulan, Olen = olenler.Count, Dogan = eskiAtalar.Count,
                MoralOnce = moralOnce, MoralSonra = oda.Moral, Kitlik = aclik, Olaylar = olaylar == "" ? null : olaylar, CagNotu = cagNotu is { Length: > 300 } ? cagNotu[..300] : cagNotu, Zaman = simdi });
            if (cagGecti) { CagSayaclariniSifirla(oda, uyeler); uretimOnceki = 0; } else uretimOnceki += yilUretimi;   // sayaçlar yalnızca yeni çağa geçince sıfırlanır
            if (oda.Yil % 3 == 0 && yasayan.Count >= SecimKurallari.EnAzUye && !await db.Secimler.AnyAsync(x => x.OdaId == odaId && x.Acik)) SecimKurallari.DonemSecimiAc(db, oda, simdi);   // her 3 yılda bir dönem seçimi
            oda.Yil++;
            if (oda.Yil > oda.Sezon * Siralama.SezonYili) await SezonuBitirAsync(oda, yasayan.Count, simdi);          // 10 yılda bir sezon biter
        }
        oda.YilBaslangic = simdi - baslangic >= YilSuresi ? simdi : baslangic;           // çok eski kabilede birikmiş yıllar silinir
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    /// <summary>Ambar kişi başı eşiğin altına inince ilgili görevler çift ödül verir.</summary>
    static bool Cagri(Oda oda, int halk, string odulTuru) => odulTuru switch
    {
        "yiyecek" => oda.Yiyecek < halk * 25,
        "odun" => oda.Odun < halk * 8,
        _ => false,
    };

    // ---------- mini oyun ----------
    public async Task<Sonuc> MiniAsync(Guid kim, int skor)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await KilitleOyuncu(kim);
        var g = await db.Gorevler.SingleOrDefaultAsync(x => x.OyuncuId == kim && !x.Toplandi);
        if (g is null) return Sonuc.Hatali(409, "Açık görevin yok.");
        if (!MiniOyunlar.Turler.ContainsKey(GorevTanimlari.Bul(g.Kod)?.Meslek ?? "")) return Sonuc.Hatali(403, "Bu görevin mini oyunu yok.");
        if (g.MiniOynandi) return Sonuc.Hatali(409, "Bu görevin mini oyununu zaten oynadın.");
        if (saat.GetUtcNow() - g.Baslangic < MiniEnAz) return Sonuc.Hatali(409, "Mini oyun bu kadar çabuk bitmez.");   // betikle anında bonus almayı zorlaştırır
        if (skor is < 0 or > 100) return Sonuc.Hatali(400, "Skor 0 ile 100 arasında olmalı.");
        g.MiniOynandi = true; g.Bonus = skor / 100m * MiniOyunlar.EnCokBonus;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Sonuc.Ok;
    }

    // ---------- ödül topla ----------
    public async Task<Sonuc> ToplaAsync(Guid kim)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await KilitleOyuncu(kim);
        var g = await db.Gorevler.SingleOrDefaultAsync(x => x.OyuncuId == kim && !x.Toplandi);
        if (g is null) return Sonuc.Hatali(409, "Toplanacak açık görevin yok.");
        if (!await db.Oyuncular.AnyAsync(x => x.Id == kim && x.OdaId == g.OdaId)) return Sonuc.Hatali(403, "Bu görevin odasında artık değilsin.");   // üye olmayan ambara ödül yazamaz
        await KilitleOda(g.OdaId);
        if (saat.GetUtcNow() < g.Bitis) return Sonuc.Hatali(409, "Görev henüz bitmedi.");
        var oda = await db.Odalar.SingleAsync(x => x.Id == g.OdaId);
        var binalar = await db.Binalar.Where(b => b.OdaId == oda.Id).ToListAsync();
        var t = GorevTanimlari.Bul(g.Kod)!;
        var ad = await db.Users.Where(u => u.Id == kim).Select(u => u.UserName!).SingleAsync();

        var oy = await db.Oyuncular.SingleAsync(x => x.Id == kim);
        var halk = await db.Oyuncular.CountAsync(x => x.OdaId == oda.Id);
        var eskiSeviye = Ustalik.Seviye(oy.Ustalik);
        var cagri = Cagri(oda, halk, t.OdulTuru);
        var carpan = (1m + Seviye(binalar, t.Bina) * 0.10m) * (oda.Moral < 35 ? 0.85m : 1m) * Ustalik.Carpan(eskiSeviye) * (1m + g.Bonus) * (cagri ? 2m : 1m) * (OlayVar(oda, "kuraklik") ? t.Meslek switch { "toplayici" => 0.5m, "ciftci" => 0.6m, _ => 1m } : 1m);
        decimal uretim = 0;
        switch (t.OdulTuru)
        {
            case "yiyecek":
                var av = t.Meslek == "avci";
                var ek = t.Odul * carpan * (av ? Math.Max(0.3m, oda.Suru) * (oda.Kesifler.Contains("mizrak") ? 1.3m : 1m) : 1m);
                oda.Yiyecek += ek; uretim += ek;
                if (av) oda.Suru = Math.Max(0.15m, oda.Suru - 0.003m);
                break;
            case "odun": oda.Odun += t.Odul * carpan; uretim += t.Odul * carpan; break;
            case "tas": oda.Tas += t.Odul * carpan; uretim += t.Odul * carpan; break;
            case "ot": var ot = t.Odul * carpan * (oda.Kesifler.Contains("ot") ? 1.5m : 1m); oda.Ot += ot; uretim += ot; break;
            case "kesif": oda.KesifPuani += t.Odul * carpan; break;
            case "hazine": oda.Hazine += t.Odul * carpan; uretim += t.Odul * carpan; break;
            case "barinak": oda.Barinak += 1; break;
            case "moral": oda.Moral = Math.Min(100, oda.Moral + t.Odul); break;
            case "ordu": oda.OrduGucu += t.Odul * carpan; break;
            case "silah": oda.Silah += t.Odul * carpan; uretim += t.Odul * carpan; break;
            case "asker": { var n = (int)Math.Floor(t.Odul * carpan); oda.Asker += n; oda.OrduGucu += n * AskerGucu; uretim += n; if (n > 0) Yaz(oda.Id, $"{ad} {n} asker bastı."); break; }
            case "diplomasi": oda.DiplomasiPuani += t.Odul * carpan; break;
            case "devriye": oda.OrduGucu += t.Odul * carpan; oda.Moral = Math.Min(100, oda.Moral + 1); break;
            case "ipucu": oda.Ipucu = "Gözcüler ufku taradı: şimdilik yaklaşan bir tehlike görünmüyor."; break;
            case "sefer":
                if (zar.Sonraki() < 0.2) Yaz(oda.Id, $"{ad} seferden eli boş döndü.");
                else { oda.KesifPuani += 4; oda.Yiyecek += 10; uretim += 10; Yaz(oda.Id, $"{ad} seferden keşif bilgisi ve yiyecekle döndü."); }
                break;
            case "bina":
                var b = binalar.FirstOrDefault(x => x.Tur == g.Hedef);
                if (b is null) { b = new Bina { OdaId = oda.Id, Tur = g.Hedef!, Seviye = 0 }; db.Binalar.Add(b); }
                b.Seviye++;
                oda.GelisimPuani += 10; oda.YilGelisimEylemi++;
                Yaz(oda.Id, $"{BinaAdi(b.Tur)} {b.Seviye}. seviyeye çıktı.");
                break;
        }
        oda.YilUretimi += uretim > 0 ? uretim : 6m * (decimal)t.Saat;                   // çağ atlama için yıllık üretim değeri (kaynak yoksa hizmet değeri)
        uretim += GorevGelisimi + GorevGelisimiSaat * (decimal)t.Saat;                  // her tamamlanan görev, mesleği ne olursa olsun gelişime katkı verir
        oda.UretimSayaci += uretim;
        var yeni = (int)(oda.UretimSayaci / 100);
        oda.GelisimPuani += yeni; oda.UretimSayaci -= yeni * 100;
        if (g.Kod == "bina_yukselt") oda.YukseltHedefi = null;     // emir yerine getirildi; sıradaki bina için yeni oylama gerekir
        g.Toplandi = true; oy.YilGorev++;
        if (t.Kod is "yara_sar" or "ilac_kaynat" or "hasta_bak" or "ameliyat")                                      // şifacı hastaları iyileştirir
        {
            foreach (var hasta in await db.Oyuncular.Where(x => x.OdaId == oda.Id && x.Durum == "hasta").OrderBy(x => x.Id).Take(t.Kod is "ilac_kaynat" or "ameliyat" ? 3 : 1).ToListAsync())
            { hasta.Durum = "yasiyor"; Yaz(oda.Id, $"{await Ad(hasta.Id)} iyileşti."); }
        }
        if (GorevTanimlari.Mesleginki(oy.Meslek).Any(x => x.Kod == t.Kod)) oy.Ustalik += Ustalik.GorevPuani(t.Saat);   // eski mesleğin işi yeni mesleğe puan yazmaz
        var yeniSeviye = Ustalik.Seviye(oy.Ustalik);
        if (yeniSeviye > eskiSeviye) Yaz(oda.Id, $"{ad} artık {Ustalik.Unvan(oy.Meslek, yeniSeviye)}!");
        if (cagri) Yaz(oda.Id, $"{ad} köyün acil çağrısına yetişti (çift ödül).");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Sonuc.Ok;
    }

    /// <summary>Süresi dolmuş ama henüz haber verilmemiş görevler için sahibine "hazır" bildirimi bırakır (köy her görüntülendiğinde tembel çalışır).</summary>
    public async Task GorevBildirimleriAsync(int odaId)
    {
        var simdi = saat.GetUtcNow();
        if (!await db.Gorevler.AnyAsync(g => g.OdaId == odaId && !g.Toplandi && !g.Bildirildi && g.Bitis <= simdi)) return;
        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var g in await db.Gorevler.Where(x => x.OdaId == odaId && !x.Toplandi && !x.Bildirildi && x.Bitis <= simdi).ToListAsync())
        {
            g.Bildirildi = true;
            Bildirimler.Ekle(db, g.OyuncuId, "gorev", $"{GorevTanimlari.Bul(g.Kod)?.Ad ?? "Görev"} hazır: ödülünü topla!", simdi);
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    /// <summary>Sezon bitince kabilenin sırası belirlenir, üyelere rozet verilir, yeni sezon başlar.</summary>
    async Task SezonuBitirAsync(Oda oda, int yasayan, DateTimeOffset simdi)
    {
        var puanlar = await Siralama.PuanlarAsync(db);
        var bina = await db.Binalar.Where(b => b.OdaId == oda.Id).SumAsync(b => (int?)b.Seviye) ?? 0;
        var benim = puanlar[oda.Id] = Siralama.Puan(oda.Cag, oda.GelisimPuani, yasayan, oda.OrduGucu, oda.Hazine, bina);   // bekleyen değişiklikleri içeren güncel puan
        var sira = 1 + puanlar.Count(x => x.Key != oda.Id && x.Value > benim);
        db.SezonSonuclari.Add(new SezonSonucu { OdaId = oda.Id, Sezon = oda.Sezon, Sira = sira, ToplamKabile = puanlar.Count, Puan = benim, Zaman = simdi });
        var tur = Siralama.RozetTuru(sira);
        foreach (var uid in await db.Oyuncular.Where(x => x.OdaId == oda.Id).Select(x => x.Id).ToListAsync())
        {
            db.Rozetler.Add(new Rozet { OyuncuId = uid, Sezon = oda.Sezon, Sira = sira, Puan = benim, Tur = tur, KabileAdi = oda.Ad.Length > 60 ? oda.Ad[..60] : oda.Ad, Zaman = simdi });
            Bildirimler.Ekle(db, uid, "sezon", $"Sezon {oda.Sezon} bitti: kabilen {puanlar.Count} kabile arasında {sira}. oldu ({benim} puan). Rozetin hazır!", simdi);
        }
        Yaz(oda.Id, $"Sezon {oda.Sezon} bitti: kabile {puanlar.Count} kabile arasında {sira}. oldu ({benim} puan). Yeni sezon başlıyor.");
        oda.Sezon++;
    }

    /// <summary>Çağ atlama koşulları sağlandığı anda (tarih ya da yıl sonu beklemeden) odanın çağını ilerletir. Her köy bakışında ucuz bir ön elemeyle denenir.</summary>
    /// <summary>Çağ atlama sayaçları o çağın işidir: yeni çağa geçince sıfırlanır (yıl sonunda değil).</summary>
    static void CagSayaclariniSifirla(Oda oda, IEnumerable<Oyuncu> uyeler)
    {
        oda.YilUretimi = 0; oda.YilSavasKaybi = 0; oda.YilGelisimEylemi = 0; oda.YilTakas = 0; oda.YilSavasi = 0;
        foreach (var u in uyeler) u.YilGorev = 0;
    }

    public async Task CagKontrolAsync(int odaId)
    {
        var o0 = await db.Odalar.AsNoTracking().SingleOrDefaultAsync(x => x.Id == odaId);
        if (o0 is null || SonrakiCag(o0) is not { } n0) return;
        if (o0.GelisimPuani < n0.Esik || !n0.Kesifler.All(o0.Kesifler.Contains) || o0.Moral < EnAzMoral) return;   // ucuz ön eleme
        await using var tx = await db.Database.BeginTransactionAsync();
        await KilitleOda(odaId);
        var oda = await db.Odalar.SingleAsync(x => x.Id == odaId);
        if (SonrakiCag(oda) is not { } n) return;
        var simdi = saat.GetUtcNow();
        var iscilar = await db.Oyuncular.Where(x => x.OdaId == odaId && x.Id != oda.SefId && x.Durum != "ata").Select(x => x.YilGorev).ToListAsync();
        var komsu = await db.Odalar.AnyAsync(x => x.Id != odaId);
        var ittifak = await db.Ittifaklar.AnyAsync(x => x.Durum == "aktif" && (x.OdaA == odaId || x.OdaB == odaId));
        if (CagEksikleri(oda, n, iscilar, YilSuresi, simdi, komsu, ittifak).Count > 0) return;
        oda.Cag = n.Kod; oda.SonCagGecisi = simdi;
        CagSayaclariniSifirla(oda, await db.Oyuncular.Where(x => x.OdaId == odaId).ToListAsync());
        Yaz(odaId, $"Kabile yeni bir çağa geçti: {n.Ad}! Köy dönüşüyor, yeni meslekler açıldı.");
        await Bildirimler.OdayaAsync(db, odaId, "cag", $"Kabilen yeni bir çağa geçti: {n.Ad}!", simdi);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    object CagHedefiDto(Oda oda, List<int> iscilar, bool komsuVar, bool ittifakVar, DateTimeOffset simdi)
    {
        if (SonrakiCag(oda) is not { } n) return new { sonraki = (object?)null, hazir = false };
        var sira = Meslekler.CagSirasi(n.Kod);
        var eksik = CagEksikleri(oda, n, iscilar, YilSuresi, simdi, komsuVar, ittifakVar);
        var gh = GorevHedefi(YilSuresi);
        var bekle = oda.SonCagGecisi is { } g && simdi - g < MinCagAraligi ? Math.Ceiling((MinCagAraligi - (simdi - g)).TotalHours) : 0;
        var orduHedef = OrduHedefi(sira);
        return new
        {
            sonraki = new { kod = n.Kod, ad = n.Ad },
            gelisim = new { mevcut = oda.GelisimPuani, hedef = n.Esik },
            kesifler = n.Kesifler.Select(k => new { kod = k, ad = Kesifler.Bul(k)?.Ad ?? k, yapildi = oda.Kesifler.Contains(k) }),
            uretim = new { mevcut = oda.YilUretimi, hedef = UretimHedefi(iscilar.Count, sira, YilSuresi) },
            katilim = new { mevcut = iscilar.Count(x => x >= gh), hedef = KatilimHedefi(iscilar.Count), kisiBasiGorev = gh },
            gelisimEylemi = new { mevcut = oda.YilGelisimEylemi, hedef = GelisimEylemiHedefi(sira) },
            ticaret = new { mevcut = oda.YilTakas, hedef = 1, gerekli = TicaretGerekli(sira, komsuVar) },
            ittifak = new { var = ittifakVar, gerekli = IttifakGerekli(sira, komsuVar) },
            savasOrdu = new { savas = oda.YilSavasi, ordu = oda.OrduGucu, orduHedef, gerekli = SavasOrduGerekli(sira) },
            moral = new { mevcut = oda.Moral, enAz = EnAzMoral },
            bekleme = new { var = bekle > 0 },
            hazir = eksik.Count == 0,
        };
    }

    public static string BinaAdi(string tur) => tur switch
    {
        "ambar" => "Ambar", "av_kulubesi" => "Av kulübesi", "odunluk" => "Odunluk", "sifaci_cadiri" => "Şifacı çadırı",
        "tas_atolyesi" => "Taş atölyesi", "gozcu_kulesi" => "Gözcü kulesi", "kisla" => "Kışla", "elcilik" => "Elçilik çadırı", "sur" => "Sur", _ => tur,
    };

    /// <summary>Çağlar: bir çağa geçmek için gelişim puanı eşiği ve gereken keşifler.</summary>
    public static readonly (string Kod, string Ad, int Esik, string[] Kesifler)[] Caglar =
    [
        ("cag1", "Yontma Taş Çağı", 0, []), ("cag2", "Cilalı Taş Çağı", CagPuani, ["tarim", "evcil"]), ("cag3", "Tunç Çağı", 600, ["tunc"]),
        ("cag4", "Demir Çağı", 1000, ["demir"]), ("cag5", "Antik Çağ", 1500, ["para", "yasa"]), ("cag6", "Orta Çağ", 2100, ["lonca"]),
        ("cag7", "Sanayi Çağı", 2800, ["fabrika"]), ("cag8", "Günümüz", 3600, ["elektrik"]),
    ];

    /// <summary>Çağ atlama koşulları: yıl sonunda hepsi birden sağlanmalı. Topluluk üretmeli, çalışmalı, gelişmeli, ticaret yapmalı ve (Demir Çağı'ndan sonra) savaşmalı ya da güçlü bir ordu kurmalıdır.</summary>
    public const int EnAzMoral = 40, UretimHedefiKisiGun = 12;
    /// <summary>Basılan her asker ordu gücüne bu kadar ekler.</summary>
    public const decimal AskerGucu = 1.5m;
    public const double KatilimOrani = 0.6;
    public static readonly TimeSpan MinCagAraligi = TimeSpan.FromHours(24);

    public static (string Kod, string Ad, int Esik, string[] Kesifler)? SonrakiCag(Oda oda) =>
        Caglar.Where(c => Meslekler.CagSirasi(c.Kod) == Meslekler.CagSirasi(oda.Cag) + 1).Select(c => ((string, string, int, string[])?)c).FirstOrDefault();

    static double YilGunu(TimeSpan yilSuresi) => Math.Max(1, yilSuresi.TotalDays);

    /// <summary>İleri çağlar daha çok üretim ister (her çağda %20 artar).</summary>
    public static decimal UretimHedefi(int iscilar, int hedefCagSirasi, TimeSpan yilSuresi) =>
        Math.Max(1, iscilar) * UretimHedefiKisiGun * (decimal)YilGunu(yilSuresi) * (1m + 0.2m * Math.Max(0, hedefCagSirasi - 2));

    public static int GorevHedefi(TimeSpan yilSuresi) => Math.Max(1, (int)YilGunu(yilSuresi));                      // kişi başı yıllık en az görev
    public static int KatilimHedefi(int iscilar) => (int)Math.Ceiling(Math.Max(1, iscilar) * KatilimOrani);
    public static int GelisimEylemiHedefi(int hedefCagSirasi) => 1 + Math.Max(0, hedefCagSirasi - 2) / 3;
    public static bool TicaretGerekli(int hedefCagSirasi, bool komsuVar) => hedefCagSirasi >= 2 && komsuVar;     // ilk çağ geçişinden itibaren; ticaret için en az bir komşu kabile olmalı
    public static bool IttifakGerekli(int hedefCagSirasi, bool komsuVar) => hedefCagSirasi >= 2 && komsuVar;     // ilk çağ geçişinden itibaren: yıl sonunda en az bir aktif ittifak
    public static bool SavasOrduGerekli(int hedefCagSirasi) => hedefCagSirasi >= 4;
    public static decimal OrduHedefi(int hedefCagSirasi) => 8m * Math.Max(0, hedefCagSirasi - 3);

    /// <summary>Eksik kalan çağ koşullarını (boşsa hepsi tamam) metin olarak döndürür. işçiler: yaşayan, şef olmayan oyuncuların yıllık görev sayıları.</summary>
    public static List<string> CagEksikleri(Oda oda, (string Kod, string Ad, int Esik, string[] Kesifler) n, IReadOnlyList<int> isciGorevleri, TimeSpan yilSuresi, DateTimeOffset simdi, bool komsuVar, bool ittifakVar)
    {
        var eksik = new List<string>(); var sira = Meslekler.CagSirasi(n.Kod);
        if (oda.GelisimPuani < n.Esik) eksik.Add($"gelişim ({oda.GelisimPuani}/{n.Esik})");
        foreach (var k in n.Kesifler.Where(k => !oda.Kesifler.Contains(k))) eksik.Add($"keşif: {Kesifler.Bul(k)?.Ad ?? k}");
        var hedef = UretimHedefi(isciGorevleri.Count, sira, yilSuresi);
        if (oda.YilUretimi < hedef) eksik.Add($"üretim ({oda.YilUretimi:0}/{hedef:0})");
        var gh = GorevHedefi(yilSuresi); var katilan = isciGorevleri.Count(x => x >= gh); var kh = KatilimHedefi(isciGorevleri.Count);
        if (katilan < kh) eksik.Add($"görev katılımı ({katilan}/{kh} kişi, kişi başı en az {gh} görev)");
        var ge = GelisimEylemiHedefi(sira);
        if (oda.YilGelisimEylemi < ge) eksik.Add($"gelişim eylemi: bina yükseltme ya da keşif ({oda.YilGelisimEylemi}/{ge})");
        if (TicaretGerekli(sira, komsuVar) && oda.YilTakas < 1) eksik.Add("ticaret (komşu kabileyle en az 1 takas)");
        if (IttifakGerekli(sira, komsuVar) && !ittifakVar) eksik.Add("ittifak (en az bir komşu kabileyle aktif ittifak)");
        if (SavasOrduGerekli(sira) && oda.YilSavasi < 1 && oda.OrduGucu < OrduHedefi(sira)) eksik.Add($"savaş ya da ordu (en az 1 savaş ya da ordu gücü {OrduHedefi(sira):0})");
        if (oda.Moral < EnAzMoral) eksik.Add($"moral ({oda.Moral:0}/{EnAzMoral})");
        if (oda.SonCagGecisi is { } g && simdi - g < MinCagAraligi) eksik.Add("yeni çağa alışma (kısa bir bekleme)");
        return eksik;
    }

    // ---------- şef: keşif ve yükseltme hedefi (halk oylaması gelene kadar şef seçer) ----------
    async Task<(Sonuc? hata, Oda? oda)> Sef(Guid kim)
    {
        var odaId = await db.Oyuncular.Where(x => x.Id == kim).Select(x => x.OdaId).SingleAsync();
        if (odaId is null) return (Sonuc.Hatali(403, "Bu işlem için odanın şefi olmalısın."), null);
        await KilitleOda(odaId.Value);
        var oda = await db.Odalar.SingleAsync(x => x.Id == odaId);
        return oda.SefId == kim ? (null, oda) : (Sonuc.Hatali(403, "Bu işlem için odanın şefi olmalısın."), null);
    }

    /// <summary>Şefin görev çubuğu yoktur; müzakere toplantısı yapınca diplomasi puanı kendiliğinden işlenir.</summary>
    public async Task<Sonuc> ToplantiAsync(Guid kim)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var (hata, oda) = await Sef(kim);
        if (hata is not null) return hata;
        var simdi = saat.GetUtcNow();
        if (oda!.SonToplanti is { } son && simdi - son < ToplantiBekleme)
            return Sonuc.Hatali(409, $"Bir sonraki toplantı için {Math.Ceiling((ToplantiBekleme - (simdi - son)).TotalMinutes)} dakika beklenmeli.");
        oda.SonToplanti = simdi; oda.DiplomasiPuani += ToplantiPuani;
        Yaz(oda.Id, $"Şef müzakere toplantısı yaptı (+{ToplantiPuani} diplomasi).");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Sonuc.Ok;
    }

    // ---------- ortak görev (oyun verir) ----------
    public const int OrtakSureSaat = 48, OrtakBeklemeSaat = 6;

    /// <summary>Kabileye ortak görevi oyun verir (şef vermez): üyelerin mesleklerinden üretilebilen türler arasında ambarda en az olan seçilir; hedef halka göre belirlenir.
    /// Görev bitince ya da süresi dolunca 6 saat beklenir, sonra yenisi gelir. Köy görünümü yüklenirken tembel çalışır.</summary>
    async Task OrtakGorevOtomatikAsync(int odaId)
    {
        var simdi = saat.GetUtcNow();
        var o = await db.Odalar.AsNoTracking().Where(x => x.Id == odaId).Select(x => new { x.OrtakTur, x.OrtakBitis }).SingleAsync();
        if (o.OrtakTur is not null ? o.OrtakBitis > simdi : o.OrtakBitis > simdi) return;                  // süren görev ya da bekleme var
        await using var tx = await db.Database.BeginTransactionAsync();
        await KilitleOda(odaId);
        var oda = await db.Odalar.SingleAsync(x => x.Id == odaId);
        if (oda.OrtakBitis > simdi) return;
        if (oda.OrtakTur is not null)                                                                         // süresi doldu: kapanır, bekleme başlar
        {
            oda.OrtakBitis = oda.OrtakBitis!.Value.AddHours(OrtakBeklemeSaat); oda.OrtakTur = null; oda.OrtakHedef = 0; oda.OrtakIlerleme = 0;
            await Bildirimler.OdayaAsync(db, odaId, "gorev", "⌛ Ortak görevin süresi doldu; yenisi biraz sonra gelecek.", simdi);
            await db.SaveChangesAsync(); await tx.CommitAsync();
            return;
        }
        var meslekler = await db.Oyuncular.Where(x => x.OdaId == odaId && x.Durum == "yasiyor").Select(x => x.Meslek).ToListAsync();
        var adaylar = meslekler.Select(m => AnlikGorevler.Zincir(m)?.FirstOrDefault()?.OdulTuru).Where(t => t is "yiyecek" or "odun" or "tas" or "ot").Select(t => t!).Distinct().ToList();
        if (adaylar.Count == 0) return;
        decimal Stok(string t) => t switch { "yiyecek" => oda.Yiyecek, "odun" => oda.Odun, "tas" => oda.Tas, _ => oda.Ot };
        var tur = adaylar.OrderBy(Stok).First();
        var hedef = Math.Clamp(meslekler.Count * 3, 6, 60);
        oda.OrtakTur = tur; oda.OrtakHedef = hedef; oda.OrtakIlerleme = 0; oda.OrtakBitis = simdi.AddHours(OrtakSureSaat);
        Yaz(odaId, $"Kabileye ortak görev geldi: {hedef} {OrtakAd(tur)} görevi ({OrtakSureSaat} saat içinde).");
        await Bildirimler.OdayaAsync(db, odaId, "gorev", $"📣 Yeni ortak görev: {OrtakSureSaat} saat içinde birlikte {hedef} {OrtakAd(tur)} görevi tamamlayın!", simdi);
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }

    public static string OrtakAd(string tur) => tur switch { "yiyecek" => "yiyecek", "odun" => "odun", "tas" => "taş", "ot" => "şifalı ot", "kesif" => "keşif", "ordu" => "ordu", _ => tur };

    // ---------- köy görünümü ----------
    public async Task<object?> KoyAsync(Guid kim)
    {
        var o = await db.Oyuncular.AsNoTracking().SingleAsync(x => x.Id == kim);
        if (o.OdaId is not { } odaId) return null;
        await binaOylama.SuresiDolanlariKapatAsync(odaId);
        await OrtakGorevOtomatikAsync(odaId);
        await YilKapanisiAsync(odaId);
        await secim.SuresiDolanlariKapatAsync(odaId);
        await CagKontrolAsync(odaId);
        await GorevBildirimleriAsync(odaId);
        await diplomasi.TakasSuresiAsync(odaId);
        var oda = await db.Odalar.AsNoTracking().SingleAsync(x => x.Id == odaId);
        var binalar = await db.Binalar.AsNoTracking().Where(b => b.OdaId == odaId).ToListAsync();
        var acik = await db.Gorevler.AsNoTracking().Where(g => g.OdaId == odaId && !g.Toplandi)
            .Join(db.Users, g => g.OyuncuId, u => u.Id, (g, u) => new { g.OyuncuId, g.Kod, g.Bitis, g.Bonus, g.MiniOynandi, g.SefVerdi, Ad = u.UserName! }).ToListAsync();
        acik = [.. acik.Where(a => GorevTanimlari.Bul(a.Kod) is not null)];   // katalogdan kalkmış eski görevler ekranı bozmasın
        var uyeler = await db.Oyuncular.AsNoTracking().Where(x => x.OdaId == odaId)
            .Join(db.Users, x => x.Id, u => u.Id, (x, u) => new { x.Id, x.Meslek, x.Ustalik, x.Durum, x.YilGorev, Ad = u.UserName! }).ToListAsync();
        var simdi = saat.GetUtcNow();
        var kullanilan = await db.Gorevler.CountAsync(g => g.OyuncuId == kim && g.Baslangic > simdi - Gun);
        var benim = acik.FirstOrDefault(a => a.OyuncuId == kim);
        var benimUstalik = uyeler.First(x => x.Id == kim).Ustalik; var benimSeviye = Ustalik.Seviye(benimUstalik);
        var haftaOnce = simdi - TimeSpan.FromDays(7);
        var katki = await db.Gorevler.AsNoTracking().Where(g => g.OdaId == odaId && g.Toplandi && g.Bitis > haftaOnce)
            .GroupBy(g => g.OyuncuId).Select(gr => new { Id = gr.Key, Sayi = gr.Count() }).OrderByDescending(x => x.Sayi).Take(5).ToListAsync();
        var cagrilar = new List<object>();
        if (Cagri(oda, uyeler.Count, "yiyecek")) cagrilar.Add(new { tur = "yiyecek", mesaj = "Ambarda yiyecek azaldı! Av, toplama ve çiftçilik görevleri çift ödül veriyor." });
        if (Cagri(oda, uyeler.Count, "odun")) cagrilar.Add(new { tur = "odun", mesaj = "Odun azaldı! Odun görevleri çift ödül veriyor." });
        return new
        {
            oda = new
            {
                yil = oda.Yil, sezon = oda.Sezon, yilBitis = oda.YilBaslangic + YilSuresi, cag = oda.Cag, gelisim = oda.GelisimPuani, gelisimHedef = SonrakiCag(oda)?.Esik ?? oda.GelisimPuani, cagAdi = Caglar.First(c => c.Kod == oda.Cag).Ad, hazine = oda.Hazine,
                yiyecek = oda.Yiyecek, odun = oda.Odun, tas = oda.Tas, ot = oda.Ot, kesifPuani = oda.KesifPuani,
                barinak = oda.Barinak, halk = uyeler.Count, moral = oda.Moral, suru = oda.Suru, ipucu = oda.Ipucu,
                orduGucu = oda.OrduGucu, asker = oda.Asker, silah = oda.Silah, belge = oda.Belge, ortak = oda.OrtakTur is { } ortakTuru && oda.OrtakBitis > saat.GetUtcNow() ? (object)new { tur = ortakTuru, ad = OrtakAd(ortakTuru), hedef = oda.OrtakHedef, ilerleme = oda.OrtakIlerleme, bitis = oda.OrtakBitis } : null, olaylar = OlayTablosu.Where(x => OlayVar(oda, x.Kod)).Select(x => x.Kod).ToArray(), mevsim = Mevsimler.Bul(oda.YilBaslangic, simdi, YilSuresi), mevsimAd = Mevsimler.Ad(Mevsimler.Bul(oda.YilBaslangic, simdi, YilSuresi)), mevsimSimge = Mevsimler.Simge(Mevsimler.Bul(oda.YilBaslangic, simdi, YilSuresi)), mevsimIpucu = Mevsimler.Ipucu(Mevsimler.Bul(oda.YilBaslangic, simdi, YilSuresi)), diplomasi = oda.DiplomasiPuani, toplantiHazir = oda.SonToplanti is null || simdi - oda.SonToplanti >= ToplantiBekleme, toplantiBitis = oda.SonToplanti + ToplantiBekleme, ekipEmriHazir = oda.SonEkipEmri is null || simdi - oda.SonEkipEmri >= EkipEmriBekleme, ekipEmriBitis = oda.SonEkipEmri + EkipEmriBekleme, askerSayisi = uyeler.Count(u => u.Meslek == "asker"),
                yukseltHedefi = oda.YukseltHedefi, benSef = oda.SefId == kim, kesifler = oda.Kesifler,
            },
            secim = await secim.DurumAsync(odaId, kim),
            sonRapor = await db.YilRaporlari.AsNoTracking().Where(r => r.OdaId == odaId).OrderByDescending(r => r.Yil).Select(r => new { yil = r.Yil }).FirstOrDefaultAsync(),
            bildirimSayisi = await db.Bildirimler.CountAsync(b => b.OyuncuId == kim && !b.Okundu),
            cagHedefi = CagHedefiDto(oda, uyeler.Where(u => u.Id != oda.SefId && u.Durum != "ata").Select(u => u.YilGorev).ToList(), await db.Odalar.AnyAsync(x => x.Id != odaId), await db.Ittifaklar.AnyAsync(x => x.Durum == "aktif" && (x.OdaA == odaId || x.OdaB == odaId)), simdi),
            olasiliklar = OlayTablosu.Where(x => x.Yil >= SezonYili(oda.Yil)).Select(x => new { yil = x.Yil, ad = x.Ad, olasilik = (int)(x.Ihtimal * 100) }),
            diplomasi = oda.SefId == kim ? await diplomasi.DurumAsync(oda) : DiplomasiKurallari.Bos(),
            anlik = AnlikGorevler.Durum(o.Meslek, o.AnlikAdim, Mevsimler.Bul(oda.YilBaslangic, simdi, YilSuresi)),
            istekler = yardim.Liste(odaId, kim, o.Meslek),
            casusHedefler = o.Meslek == Meslekler.Casus ? await db.Odalar.AsNoTracking().Where(x => x.Id != odaId).OrderByDescending(x => x.Id).Take(30).Select(x => new { id = x.Id, ad = x.Ad, cag = x.Cag }).ToListAsync<object>() : new List<object>(),
            ben = new
            {
                meslek = o.Meslek, durum = o.Durum,
                evrim = Meslekler.EvrimSecenekleri(o.Meslek, oda.Cag).Select(x => new { kod = x.Kod, ad = x.Ad }).ToArray(),
                ustalik = new { puan = benimUstalik, seviye = benimSeviye, sonraki = Ustalik.Sonraki(benimUstalik), onceki = Ustalik.Esikler[benimSeviye - 1], unvan = Ustalik.Unvan(o.Meslek, benimSeviye), minioyun = MiniOyunlar.Turler.GetValueOrDefault(o.Meslek) },
            },
            cagrilar,
            katki = katki.Select(x => new { ad = uyeler.FirstOrDefault(u => u.Id == x.Id)?.Ad, sayi = x.Sayi }).Where(x => x.ad is not null),
            uyeler = uyeler.Select(u => { var m = Gorunen(u.Meslek, u.Id == kim); return new { ad = u.Ad, meslek = m, durum = u.Durum, seviye = Ustalik.Seviye(u.Ustalik), unvan = Ustalik.Unvan(m, Ustalik.Seviye(u.Ustalik)) }; }),
            meslekler = Meslekler.Katalog.Where(m => m.Cag <= Meslekler.CagSirasi(oda.Cag)).Select(m => new { kod = m.Kod, ad = m.Ad, cag = m.Cag }),
            ekipSecenekleri = oda.SefId != kim ? [] : uyeler.Where(u => u.Meslek != Meslekler.Sef && u.Meslek != Meslekler.Casus).GroupBy(u => u.Meslek).Select(gr => new
            {
                meslek = gr.Key, kisi = gr.Count(),
                gorevler = GorevTanimlari.Mesleginki(gr.Key).Select(g => new
                {
                    kod = g.Kod, ad = g.Ad, saat = g.Saat, seviye = g.Seviye, odul = g.OdulTuru, miktar = g.Odul, bedel = g.BedelTuru, bedelMiktar = g.Bedel, aciklama = g.Aciklama,
                    kilit = g.Kesif is { } kk && !oda.Kesifler.Contains(kk) ? $"{Kesifler.Bul(kk)!.Ad} keşfedilmeli" : g.Kod == "bina_yukselt" && oda.YukseltHedefi is null ? "Önce halk oylamasıyla bina seçilmeli" : null,
                }),
            }).ToList<object>(),
            binaOylamasi = await binaOylama.DurumAsync(odaId, kim),
            kesifOylamasi = await binaOylama.DurumAsync(odaId, kim, "kesif"),
            binalar = GorevTanimlari.BinaTurleri.Select(t => new { tur = t, ad = BinaAdi(t), seviye = Seviye(binalar, t), maks = MaxSeviye }),
            kesifAgaci = Kesifler.Hepsi.Select(k => new { k.Kod, k.Ad, k.Bedel, k.OnKosul, k.Etki, yapildi = oda.Kesifler.Contains(k.Kod) }),
            gorevler = GorevTanimlari.Mesleginki(o.Meslek).Select(g => new
            {
                kod = g.Kod, ad = g.Ad, saat = g.Saat, odul = g.OdulTuru, miktar = g.Odul, bedel = g.BedelTuru, bedelMiktar = g.Bedel, aciklama = g.Aciklama,
                kilit = g.Kesif is { } kk && !oda.Kesifler.Contains(kk) ? $"{Kesifler.Bul(kk)!.Ad} keşfedilmeli" : g.Seviye > benimSeviye ? $"Ustalık {g.Seviye}. seviye gerekir" : g.Kod == "bina_yukselt" && oda.YukseltHedefi is null ? "Önce halk oylamasıyla bina seçilmeli" : null,
                seviye = g.Seviye, cagri = Cagri(oda, uyeler.Count, g.OdulTuru),
            }),
            acikGorev = benim is null ? null : new { benim.Kod, ad = GorevTanimlari.Bul(benim.Kod)!.Ad, bitis = benim.Bitis, hazir = simdi >= benim.Bitis, bonus = benim.Bonus, miniOynandi = benim.MiniOynandi, sefVerdi = benim.SefVerdi },
            kalanHak = Math.Max(0, GunlukHak - kullanilan),
            calisanlar = acik.Select(a => { var gizli = GorevTanimlari.Bul(a.Kod)!.Meslek == Meslekler.Casus; return new { ad = a.Ad, gorev = gizli ? "Dolaşıyor" : GorevTanimlari.Bul(a.Kod)!.Ad, a.Bitis, meslek = gizli ? Meslekler.Cirak : GorevTanimlari.Bul(a.Kod)!.Meslek }; }),
            sunucuSaati = simdi,
        };
    }
}
