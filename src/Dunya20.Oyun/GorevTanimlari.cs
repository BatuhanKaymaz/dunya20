namespace Dunya20.Oyun;

/// <summary>Meslekye özel görev. Ödül ve bedel taban değerlerdir; bina seviyesi, keşif ve moral çarpanı sunucuda uygulanır.</summary>
public record GorevTanimi(string Kod, string Meslek, string Ad, double Saat, string OdulTuru, decimal Odul,
    string? BedelTuru = null, decimal Bedel = 0, string? Kesif = null, string? Bina = null, string Aciklama = "", int Seviye = 1);

public static class GorevTanimlari
{
    public static readonly string[] BinaTurleri = ["ambar", "av_kulubesi", "odunluk", "sifaci_cadiri", "tas_atolyesi", "gozcu_kulesi", "kisla", "elcilik", "sur"];

    public static readonly GorevTanimi[] Hepsi =
    [
        new("kucuk_av", "avci", "Küçük av", 1, "yiyecek", 8, Bina: "av_kulubesi", Aciklama: "Vadide küçük hayvan avla. Sürüyü biraz azaltır."),
        new("meyve", "toplayici", "Meyve ve kök topla", 1, "yiyecek", 7, Aciklama: "Güvenli, az ama düzenli yiyecek."),
        new("tohum_ek", "toplayici", "Tohum ek", 8, "yiyecek", 18, Kesif: "tarim", Aciklama: "Tarlaya tohum ek. Tarım keşfedilince açılır."),
        new("odun_topla", "oduncu", "Odun topla", 1, "odun", 10, Bina: "odunluk", Aciklama: "Ateş ve inşaat için odun."),
        new("ates_nobeti", "oduncu", "Ateş nöbeti", 8, "moral", 1, Aciklama: "Ateşi sabaha kadar bekle; kabilenin morali yükselir."),
        new("cadir_kur", "insaatci", "Çadır ya da ev kur", 4, "barinak", 1, "odun", 20, Aciklama: "Bir kişilik daha barınak."),
        new("bina_yukselt", "insaatci", "Bina yükselt", 8, "bina", 1, Aciklama: "Şefin seçtiği binayı bir seviye yükseltir (odun ve taş harcar)."),
        new("ot_topla", "sifaci", "Şifalı ot topla", 1, "ot", 3, Aciklama: "Şifalı bitkiler; hastalıktan korur."),
        new("tas_kir", "tasusta", "Taş kır", 1, "tas", 6, Aciklama: "İnşaat ve aletler için taş."),
        new("alet_yap", "tasusta", "Alet yap", 4, "kesif", 4, "tas", 4, Bina: "tas_atolyesi", Aciklama: "Keşif puanı kazandırır."),
        new("gozculuk", "izci", "Gözcülük", 2, "ipucu", 0, Bina: "gozcu_kulesi", Aciklama: "Ufku tara; yaklaşan olaylar için ipucu al."),
        new("talim", "asker", "Talim", 4, "ordu", 3, "yiyecek", 2, Bina: "kisla", Aciklama: "Kışlada silah ve savunma talimi yap. Ordunun gücü artar."),
        new("devriye", "asker", "Devriye", 8, "devriye", 2, Bina: "kisla", Aciklama: "Köyün çevresinde nöbet tut: ordu güçlenir, kabilenin morali yükselir."),
        new("tarla_sur", "ciftci", "Tarla sür", 2, "yiyecek", 10, Aciklama: "Tarlayı sür ve tohumu hazırla."),
        new("hasat", "ciftci", "Hasat", 8, "yiyecek", 30, Aciklama: "Olgunlaşan ürünü topla. Tarımın en verimli işi."),
        new("kup_yap", "comlekci", "Küp yap", 4, "yiyecek", 14, "odun", 6, Aciklama: "Pişmiş kil küpler yiyeceği saklar; fırında odun yanar."),
        new("kumas_dokut", "dokumaci", "Kumaş dokut", 4, "moral", 1.5m, "ot", 1, Aciklama: "Giysi ve örtü dokur; kabilenin morali yükselir."),
        new("elcilik", "elci", "Elçilik ziyareti", 4, "diplomasi", 3, Bina: "elcilik", Aciklama: "Komşu kabilelere elçi olarak git; dostluk kazan."),
        new("elci_muzakere", "elci", "Barış görüşmesi", 8, "diplomasi", 5, Bina: "elcilik", Aciklama: "Gerilimi azalt, anlaşma zemini hazırla."),
        new("sefer", "izci", "Sefer", 8, "sefer", 0, Aciklama: "Yeni bölgeleri keşfet. %20 ihtimalle eli boş dönülür."),
        // ---- ileri çağların meslekleri (3. Tunç … 8. Günümüz) ----
        new("maden_kaz", "madenci", "Maden kaz", 2, "tas", 9, Aciklama: "Yeraltından cevher ve taş çıkar."),
        new("cevher_tasi", "madenci", "Cevher taşı", 4, "tas", 18, "odun", 2, Aciklama: "Cevheri ocaktan atölyeye taşı."),
        new("derin_galeri", "madenci", "Derin galeri aç", 8, "tas", 40, "odun", 6, Aciklama: "Derin galeri: uzun ama bol cevher.", Seviye: 2),
        new("tunc_dok", "bronzusta", "Tunç dök", 4, "hazine", 5, "tas", 3, Aciklama: "Bakır ve kalayı kaynaştır; değerli tunç eşya."),
        new("bronz_alet", "bronzusta", "Tunç alet yap", 4, "kesif", 3, "tas", 4, Aciklama: "Daha iyi aletler; keşif puanı."),
        new("bronz_silah", "bronzusta", "Tunç silah dök", 8, "ordu", 6, "tas", 8, Aciklama: "Tunç kılıç ve mızrak ucu; ordu güçlenir.", Seviye: 2),
        new("pazar_kur", "tuccar", "Pazar kur", 2, "hazine", 4, Aciklama: "Köy meydanında pazar yeri."),
        new("kervan_hazirla", "tuccar", "Kervan hazırla", 4, "hazine", 8, "yiyecek", 4, Aciklama: "Komşulara mal götüren kervan."),
        new("uzak_ticaret", "tuccar", "Uzak diyar ticareti", 8, "hazine", 22, "yiyecek", 8, Aciklama: "Uzak ülkelerle büyük ticaret.", Seviye: 2),
        new("kayit_tut", "katip", "Ambar kaydı tut", 2, "kesif", 2, Aciklama: "Ne var ne yok, yazıya dök."),
        new("tablet_yaz", "katip", "Kil tablet yaz", 4, "kesif", 4, Aciklama: "Anlaşmaları ve ölçüleri tablete yaz."),
        new("tarih_yaz", "katip", "Kronik yaz", 8, "moral", 4, Aciklama: "Kabilenin hikâyesi yazıya geçer; moral yükselir.", Seviye: 2),
        new("balik_avla", "denizci", "Açık denizde balık avla", 4, "yiyecek", 20, Aciklama: "Tekneyle açıkta balık."),
        new("tekne_yap", "denizci", "Tekne yap", 8, "hazine", 12, "odun", 10, Aciklama: "Büyük tekne; ticaret yolları açılır.", Seviye: 2),
        new("kiyi_kesfi", "denizci", "Kıyı keşfi", 8, "sefer", 0, Aciklama: "Yeni kıyıları keşfet. %20 ihtimalle eli boş dönülür.", Seviye: 2),
        new("demir_isle", "demirci", "Demir işle", 4, "tas", 14, Aciklama: "Demir cevherini eritip döv."),
        new("demir_arac", "demirci", "Demir alet yap", 4, "kesif", 4, "tas", 5, Aciklama: "Sağlam aletler; keşif puanı."),
        new("demir_kilic", "demirci", "Kılıç dövdür", 8, "ordu", 8, "tas", 10, Aciklama: "Demir kılıçlar; ordu çok güçlenir.", Seviye: 2),
        new("kalkan_yap", "zirhci", "Kalkan yap", 4, "ordu", 4, "odun", 4, Aciklama: "Ahşap demir kaplama kalkan."),
        new("zirh_yap", "zirhci", "Zırh dik", 8, "ordu", 9, "tas", 8, Aciklama: "Metal zırh; savunma gücü.", Seviye: 2),
        new("sur_onar", "zirhci", "Surları onar", 4, "moral", 3, "tas", 6, Bina: "sur", Aciklama: "Sur ve kapıları onar; kabile güvende hisseder."),
        new("ciftlik_yonet", "ciftlikci", "Çiftliği yönet", 8, "yiyecek", 36, Aciklama: "Geniş çiftlik, bol ürün."),
        new("sulama_kanali", "ciftlikci", "Sulama kanalı aç", 4, "yiyecek", 18, "odun", 3, Aciklama: "Su getirilen tarlalar daha verimli."),
        new("surusu_bak", "ciftlikci", "Sürüleri otlat", 4, "yiyecek", 16, Aciklama: "Büyükbaş ve küçükbaş sürüleri."),
        new("kayit_say", "vergici", "Nüfus say", 2, "hazine", 4, Aciklama: "Kimin ne kadar ürettiğini kaydet."),
        new("vergi_topla", "vergici", "Vergi topla", 4, "hazine", 10, Aciklama: "Ürünlerden pay topla."),
        new("hazine_say", "vergici", "Hazineyi say", 8, "hazine", 20, Aciklama: "Büyük sayım ve defter düzeni.", Seviye: 2),
        new("aniti_ciz", "mimar", "Anıt planı çiz", 4, "kesif", 4, Aciklama: "Büyük yapıların planları."),
        new("kamu_bina", "mimar", "Kamu binası yap", 8, "moral", 6, "tas", 12, Aciklama: "Hamam, meydan, tapınak: halk memnun."),
        new("su_kemeri", "mimar", "Yol ve su kemeri", 8, "moral", 5, "tas", 10, Aciklama: "Şehre su ve yol: yaşam kolaylaşır.", Seviye: 2),
        new("dava_gor", "yargic", "Dava gör", 2, "moral", 2, Aciklama: "Anlaşmazlıkları çöz."),
        new("adalet_dagit", "yargic", "Adalet dağıt", 4, "moral", 3, Aciklama: "Halk adalete güvenir."),
        new("yasa_yaz", "yargic", "Yasa yaz", 8, "diplomasi", 6, Aciklama: "Yazılı yasalar komşulara güven verir.", Seviye: 2),
        new("dusun", "filozof", "Düşün ve tartış", 4, "kesif", 4, Aciklama: "Büyük soruların peşinde."),
        new("ogret", "filozof", "Öğrencilere öğret", 4, "moral", 3, Aciklama: "Bilgelik yayılır."),
        new("eser_yaz", "filozof", "Eser yaz", 8, "kesif", 9, Aciklama: "Kalıcı bir eser; keşif puanı.", Seviye: 2),
        new("takas_duzen", "darphaneci", "Piyasayı düzenle", 2, "hazine", 5, Aciklama: "Fiyatları ve ölçüleri denetle."),
        new("sikke_bas", "darphaneci", "Sikke bas", 4, "hazine", 12, "tas", 4, Aciklama: "Resmî para bas."),
        new("gumus_erit", "darphaneci", "Gümüş erit", 8, "hazine", 28, "tas", 8, Aciklama: "Büyük sikke partisi.", Seviye: 2),
        new("lonca_toplantisi", "loncaci", "Lonca toplantısı", 2, "moral", 2, Aciklama: "Zanaatkârlar toplanır, kurallar konuşulur."),
        new("usta_cirak", "loncaci", "Usta-çırak eğit", 4, "kesif", 4, Aciklama: "Bilgi çıraklara geçer."),
        new("urun_denetle", "loncaci", "Ürün denetle", 4, "hazine", 7, Aciklama: "Kalite damgası vurulur."),
        new("sovalye_talimi", "sovalye", "Şövalye talimi", 4, "ordu", 5, "yiyecek", 3, Aciklama: "Atlı talim ve kılıç eğitimi."),
        new("kale_nobeti", "sovalye", "Kale nöbeti", 8, "devriye", 3, Aciklama: "Kaleyi koru: ordu ve moral."),
        new("turnuva", "sovalye", "Turnuva", 8, "moral", 6, "yiyecek", 6, Aciklama: "Şenlik ve savaş sanatı.", Seviye: 2),
        new("kambiyo", "sarraf", "Para değiştir", 2, "hazine", 5, Aciklama: "Farklı paraları değiştir."),
        new("borc_ver", "sarraf", "Borç ver", 4, "hazine", 10, Aciklama: "Faizli borç, kâr getirir."),
        new("kasa_yonet", "sarraf", "Kasayı yönet", 8, "hazine", 25, Aciklama: "Büyük kasa ve emanetler.", Seviye: 2),
        new("vergi_defteri", "vergimemuru", "Vergi defteri tut", 2, "hazine", 4, Aciklama: "Kayıtlar düzenli tutulur."),
        new("osur_topla", "vergimemuru", "Öşür topla", 4, "yiyecek", 15, Aciklama: "Ürünün onda biri ambara."),
        new("hazine_denetle", "vergimemuru", "Hazineyi denetle", 8, "hazine", 22, Aciklama: "Hesaplar kontrol edilir.", Seviye: 2),
        new("parca_uret", "fabrikaci", "Parça üret", 2, "odun", 14, Aciklama: "Seri üretimde parça."),
        new("uretim_bandi", "fabrikaci", "Üretim bandında çalış", 4, "tas", 22, Aciklama: "Bant başında vardiya."),
        new("vardiya", "fabrikaci", "Gece vardiyası", 8, "hazine", 22, Aciklama: "Uzun vardiya, iyi ücret.", Seviye: 2),
        new("kazan_yak", "makinist", "Kazanı yak", 2, "hazine", 6, "odun", 5, Aciklama: "Buhar kazanını besle."),
        new("makine_bakim", "makinist", "Makine bakımı", 4, "moral", 3, Aciklama: "Makineler aksamadan çalışsın."),
        new("lokomotif", "makinist", "Lokomotif sür", 8, "hazine", 24, Aciklama: "Yük ve yolcu taşı.", Seviye: 2),
        new("proje_ciz", "muhendis", "Proje çiz", 4, "kesif", 5, Aciklama: "Yeni makine ve yapı projeleri."),
        new("verim_artir", "muhendis", "Verimi artır", 4, "yiyecek", 20, Aciklama: "Üretim süreçlerini iyileştir."),
        new("demiryolu", "muhendis", "Demiryolu hattı", 8, "moral", 6, "tas", 14, Aciklama: "Hat döşe; her yer yakınlaşır.", Seviye: 2),
        new("mevduat_topla", "banker", "Mevduat topla", 2, "hazine", 5, Aciklama: "Halkın birikimleri bankaya."),
        new("kredi_ver", "banker", "Kredi ver", 4, "hazine", 12, Aciklama: "Girişimlere kredi."),
        new("banka_yonet", "banker", "Bankayı yönet", 8, "hazine", 28, Aciklama: "Banka büyür, faiz gelir.", Seviye: 2),
        new("haber_yaz", "gazeteci", "Haber yaz", 2, "moral", 2, Aciklama: "Köyün haberleri."),
        new("roportaj", "gazeteci", "Röportaj yap", 4, "diplomasi", 3, Aciklama: "Komşu kabilelerle söyleşi."),
        new("arastirma", "gazeteci", "Araştırmacı haber", 8, "kesif", 7, Aciklama: "Derin araştırma; keşif puanı.", Seviye: 2),
        new("enflasyon_izle", "ekonomist", "Enflasyonu izle", 2, "moral", 2, Aciklama: "Fiyatları takip et."),
        new("piyasa_analiz", "ekonomist", "Piyasa analizi", 4, "hazine", 9, Aciklama: "Raporlar hazırla."),
        new("faiz_ayarla", "ekonomist", "Faiz politikasını belirle", 8, "hazine", 24, Aciklama: "Para politikası kararı.", Seviye: 2),
        new("hesap_yonet", "bankaci", "Hesapları yönet", 2, "hazine", 6, Aciklama: "Müşteri hesapları."),
        new("kredi_onay", "bankaci", "Kredileri değerlendir", 4, "hazine", 13, Aciklama: "Risk analizi ve onay."),
        new("mevduat_kampanya", "bankaci", "Mevduat kampanyası", 8, "hazine", 26, Aciklama: "Büyük kampanya.", Seviye: 2),
        new("hisse_al_sat", "borsaci", "Hisse al-sat", 2, "hazine", 7, Aciklama: "Kısa vadeli işlemler."),
        new("portfoy", "borsaci", "Portföy yönet", 4, "hazine", 14, Aciklama: "Çeşitlendirilmiş yatırım."),
        new("kriz_analiz", "borsaci", "Kriz analizi", 8, "kesif", 8, Aciklama: "Piyasa krizlerini incele.", Seviye: 2),
        new("pazarlama", "girisimci", "Pazarlama", 2, "hazine", 5, Aciklama: "Ürünü tanıt."),
        new("yatirim_cek", "girisimci", "Yatırım çek", 4, "hazine", 12, Aciklama: "Yatırımcıları ikna et."),
        new("is_kur", "girisimci", "İş kur", 8, "hazine", 30, Aciklama: "Yeni şirket kur.", Seviye: 2),
        new("defter_tut", "muhasebeci", "Defter tut", 2, "hazine", 4, Aciklama: "Gelir-gider kayıtları."),
        new("bilanco", "muhasebeci", "Bilanço hazırla", 4, "hazine", 11, Aciklama: "Yıllık bilanço."),
        new("mali_denetim", "muhasebeci", "Mali denetim", 8, "moral", 5, Aciklama: "Hesaplar şeffaf olur.", Seviye: 2),
        new("hata_ayikla", "yazilimci", "Hata ayıkla", 2, "kesif", 2, Aciklama: "Sistemdeki hataları bul."),
        new("kod_yaz", "yazilimci", "Kod yaz", 4, "kesif", 5, Aciklama: "Yeni özellikler."),
        new("sistem_kur", "yazilimci", "Sistem kur", 8, "hazine", 22, Aciklama: "Büyük bir yazılım sistemi.", Seviye: 2),
        new("hasta_bak", "doktor", "Hasta bak", 4, "moral", 3, Aciklama: "Hastaları muayene et ve tedavi et."),
        new("asi_kampanya", "doktor", "Aşı kampanyası", 8, "moral", 6, Aciklama: "Salgınlara karşı koruma."),
        new("ameliyat", "doktor", "Ameliyat", 8, "moral", 7, Aciklama: "Zor hastaları iyileştir.", Seviye: 2),
        new("ders_ver", "ogretmen", "Ders ver", 4, "kesif", 4, Aciklama: "Çocuklara ve gençlere ders."),
        new("okuma_yazma", "ogretmen", "Okuma yazma kursu", 4, "moral", 3, Aciklama: "Herkes okur yazar olsun."),
        new("okul_yonet", "ogretmen", "Okulu yönet", 8, "moral", 6, Aciklama: "Okul büyür, bilgi yayılır.", Seviye: 2),
        new("mukellef_danis", "vergiuzmani", "Mükellefe danış", 2, "hazine", 4, Aciklama: "Vergi konusunda yardım."),
        new("vergi_denetle", "vergiuzmani", "Vergiyi denetle", 4, "hazine", 10, Aciklama: "Beyanları incele."),
        new("vergi_plan", "vergiuzmani", "Vergi planı yap", 8, "hazine", 24, Aciklama: "Kabilenin vergi stratejisi.", Seviye: 2),
        // ---- ek görevler: her meslekte günlük işler, uzun işler ve keşif/bedel gerektirenler ----
        new("tuzak_kur", "avci", "Tuzak kur", 4, "yiyecek", 15, "odun", 3, Bina: "av_kulubesi", Aciklama: "Orman kenarına tuzak kur; sürüye az zarar verir."),
        new("buyuk_av", "avci", "Büyük av", 8, "yiyecek", 34, Kesif: "mizrak", Bina: "av_kulubesi", Aciklama: "Taş uçlu mızrakla iri av. Mızrak keşfedilince açılır.", Seviye: 3),
        new("bal_topla", "toplayici", "Bal ve yumurta topla", 2, "yiyecek", 11, Aciklama: "Yaban arısı kovanları ve kuş yuvaları."),
        new("balik_tut", "toplayici", "Balık tut", 4, "yiyecek", 17, "odun", 1, Aciklama: "Dere kıyısında olta ve ağ."),
        new("kutuk_tasi", "oduncu", "Kütük taşı", 4, "odun", 24, Bina: "odunluk", Aciklama: "Kesilen gövdeleri köye sürükle."),
        new("kereste_hazirla", "oduncu", "Kereste hazırla", 8, "odun", 48, Bina: "odunluk", Aciklama: "Gövdeleri tahtaya çevir; uzun ama bol odun.", Seviye: 2),
        new("koyu_onar", "insaatci", "Köyü onar", 2, "moral", 2, "odun", 4, Aciklama: "Yıpranan çadır ve çitleri onar; moral yükselir."),
        new("cit_or", "insaatci", "Çit ör", 4, "moral", 3, "odun", 8, Aciklama: "Köyü hayvanlardan koruyan çit; kabile kendini güvende hisseder."),
        new("yara_sar", "sifaci", "Yara sar", 4, "moral", 3, "ot", 2, Bina: "sifaci_cadiri", Aciklama: "Yaralıları tedavi et; moral yükselir."),
        new("ilac_kaynat", "sifaci", "İlaç kaynat", 8, "moral", 6, "ot", 5, Kesif: "ot", Bina: "sifaci_cadiri", Aciklama: "Şifalı otlar keşfedilince açılır; salgınlara karşı güçlü ilaç.", Seviye: 2),
        new("bitki_arastir", "sifaci", "Bitki araştır", 4, "kesif", 2, "ot", 2, Aciklama: "Yeni bitkileri dene; keşif puanı kazandırır."),
        new("tas_ocagi", "tasusta", "Taş ocağı", 8, "tas", 24, Bina: "tas_atolyesi", Aciklama: "Büyük ocaktan bol taş.", Seviye: 2),
        new("yontma_arastir", "tasusta", "Yontma tekniği araştır", 8, "kesif", 4, "tas", 6, Bina: "tas_atolyesi", Aciklama: "Taş yontmayı geliştir; keşif puanı."),
        new("iz_surme", "izci", "İz sür", 4, "ipucu", 0, Bina: "gozcu_kulesi", Aciklama: "Yabancı ayak izlerini takip et; tehlikeyi erkenden gör."),
        new("av_sahasi", "izci", "Av sahası ara", 2, "ipucu", 0, Aciklama: "Sürülerin gittiği yeri bul."),
        // --- silah ve asker: taş ustası / tunç ustası / demirci silah üretir; komutan silahı harcayıp asker basar ---
        new("tas_silah", "tasusta", "Taş silah yonta", 4, "silah", 5, "tas", 4, Aciklama: "Taş mızrak ve balta ucu yonta; silah stoğu artar. Komutanlar bu silahlarla asker basar."),
        new("bronz_mizrak", "bronzusta", "Tunç mızrak dök", 6, "silah", 9, "tas", 6, Aciklama: "Tunç mızrak ve kılıç; silah stoğu artar."),
        new("silah_dok", "demirci", "Silah dök", 4, "silah", 14, "tas", 8, Aciklama: "Demir kılıç, mızrak ve kalkan üret; silah stoğu artar."),
        new("asker_bas", "komutan", "Asker bas", 4, "asker", 4, "silah", 4, Bina: "kisla", Aciklama: "Halktan gönüllüleri silahlandırıp orduya kat: silah harcar, asker sayısı ve ordu gücü artar."),
        new("komuta_talimi", "komutan", "Birlik talimi", 4, "ordu", 4, "yiyecek", 3, Bina: "kisla", Aciklama: "Askerleri talim ettir; ordu gücü artar.", Seviye: 2),
        new("toplu_asker_bas", "komutan", "Toplu asker bas", 8, "asker", 10, "silah", 10, Bina: "kisla", Aciklama: "Büyük bir toplanma: çok sayıda asker basılır.", Seviye: 3),
        new("seferberlik", "komutan", "Seferberlik ilan et", 12, "asker", 25, "silah", 25, Bina: "kisla", Aciklama: "Kabile seferber olur: en çok asker basan görev.", Seviye: 4),
        new("pazar_dinle", "casus", "Pazarda dinle", 3, "kesif", 4, Aciklama: "Kalabalıkta kulak kabart; duyduklarını kabileye aktar."),
        new("haber_topla", "casus", "Haber topla", 4, "diplomasi", 2.5m, Aciklama: "Gizli kaynaklardan haber topla."),
        new("yol_gozle", "casus", "Yolları gözle", 6, "ipucu", 1, Aciklama: "Yolları izle; kabileyi tehlikelere karşı uyar."),
        new("silah_yap", "asker", "Silah yap", 4, "ordu", 2, "odun", 3, Bina: "kisla", Aciklama: "Sopa, mızrak ve kalkan hazırla; ordu güçlenir."),
        new("savunma_hendegi", "asker", "Savunma hendeği kaz", 8, "ordu", 5, "odun", 6, Bina: "kisla", Aciklama: "Köyün çevresine hendek ve çit; savunma gücü artar.", Seviye: 3),
        new("sulama", "ciftci", "Tarlayı sula", 2, "yiyecek", 8, Aciklama: "Dereden su taşı; verimi artır."),
        new("gubre", "ciftci", "Gübrele", 4, "yiyecek", 15, "ot", 1, Aciklama: "Toprağı güçlendir."),
        new("kil_topla", "comlekci", "Kil topla", 2, "tas", 5, Aciklama: "Dere yatağından kil çıkar."),
        new("gugum_yap", "comlekci", "Güğüm yap", 4, "moral", 2, "odun", 4, Aciklama: "Su ve süt için güğümler; yaşam kolaylaşır."),
        new("ip_egir", "dokumaci", "İp eğir", 2, "moral", 1, Aciklama: "Yün ve liften ip; giysiye hazırlık."),
        new("hali_dokut", "dokumaci", "Halı dokut", 8, "moral", 4, "ot", 3, Aciklama: "Çadırları sıcak ve güzel yapan halı.", Seviye: 2),
        new("hediye_goturme", "elci", "Hediye götür", 2, "diplomasi", 2, "yiyecek", 3, Bina: "elcilik", Aciklama: "Komşu kabileye armağan götür."),
        new("ortak_av", "elci", "Ortak av anlaşması", 8, "diplomasi", 6, "yiyecek", 6, Bina: "elcilik", Aciklama: "Komşularla ortak av sahası ve paylaşım kuralları.", Seviye: 3),
    ];

    public static GorevTanimi? Bul(string? kod) => Hepsi.FirstOrDefault(g => g.Kod == kod);

    /// <summary>Oyuncunun yapabildiği görevler: mesleğinin görevleri; çırak yalnızca meyve toplar.</summary>
    public static IEnumerable<GorevTanimi> Mesleginki(string meslek) =>
        meslek == "cirak" ? Hepsi.Where(g => g.Kod == "meyve") : Hepsi.Where(g => g.Meslek == meslek);
}

/// <summary>Meslek ustalığı: görev yaptıkça puan birikir; seviye ödülü artırır ve yeni görevler açar.</summary>
public static class Ustalik
{
    public static readonly int[] Esikler = [0, 5, 15, 30, 50];
    static readonly string[] Unvanlar = ["Çırak", "Yetenekli", "Usta", "Üstat", "Efsane"];
    public static int Seviye(int puan) { var s = 1; for (var i = 1; i < Esikler.Length; i++) if (puan >= Esikler[i]) s = i + 1; return s; }
    public static int? Sonraki(int puan) { var s = Seviye(puan); return s < Esikler.Length ? Esikler[s] : null; }
    public static int GorevPuani(double saat) => 1 + (int)(saat / 3);
    public static decimal Carpan(int seviye) => 1m + 0.05m * (seviye - 1);
    /// <summary>Bazı mesleklerin kendi rütbe adları vardır (ustalık seviyesine göre).</summary>
    static readonly Dictionary<string, string[]> Rutbeler = new()
    {
        ["komutan"] = ["Onbaşı", "Çavuş", "Yüzbaşı", "Albay", "General"],
        ["demirci"] = ["Çırak Demirci", "Kalfa Demirci", "Usta Demirci", "Başusta Demirci", "Demir Üstadı"],
    };
    public static string Unvan(string meslek, int seviye)
    {
        var i = Math.Min(Math.Max(1, seviye), Unvanlar.Length) - 1;
        if (Rutbeler.TryGetValue(meslek, out var r)) return r[i];
        return $"{Unvanlar[i]} {Dunya20.Veri.Meslekler.Katalog.FirstOrDefault(m => m.Kod == meslek)?.Ad ?? meslek}";
    }
}

/// <summary>Elle oynanan mini oyunlar: meslek → oyun türü. Skor (0–100) görevin ödülüne en çok %25 ekler.</summary>
public static class MiniOyunlar
{
    /// <summary>Meslek → oyun motoru: nisan (çıkan hedefe tıkla), ritim (doğru anda vur), toplama (düşeni yakala). Simgeler istemcide mesleğe göre değişir.</summary>
    public static readonly Dictionary<string, string> Turler = Kur(
        ("nisan", "avci izci asker komutan casus sovalye elci katip yargic filozof gazeteci doktor ogretmen"),
        ("ritim", "oduncu insaatci tasusta comlekci madenci bronzusta demirci zirhci mimar darphaneci loncaci fabrikaci makinist muhendis yazilimci"),
        ("toplama", "toplayici sifaci ciftci dokumaci tuccar denizci ciftlikci vergici vergimemuru vergiuzmani sarraf banker bankaci borsaci ekonomist girisimci muhasebeci"));

    static Dictionary<string, string> Kur(params (string Tur, string Meslekler)[] gruplar)
        => gruplar.SelectMany(g => g.Meslekler.Split(' ').Select(m => (m, g.Tur))).ToDictionary(x => x.m, x => x.Tur);

    public const decimal EnCokBonus = 0.25m;
}

public record KesifTanimi(string Kod, string Ad, int Bedel, string? OnKosul, string Etki);

public static class Kesifler
{
    public static readonly KesifTanimi[] Hepsi =
    [
        new("mizrak", "Taş uçlu mızrak", 15, null, "Av ödülü +%30"),
        new("ot", "Şifalı otlar", 15, null, "Şifalı ot ödülü +%50"),
        new("comlek", "Çömlek", 20, null, "Yiyecek bozulmaz"),
        new("evcil", "Hayvan evcilleştirme", 30, "mizrak", "Sürü hızlı toparlanır"),
        new("tarim", "Tarım", 35, "comlek", "Toplayıcılar tohum ekebilir"),
        new("kerpic", "Kerpiç ev", 25, "tarim", "Barınak +%50"),
        // ---- ileri çağlar: her biri sonraki çağın kapısını açar ----
        new("maden", "Madencilik", 20, "kerpic", "Madenci mesleği için zemin"),
        new("tunc", "Tunç dökümü", 25, "maden", "Tunç Çağı'na geçiş koşulu"),
        new("yazi", "Yazı", 22, "tunc", "Katipler kayıt tutar; para ve yasanın ön koşulu"),
        new("demir", "Demir işleme", 30, "tunc", "Demir Çağı'na geçiş koşulu"),
        new("sur", "Surlar", 27, "demir", "Güçlü surlar; kale için ön koşul (sur binası ilk çağdan beri yapılabilir)"),
        new("para", "Para", 35, "yazi", "Resmî para; Antik Çağ koşulu"),
        new("yasa", "Yasalar", 30, "yazi", "Yazılı yasalar; Antik Çağ koşulu"),
        new("lonca", "Lonca düzeni", 40, "para", "Zanaatkâr örgütü; Orta Çağ koşulu"),
        new("kale", "Kale", 40, "sur", "Şövalyelerin kalesi"),
        new("buhar", "Buhar makinesi", 50, "lonca", "Sanayinin başlangıcı"),
        new("fabrika", "Fabrika", 50, "buhar", "Sanayi Çağı koşulu"),
        new("elektrik", "Elektrik", 60, "fabrika", "Günümüz koşulu"),
        new("bilgisayar", "Bilgisayar", 75, "elektrik", "Bilgi çağı"),
    ];
    public static KesifTanimi? Bul(string? kod) => Hepsi.FirstOrDefault(k => k.Kod == kod);
}

/// <summary>Şans gerektiren görevler (sefer) için; testte belirlenebilir.</summary>
public interface IRastgele { double Sonraki(); }
public sealed class SistemRastgele : IRastgele { public double Sonraki() => Random.Shared.NextDouble(); }
