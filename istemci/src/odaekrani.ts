import { al, gonder, MESLEKLER, type Oda } from "./api";
import { alanOyna, type AnlikGorev } from "./alanoyunu";
import { avatar } from "./gorunum";
import { miniOyun } from "./minioyun";
import { sikayetEt } from "./yonetim";
import { gorevDefteri } from "./gorevdefteri";
import { sahaGorevi } from "./sahagorevi";
import { dunyaHaritasiAc } from "./dunyaharitasi";
import { geriSayim, gorevPaneli, odulYaz, sure, type Koy, type Takas } from "./gorevler";
import { h } from "./h";
import { Koy3D } from "./koy3d";
import type { Ses } from "./ses";
import type { Sohbet } from "./sohbet";

const CAG_ADI: Record<string, string> = { cag1: "Yontma Taş Çağı", cag2: "Cilalı Taş Çağı", cag3: "Tunç Çağı", cag4: "Demir Çağı", cag5: "Antik Çağ", cag6: "Orta Çağ", cag7: "Sanayi Çağı", cag8: "Günümüz" };
const ETKI: Record<string, string> = {
  sur: "Köyü çevreler; savaşta savunmayı her seviyede +%15 güçlendirir. Görünümü çağa göre değişir: taş set, kerpiç, tuğla, taş sur, mermer, kale, tuğla-demir, beton. Zırhçılar onarır.",
  ambar: "Saklanan yiyeceği korur; her seviye ambar gücünü artırır.", av_kulubesi: "Av görevlerinin ödülü her seviyede +%10.",
  odunluk: "Odun görevlerinin ödülü her seviyede +%10.", sifaci_cadiri: "Şifacıların çadırı; yaralıların iyileşmesi hızlanır.",
  tas_atolyesi: "Alet yapımının keşif puanı her seviyede +%10.", gozcu_kulesi: "Seferlerin riskini azaltır, baskında savunma sağlar.", elcilik: "Şef ve elçilerin çalıştığı çadır; diplomasi görevlerinin ödülü her seviyede +%10.", kisla: "Askerlerin talim yeri; talim ve devriye ödülü her seviyede +%10. Savaş gücünü belirler.",
};
type Bildirim = { id: number; tur: string; metin: string; zaman: string; okundu: boolean };
type Cekmece = "gorev" | "bina" | "sohbet" | "genel" | "ses" | "kabile" | "kesif" | "sef" | "ekip" | "diplo" | "bildirim";
const RAY: [Cekmece, string, string][] = [["gorev", "📋", "Görevler"], ["bina", "🏗", "Binalar"], ["sohbet", "💬", "Sohbet"], ["genel", "🌍", "Genel"], ["ses", "🎙", "Ses"], ["kabile", "👥", "Kabile"], ["kesif", "✨", "Keşif"], ["sef", "⚙", "Şef"]];

/** Kaydırmasız, tam ekran oyun: 3D köy sahnesi ve üzerinde yüzen paneller. Bir kez kurulur, durum geldikçe güncellenir. */
export class OdaEkrani {
  readonly kok = h("div", { sinif: "oyun" });
  private sahne: Koy3D;
  private ust = h("div", { sinif: "hud-ust" });
  private kart = h("div", { sinif: "hud-gorev" });
  private bina = h("div", { sinif: "hud-bina", hidden: true, "aria-live": "polite" });
  private cekmece = h("aside", { sinif: "cekmece", hidden: true });
  private icerik = h("div", { sinif: "cekmece-ic" });
  private rayDugme = new Map<Cekmece, HTMLButtonElement>();
  private sefYazi: HTMLElement | null = null;
  private ustKapali = false;
  private sonBildirim = -1;
  private raporGosteriliyor = false;
  private bildirimler: Bildirim[] = [];
  private hata = h("p", { sinif: "hata", role: "alert" });
  private acik: Cekmece | null = null;
  private ekipSecim: Record<string, string> = {};
  private secili: string | null = null;
  private o: Oda | null = null;
  private k: Koy | null = null;

  constructor(private kimlik: string, private sohbet: Sohbet, private ses: Ses, private yenile: () => Promise<void>, private odadanCik: () => void, private cikis: () => void, private anaSayfayaDon: () => void) {
    this.sahne = new Koy3D((tur) => { this.secili = tur; this.binaYaz(); });
    const rayEl = h("nav", { sinif: "hud-ray", "aria-label": "Paneller" }, ...RAY.map(([k, simge, ad]) => {
      const yazi = h("small", null, ad), d = h("button", { sinif: "ray-dugme", title: ad, "aria-label": ad, onclick: () => this.ac(this.acik === k ? null : k) }, h("span", null, simge), yazi, h("i", { sinif: "nokta" }));
      if (k === "sef") this.sefYazi = yazi;
      this.rayDugme.set(k, d); return d;
    }));
    rayEl.append(h("button", { sinif: "ray-dugme", title: "Dünya haritası", "aria-label": "Dünya haritası", onclick: () => void dunyaHaritasiAc(this.kok, this.o?.ad ?? "Köyüm", this.k?.oda.cag ?? "cag1", (id) => void this.kabileDurumu(id)) }, h("span", null, "🧭"), h("small", null, "Harita")));
    this.sohbet.okunmamisDegisti = () => this.noktaYaz();
    this.sohbet.yoneticiMesaji = (m) => { this.bildir(m); void this.yenile(); };   // yönetici bildirimi anında görünür, zil sayısı güncellenir
    const kapat = h("button", { sinif: "kapat", "aria-label": "Paneli kapat", onclick: () => this.ac(null) }, "✕");
    this.cekmece.append(kapat, this.icerik);
    this.kok.append(this.sahne.kok, this.ust, this.kart, this.bina, rayEl, this.cekmece);
    // sağdaki düğme sütunu üst çubuğun gerçek yüksekliğinin altından başlar
    new ResizeObserver(() => { const alt = `${this.ust.offsetTop + this.ust.offsetHeight + 12}px`; this.kok.style.setProperty("--ust-alt", alt); document.documentElement.style.setProperty("--ust-alt", alt); }).observe(this.ust);   // ❓ düğmesi de üst çubuğun altına yerleşir
  }

  /** Okunmamış sohbet mesajı olan düğmede kırmızı nokta; o pencere açıksa mesajlar okunmuş sayılır. */
  private noktaYaz() {
    if (this.acik === "sohbet") this.sohbet.okunmamis.kabile = 0;
    if (this.acik === "genel") this.sohbet.okunmamis.genel = 0;
    this.rayDugme.get("sohbet")?.querySelector(".nokta")?.classList.toggle("var", this.sohbet.okunmamis.kabile > 0);
    this.rayDugme.get("genel")?.querySelector(".nokta")?.classList.toggle("var", this.sohbet.okunmamis.genel > 0);
  }

  private ac(k: Cekmece | null) {
    this.acik = k;
    this.noktaYaz();
    this.cekmece.hidden = k === null;
    this.rayDugme.forEach((d, ad) => d.classList.toggle("secili", ad === k));
    this.doldur();
  }

  private yazıyor() { const a = document.activeElement; return (a instanceof HTMLInputElement || a instanceof HTMLSelectElement) && this.cekmece.contains(a); }

  private doldur() {
    const o = this.o, k = this.k;
    if (!o || !this.acik) return;
    if (this.acik === "sohbet") this.icerik.replaceChildren(this.sohbet.kok);
    else if (this.acik === "genel") this.icerik.replaceChildren(this.sohbet.genelKok);
    else if (this.acik === "ses") this.icerik.replaceChildren(this.ses.kok);
    else if (this.acik === "gorev") this.icerik.replaceChildren(k ? gorevPaneli(k, this.hata, this.yenile, () => this.ac("ekip"), (tur) => void this.mini(tur), (g) => void this.anlik(g), (id) => void this.anlik(null, "istek:" + id), (id) => void this.anlik(null, "sizma:" + id), () => this.defterAc(), () => this.ortakGorevDialogu()) : h("p", { sinif: "not" }, "Köy durumu yüklenemedi."), this.hata);
    else if (this.acik === "bina") this.icerik.replaceChildren(k ? this.binalar(k) : h("p", { sinif: "not" }, "Köy durumu yüklenemedi."), this.hata);
    else if (this.acik === "kabile") this.icerik.replaceChildren(...this.kabile(o), this.hata);
    else if (this.acik === "bildirim") this.icerik.replaceChildren(this.bildirimPaneli(), this.hata);
    else if (this.acik === "diplo") this.icerik.replaceChildren(k ? this.diplomasi(k) : h("p"), this.hata);
    else if (this.acik === "ekip") this.icerik.replaceChildren(k ? this.ekip(k) : h("p"), this.hata);
    else if (this.acik === "kesif") this.icerik.replaceChildren(k ? this.kesif(k) : h("p"), this.hata);
    else this.icerik.replaceChildren(...this.sef(o), this.hata);
  }

  private async islem(yol: string, govde?: unknown) {
    const once = this.k?.oda, onceSeviye = this.k?.ben.ustalik.seviye;
    const r = await gonder(yol, govde);
    this.hata.textContent = r.ok ? "" : r.veri?.hata ?? "Yapılamadı.";
    await this.yenile();
    if (r.ok && yol === "/api/gorev/topla" && once && this.k) this.odulBildir(once, onceSeviye ?? 1);
  }

  private bildir(metin: string) {
    const t = h("div", { sinif: "toast", role: "status" }, metin);
    this.kok.append(t); setTimeout(() => t.remove(), 4000);
  }

  private static readonly SIMGE: Record<string, string> = { ittifak: "🤝", takas: "🔁", savas: "⚔", cag: "🏁", gorev: "📋", oylama: "🗳", yasam: "👻", yil: "📅", sef: "⭐" };

  /// <summary>Bildirim listesi; açılınca okunmuş sayılır.</summary>
  private bildirimPaneli(): HTMLElement {
    void (async () => {
      const r = await al<{ okunmamis: number; liste: Bildirim[] }>("/api/bildirimler");
      if (r.ok && r.veri) {
        const yeni = r.veri.okunmamis > 0;
        this.bildirimler = r.veri.liste;
        if (this.acik === "bildirim") this.icerik.replaceChildren(this.bildirimPaneli2(), this.hata);
        if (yeni) { await gonder("/api/bildirimler/oku"); await this.yenile(); }
      }
    })();
    return this.bildirimPaneli2();
  }

  private bildirimPaneli2(): HTMLElement {
    const izin = "Notification" in window && Notification.permission === "default"
      ? h("button", { sinif: "kucuk ikincil", onclick: async () => { await Notification.requestPermission(); this.doldur(); } }, "🔔 Masaüstü bildirimlerini aç") : null;
    return h("div", { style: "display:grid;gap:10px" }, h("h2", null, "Bildirimler"), izin,
      this.bildirimler.length ? h("ul", { sinif: "liste" }, ...this.bildirimler.map((b) => h("li", { sinif: b.okundu ? "" : "bulundu" },
        h("span", { sinif: "kim" }, (OdaEkrani.SIMGE[b.tur] ?? "🔔") + " ", h("span", null, b.metin, h("br"), h("small", { sinif: "not" }, new Date(b.zaman).toLocaleString("tr-TR", { day: "2-digit", month: "2-digit", hour: "2-digit", minute: "2-digit" })))))))
        : h("p", { sinif: "not" }, "Henüz bildirimin yok."));
  }

  /// <summary>Yeni bildirim geldiğinde sekme gizliyse tarayıcı bildirimi gösterir.</summary>
  private async masaustuBildirimi(sayi: number) {
    if (this.sonBildirim >= 0 && sayi > this.sonBildirim && document.hidden && "Notification" in window && Notification.permission === "granted") {
      const r = await al<{ liste: { metin: string }[] }>("/api/bildirimler");
      const son = r.veri?.liste?.[0]?.metin; if (son) new Notification("DÜNYA 2.0", { body: son });
    }
    this.sonBildirim = sayi;
  }

  /// <summary>Yeni bir yıl kapandıysa (ve bu oyuncu henüz görmediyse) yıl sonu raporunu pencerede gösterir.</summary>
  private async yilRaporu(yil: number, odaAdi: string) {
    const anahtar = `dunya20-rapor:${this.kimlik}:${odaAdi}`;
    if (this.raporGosteriliyor || Number(localStorage.getItem(anahtar) ?? 0) >= yil) return;
    this.raporGosteriliyor = true;
    const r = await al<{ yil: number; uretim: number; yiyecekTuketim: number; odunTuketim: number; bozulan: number; olen: number; dogan: number; moralOnce: number; moralSonra: number; kitlik: boolean; olaylar: string | null; cagNotu: string | null }>("/api/yil-raporu");
    if (!r.ok || !r.veri) { this.raporGosteriliyor = false; return; }
    const v = r.veri, d = Math.round(v.moralSonra - v.moralOnce);
    const kapat = () => { localStorage.setItem(anahtar, String(v.yil)); perde.remove(); this.raporGosteriliyor = false; };
    const sat = (a: string, b: string | number) => h("li", null, h("span", { sinif: "kim" }, a), h("b", null, b));
    const kutu = h("div", { sinif: "mini-kutu", role: "dialog", "aria-modal": "true", "aria-label": `${v.yil}. yıl raporu` },
      h("h2", null, `📅 ${v.yil}. yıl raporu`), v.kitlik ? h("p", { sinif: "cagri" }, "⚠ Kıtlık yaşandı!") : null,
      h("ul", { sinif: "liste" }, sat("Üretim (görev değeri)", Math.floor(v.uretim)), sat("Yenen yiyecek", Math.floor(v.yiyecekTuketim)), sat("Yanan odun", Math.floor(v.odunTuketim)),
        v.bozulan > 0 ? sat("Bozulan yiyecek (çömlek yok)", Math.floor(v.bozulan)) : null, sat("Ölen / doğan", `${v.olen} / ${v.dogan}`), sat("Moral", `${Math.round(v.moralOnce)} → ${Math.round(v.moralSonra)} (${d >= 0 ? "+" : ""}${d})`),
        v.olaylar ? sat("Yılın olayı", v.olaylar) : null),
      v.cagNotu ? h("p", { sinif: "bilgi" }, "🏁 " + v.cagNotu) : null, h("button", { onclick: kapat }, "Tamam"));
    const perde = h("div", { sinif: "mini-perde", onclick: (e) => { if (e.target === perde) kapat(); } }, kutu);
    document.body.append(perde);
  }

  private guncelleUstDugme() { const d = this.ust.querySelector(".ust-toggle"); if (d) { d.textContent = this.ustKapali ? "▾" : "▴"; d.setAttribute("aria-label", this.ustKapali ? "Üst çubuğu aç" : "Üst çubuğu küçült"); } }

  /// <summary>Anlık görev: bekleme yok; pencerede karakter oynanır, bitince ödül hemen ambara girer.</summary>
  /** Şefin ortak görevi: tür ve hedef seçilir; kabile birlikte tamamlarsa ödül alır (48 saat süre). */
  private ortakGorevDialogu() {
    const k = this.k; if (!k) return;
    const TURLER: [string, string][] = [["yiyecek", "🍖 Yiyecek (avcı, toplayıcı, çiftçi)"], ["odun", "🪵 Odun (oduncu, inşaatçı)"], ["tas", "🪨 Taş (taş ustası, madenci)"], ["ot", "🌿 Şifalı ot (şifacı)"], ["kesif", "✨ Keşif (izci)"], ["ordu", "⚔ Ordu (asker)"]];
    const tur = h("select", { "aria-label": "Görev türü" }, ...TURLER.map(([v, ad]) => h("option", { value: v }, ad)));
    const hedef = h("select", { "aria-label": "Hedef" }, ...[10, 25, 50, 100].map((n) => h("option", { value: String(n) }, `${n} görev`)));
    const kapat = () => perde.remove();
    const kutu = h("div", { sinif: "mini-kutu", role: "dialog", "aria-modal": "true", "aria-label": "Ortak görev" }, h("h2", null, "🎯 Ortak görev ver"),
      h("p", { sinif: "not" }, "Seçtiğin türde ödül veren anlık görevleri herkes tamamladıkça ortak çubuk dolar. 48 saat içinde dolarsa kabile hedefin iki katı kadar ödül ve moral kazanır."),
      k.oda.ortak ? h("p", null, `Şu an: ${k.oda.ortak.hedef} ${k.oda.ortak.ad} görevi (${k.oda.ortak.ilerleme} yapıldı)`) : h("div", { style: "display:grid;gap:8px" }, tur, hedef),
      k.oda.ortak ? h("button", { sinif: "ikincil", onclick: async () => { kapat(); await this.islem("/api/sef/ortak-gorev/iptal"); } }, "Görevi iptal et")
        : h("button", { onclick: async () => { kapat(); await this.islem("/api/sef/ortak-gorev", { tur: (tur as HTMLSelectElement).value, hedef: Number((hedef as HTMLSelectElement).value) }); } }, "Görevi ver"),
      h("button", { sinif: "ikincil kucuk", onclick: kapat }, "Kapat"));
    const perde = h("div", { sinif: "mini-perde", onclick: (e) => { if (e.target === perde) kapat(); } }, kutu);
    document.body.append(perde);
  }

  /** Büyük görev penceresi (MMO görev defteri). */
  private defterAc(kategori = "anlik") {
    const k = this.k; if (!k) return;
    this.kok.querySelector(".defter-perde")?.remove();
    const kapat = () => perde.remove();
    const perde = gorevDefteri(k, this.hata, {
      anlikAc: (g) => void this.anlik(g), istekAc: (id) => void this.anlik(null, "istek:" + id), sizmaAc: (id) => void this.anlik(null, "sizma:" + id), ekipAc: () => this.ac("ekip"),
      yenile: async (kat) => { await this.yenile(); this.defterAc(kat); },
    }, kapat, kategori);
    this.kok.append(perde);
  }

  private async anlik(g: AnlikGorev | null, kod = g?.kod ?? "") {
    const b = await gonder("/api/anlik/basla", { kod });
    if (!b.ok) { this.hata.textContent = b.veri?.hata ?? "Görev başlatılamadı."; return; }
    this.ac(null); this.kok.querySelector(".defter-perde")?.remove();
    const skor = await sahaGorevi(this.sahne, (b.veri.gorev ?? g) as AnlikGorev, this.kimlik, this.k?.ben.meslek ?? "cirak", this.k?.oda.cag ?? "cag1");   // yardım isteklerinde oyunun tanımı sunucudan gelir
    if (skor === null) return;
    const once = { ...this.k!.oda }, seviye = this.k!.ben.ustalik.seviye;
    const r = await gonder("/api/anlik/bitir", { token: b.veri.token, skor });
    if (!r.ok) { this.hata.textContent = r.veri?.hata ?? "Ödül alınamadı."; return; }
    this.hata.textContent = r.veri.basari ? "" : "Görev başarılı sayılmadı (en az 50 skor gerekir): aynı görevi yeniden dene.";
    await this.yenile();
    this.odulBildir(once, seviye);
    if (r.veri.basari && r.veri.sonraki) { const t = h("div", { sinif: "toast", role: "status" }, `${r.veri.turTamam ? "🎉 Zincir tamam! " : "✅ "}Sıradaki görev: ${r.veri.sonraki}`); this.kok.append(t); setTimeout(() => t.remove(), 3800); }
  }

  private async mini(tur: string) {
    const skor = await miniOyun(tur, this.k?.ben.meslek ?? "");
    if (skor !== null) await this.islem("/api/gorev/mini", { skor });
  }

  /** Ödül toplanınca ambardaki artışı ve seviye atlamayı kısa bir bildirimle gösterir. */
  private odulBildir(once: Koy["oda"], onceSeviye: number) {
    const o = this.k!.oda, parca: string[] = [];
    const fark = (ad: string, simge: string, y: number, e: number) => { const d = Math.round(y - e); if (d > 0) parca.push(`+${d} ${simge}`); };
    fark("yiyecek", "🍖", o.yiyecek, once.yiyecek); fark("odun", "🪵", o.odun, once.odun); fark("tas", "🪨", o.tas, once.tas); fark("ot", "🌿", o.ot, once.ot); fark("kesif", "✨", o.kesifPuani, once.kesifPuani);
    fark("belge", "📜", o.belge, once.belge); fark("moral", "🙂", o.moral, once.moral); fark("ordu", "⚔", o.orduGucu, once.orduGucu); fark("dip", "🕊", o.diplomasi, once.diplomasi);
    const u = this.k!.ben.ustalik;
    if (u.seviye > onceSeviye) parca.push(`🎉 ${u.unvan}!`);
    if (!parca.length) return;
    const t = h("div", { sinif: "toast", role: "status" }, parca.join("  "));
    this.kok.append(t); setTimeout(() => t.remove(), 3200);
  }

  private binaYaz() {
    const b = this.k?.binalar.find((x) => x.tur === this.secili);
    this.bina.hidden = !b;
    if (!b || !this.k) return;
    const hedef = this.k.oda.yukseltHedefi === b.tur;
    this.bina.replaceChildren(h("button", { sinif: "kapat", "aria-label": "Kapat", onclick: () => { this.secili = null; this.binaYaz(); } }, "✕"),
      h("b", null, `${b.ad} · ${b.seviye ? `${b.seviye}. seviye` : "henüz kurulmadı"}`), h("p", { sinif: "not" }, ETKI[b.tur] ?? ""),
      b.seviye >= b.maks ? h("p", { sinif: "bilgi" }, "En üst seviyede.")
        : hedef ? h("p", { sinif: "bilgi" }, "Halk bunu seçti: inşaatçılara görev düştü.")
        : h("button", { sinif: "kucuk ikincil", onclick: () => this.ac("bina") }, "Hangi bina yapılacak? Oylamaya git"));
  }

  // ---------- paneller ----------
  /** Bina oylaması: şef ya da inşaatçı açar, halk oy verir, kazanan inşaatçılara emir olur. */
  private binalar(k: Koy): HTMLElement {
    const o = k.oda, v = k.binaOylamasi, ben = k.uyeler.find((u) => u.ad === this.kimlik);
    const acabilir = o.benSef || ben?.meslek === "insaatci";
    const fark = new Date(k.sunucuSaati).getTime() - Date.now();
    const bolum: (HTMLElement | false | null)[] = [h("h2", null, "Binalar"), h("p", { sinif: "not" }, "Hangi binanın kurulacağına ya da yükseltileceğine halk oy verir. Kazanan bina inşaatçılara emir olur.")];
    if (o.benSef && !o.yukseltHedefi) {
      const sec = h("select", { "aria-label": "Bina" }, ...k.binalar.filter((b) => b.seviye < b.maks).map((b) => h("option", { value: b.tur }, `${b.ad} (${b.seviye ? b.seviye + ". seviye" : "kurulmadı"})`)));
      bolum.push(h("div", { sinif: "emir" }, h("b", null, "⚡ Şef emri (oylamasız)"), h("p", { sinif: "not" }, "Beklemek istemezsen bir binayı doğrudan onaylayabilirsin; açık anket varsa iptal olur."), sec,
        h("button", { sinif: "kucuk", onclick: () => this.islem("/api/bina-oylama/dogrudan", { tur: (sec as HTMLSelectElement).value }) }, "🏗 Hemen onayla")));
    }
    if (o.yukseltHedefi) {
      const ad = k.binalar.find((b) => b.tur === o.yukseltHedefi)?.ad ?? "";
      bolum.push(h("div", { sinif: "emir" }, h("b", null, `Emir: ${ad}`), h("p", { sinif: "not" }, "Halk seçti. İnşaatçılar “Bina yükselt” görevini yapınca bina yükselir; sonra yeni oylama açılır."),
        ben?.meslek === "insaatci" && h("button", { sinif: "kucuk", onclick: () => this.ac("gorev") }, "Görevlerime git")));
    } else if (v?.acik) {
      bolum.push(h("p", { sinif: "bilgi" }, "Oylama açık · kalan: ", h("b", { "data-bitis": v.kapanis, "data-fark": String(fark) }, "")),
        h("ul", { sinif: "liste" }, ...v.secenekler.map((s) => h("li", { sinif: v.benimOyum === s.tur ? "bulundu" : "" },
          h("span", { sinif: "kim" }, h("span", null, s.ad, h("br"), h("small", { sinif: "not" }, s.seviye ? `${s.seviye}. seviye` : "kurulmadı"))),
          v.benimOyum ? h("small", { sinif: "not" }, `${s.oy ?? 0} oy${v.benimOyum === s.tur ? " · senin oyun" : ""}`)
            : h("button", { sinif: "kucuk", onclick: () => this.islem("/api/bina-oylama/oy", { tur: s.tur }) }, "Oy ver")))),
        o.benSef && h("button", { sinif: "ikincil kucuk", onclick: () => this.islem("/api/bina-oylama/kapat") }, "Oylamayı şimdi kapat"));
    } else {
      bolum.push(v && !v.sonuc ? h("p", { sinif: "not" }, "Son oylamada oy çıkmadı.") : null,
        acabilir ? h("button", { onclick: () => this.islem("/api/bina-oylama/ac") }, "Bina oylaması aç") : h("p", { sinif: "not" }, "Oylamayı şef ya da inşaatçı açar."));
    }
    bolum.push(h("h3", null, "Köyün binaları"), h("ul", { sinif: "liste" }, ...k.binalar.map((b) => h("li", null, h("span", { sinif: "kim" }, b.ad), h("small", { sinif: "not" }, b.seviye ? "★".repeat(b.seviye) : "kurulmadı")))));
    return h("div", { style: "display:grid;gap:12px" }, ...bolum.filter((x): x is HTMLElement => !!x));
  }

  private kabile(o: Oda): HTMLElement[] {
    const sef = o.benSef;
    const uye = (u: Oda["uyeler"][number]) => {
      const secim = h("select", { "aria-label": u.ad + " mesleği" }, ...(this.k?.meslekler ?? Object.keys(MESLEKLER).filter((kk) => kk !== "cirak").map((kod) => ({ kod, ad: MESLEKLER[kod]! }))).map((m) => h("option", { value: m.kod, selected: m.kod === (u.meslek === "cirak" ? u.tercih : u.meslek) }, m.ad)));
      return h("li", null, h("span", { sinif: "kim" }, avatar(u.ad), "@" + u.ad, h("small", { sinif: "not" }, u.sef ? "⭐ şef · " : "", (["sef", "cirak"].includes(u.meslek) ? undefined : this.k?.uyeler.find((x) => x.ad === u.ad)?.unvan) ?? MESLEKLER[u.meslek] ?? u.meslek, u.susturuldu ? " · susturuldu" : "", { ata: " · 👻 ata ruhu", hasta: " · 🤒 hasta" }[this.k?.uyeler.find((x) => x.ad === u.ad)?.durum ?? ""] ?? "", u.tercih && u.meslek === "cirak" ? ` · tercih: ${MESLEKLER[u.tercih]}` : "")),
        u.ad !== this.kimlik && h("button", { sinif: "kucuk ikincil", title: "Yöneticilere şikâyet et", onclick: () => void sikayetEt(u.ad) }, "⚑ Şikâyet"),
        sef && !u.sef && h("span", { sinif: "sefsatir" }, secim, h("button", { sinif: "kucuk", onclick: () => this.islem("/api/sef/meslek", { hedef: u.ad, meslek: (secim as HTMLSelectElement).value }) }, "Ver"),
          !u.sef && h("button", { sinif: "kucuk ikincil", onclick: () => this.islem("/api/sef/sustur", { hedef: u.ad, sustur: !u.susturuldu }) }, u.susturuldu ? "Sesini aç" : "Sustur"),
          !u.sef && h("button", { sinif: "kucuk ikincil", onclick: () => this.islem("/api/sef/cikar", { hedef: u.ad }) }, "Çıkar")));
    };
    return [h("h2", null, `Kabile (${o.uyeler.length}/${o.sinir})`), ...(o.benSef && (this.k?.oda.belge ?? 0) > 0 ? [this.belgeKutusu()] : []), ...(o.benSef ? [] : [this.meslegimKutusu()]), h("ul", { sinif: "liste" }, ...o.uyeler.map(uye)), this.secimKutusu(), this.siralamaKutusu(),
      h("h2", null, "Kronik"), h("ul", { sinif: "liste" }, ...o.kronik.map((kr) => h("li", null, kr.metin)))];
  }

  /// <summary>Şef her meslek için görev seçer (ya da mesleği atlar); "Dağıt" ile açık görevi olmayan herkese başlatılır.</summary>
  private ekip(k: Koy): HTMLElement {
    const secenekler = k.ekipSecenekleri ?? [];
    const secildi = (meslek: string) => this.ekipSecim[meslek] ?? "";                 // görev kendiliğinden seçilmez: şef seçmediyse "atla" kalır
    const bolumler = secenekler.map((e) => {
      const mevcut = secildi(e.meslek);
      const kart = (kod: string, baslik: string, alt: string, kilit: string | null) => {
        const d = h("button", { type: "button", sinif: "gorev-sec" + (mevcut === kod ? " secili" : ""), disabled: !!kilit, "aria-pressed": String(mevcut === kod),
          onclick: () => { this.ekipSecim[e.meslek] = kod; this.doldur(); } }, h("b", null, baslik), h("small", { sinif: "not" }, kilit ?? alt));
        return d;
      };
      const secilenAd = e.gorevler.find((g) => g.kod === mevcut)?.ad;
      return h("section", { sinif: "ekip-meslek" }, h("h3", null, `${MESLEKLER[e.meslek] ?? e.meslek} · ${e.kisi} kişi`, h("small", { sinif: "secilen-gorev" }, secilenAd ? ` → ${secilenAd}` : " → atlanır")),
        h("div", { sinif: "gorev-liste" },
          ...e.gorevler.map((g) => kart(g.kod, g.ad, `${g.saat} sa · ${odulYaz(g)}`, g.kilit)),
          kart("", "Bu turda atla", "Bu meslekteki kimseye görev verilmez", null)));
    });
    return h("div", { style: "display:grid;gap:12px" }, h("h2", null, "Ekibe görev ver"),
      h("p", { sinif: "not" }, "Görevler kendiliğinden verilmez: sen hangi meslek için hangi görevi seçersen yalnızca o mesleğin açık görevi olmayan üyelerine başlatılır; seçmediğin meslek atlanır. Günlük hakkı bitenler ve ambarı yetmeyen görevler atlanır. 7 saatte bir verilebilir."),
      ...(bolumler.length ? bolumler : [h("p", { sinif: "not" }, "Ekipte henüz görev alacak üye yok.")]),
      h("div", { sinif: "ekip-dagit" }, h("button", { disabled: !k.oda.ekipEmriHazir || !secenekler.some((e) => secildi(e.meslek) !== ""), onclick: () => {
        const secimler: Record<string, string> = {};
        for (const e of secenekler) secimler[e.meslek] = secildi(e.meslek);
        void this.islem("/api/sef/ekip-gorevi", { secimler });
      } }, k.oda.ekipEmriHazir ? "📣 Seçilen görevleri ver" : "Ekip emri bekleniyor"),
      !k.oda.ekipEmriHazir && h("small", { sinif: "not" }, "Sonraki ekip emri: ", h("b", { "data-bitis": k.oda.ekipEmriBitis ?? "", "data-fark": String(new Date(k.sunucuSaati).getTime() - Date.now()) }, ""))));
  }

  /// <summary>Kabileler arası diplomasi: ittifak, takas ve savaş (yalnızca şef).</summary>
  private diplomasi(k: Koy): HTMLElement {
    const d = k.diplomasi, puan = Math.floor(k.oda.diplomasi), fark = new Date(k.sunucuSaati).getTime() - Date.now();
    const TUR: Record<string, string> = { yiyecek: "🍖 yiyecek", odun: "🪵 odun", tas: "🪨 taş", ot: "🌿 ot", hazine: "💰 hazine" };
    const turSec = (ad: string, varsayilan: string) => h("select", { "aria-label": ad }, ...Object.entries(TUR).map(([v, y]) => h("option", { value: v, selected: v === varsayilan }, y)));
    const taktik = h("select", { "aria-label": "Savaş taktiği" }, h("option", { value: "dengeli" }, "Dengeli"), h("option", { value: "baskin" }, "Baskın (+%20 saldırı, daha çok kayıp)"), h("option", { value: "temkinli" }, "Temkinli (−%10 saldırı, az kayıp)"));
    const hedefSec = h("select", { "aria-label": "Kabile" }, ...d.komsular.map((x) => h("option", { value: String(x.id) }, x.ad)));
    const verTur = turSec("Vereceğin", "odun"), isteTur = turSec("İstediğin", "tas");
    const verMik = h("input", { type: "number", min: "1", max: "1000", value: "10", "aria-label": "Vereceğin miktar" }), isteMik = h("input", { type: "number", min: "1", max: "1000", value: "10", "aria-label": "İstediğin miktar" });
    const takas = (t: Takas, gelen: boolean) => h("li", null, h("span", { sinif: "kim" }, `${t.ad}: ${t.verMiktar} ${TUR[t.verTur] ?? t.verTur} ⇄ ${t.isteMiktar} ${TUR[t.isteTur] ?? t.isteTur}`),
      gelen ? h("span", { sinif: "sefsatir" }, h("button", { sinif: "kucuk", onclick: () => this.islem("/api/diplomasi/takas-kabul", { id: t.id }) }, "Kabul"), h("button", { sinif: "kucuk ikincil", onclick: () => this.islem("/api/diplomasi/takas-reddet", { id: t.id }) }, "Reddet"))
        : h("button", { sinif: "kucuk ikincil", onclick: () => this.islem("/api/diplomasi/takas-reddet", { id: t.id }) }, "Geri çek"));
    const ittifak = (x: { id: number; ad: string }, rol: "gelen" | "gonderilen" | "aktif") => h("li", null, h("span", { sinif: "kim" }, `🤝 ${x.ad}`),
      rol === "gelen" ? h("span", { sinif: "sefsatir" }, h("button", { sinif: "kucuk", onclick: () => this.islem("/api/diplomasi/ittifak-kabul", { id: x.id }) }, "Kabul"), h("button", { sinif: "kucuk ikincil", onclick: () => this.islem("/api/diplomasi/ittifak-bitir", { id: x.id }) }, "Reddet"))
        : h("button", { sinif: "kucuk ikincil", onclick: () => this.islem("/api/diplomasi/ittifak-bitir", { id: x.id }) }, rol === "aktif" ? "İttifakı bitir" : "Geri çek"));
    type Komsu = { id: number; ad: string; cag: string; halk: number; ordu: number; kalkan: boolean; ittifak: string; aciklama: string | null; ittifagaAcik: boolean };
    const vitrinAciklama = h("textarea", { maxlength: "140", rows: "2", "aria-label": "Kabile tanıtımı", placeholder: "Komşulara kısa bir tanıtım (en çok 140 karakter)" }); vitrinAciklama.value = d.vitrin?.aciklama ?? "";
    const vitrinAcik = h("input", { type: "checkbox" }); vitrinAcik.checked = d.vitrin?.ittifagaAcik ?? true;
    const vitrin = h("div", { style: "display:grid;gap:6px" }, vitrinAciklama, h("label", { sinif: "satir" }, vitrinAcik, "İttifaka açığız"),
      h("button", { sinif: "kucuk ikincil", onclick: () => this.islem("/api/sef/vitrin", { aciklama: vitrinAciklama.value, ittifagaAcik: vitrinAcik.checked }) }, "Vitrini kaydet"));
    const sonuclar = h("ul", { sinif: "liste" });
    const araGirdi = h("input", { type: "search", placeholder: "Kabile adı ara…", "aria-label": "Kabile ara", maxlength: "60" });
    const cagSec = h("select", { "aria-label": "Çağ" }, h("option", { value: "" }, "Her çağ"), ...Object.entries(CAG_ADI).map(([v, y]) => h("option", { value: v }, y)));
    const acikKutu = h("input", { type: "checkbox" });
    const satir = (x: Komsu) => h("li", null,
      h("span", { sinif: "kim" }, h("span", null, x.ad, h("br"), h("small", { sinif: "not" }, `${CAG_ADI[x.cag] ?? x.cag} · ${x.halk} kişi · ordu ~${x.ordu}${x.kalkan ? " · 🛡 kalkanlı" : ""}${x.ittifak === "aktif" ? " · müttefik" : x.ittifagaAcik ? " · ittifaka açık" : ""}`), x.aciklama ? h("br") : null, x.aciklama ? h("small", null, "“" + x.aciklama + "”") : null)),
      h("span", { sinif: "sefsatir" },
        h("button", { sinif: "kucuk ikincil", onclick: () => void this.kabileDurumu(x.id) }, "🔍 Durum"),
        x.ittifak === "yok" ? h("button", { sinif: "kucuk", onclick: () => this.islem("/api/diplomasi/ittifak", { hedef: x.id }) }, "İttifak") : null,
        h("button", { sinif: "kucuk ikincil", onclick: () => { if (![...(hedefSec as HTMLSelectElement).options].some((o) => o.value === String(x.id))) (hedefSec as HTMLSelectElement).append(h("option", { value: String(x.id) }, x.ad)); (hedefSec as HTMLSelectElement).value = String(x.id); hedefSec.scrollIntoView({ block: "center" }); } }, "Takas"),
        x.ittifak !== "aktif" ? h("button", { sinif: "kucuk ikincil", disabled: x.kalkan, onclick: () => { if (confirm(`${x.ad} kabilesine savaş ilan edilsin mi? (5 diplomasi puanı)`)) void this.islem("/api/diplomasi/savas", { hedef: x.id, taktik: (taktik as HTMLSelectElement).value }); } }, "⚔ Savaş") : null));
    const arat = async () => {
      const q = new URLSearchParams({ ara: araGirdi.value, cag: cagSec.value, ittifagaAcik: String(acikKutu.checked) });
      const r = await al<{ kabileler: Komsu[]; toplam: number }>(`/api/kabileler?${q}`);
      const liste = r.veri?.kabileler ?? [], ek: HTMLElement[] = [];
      if (!liste.length) ek.push(h("li", null, h("small", { sinif: "not" }, "Sonuç yok.")));
      else if ((r.veri?.toplam ?? 0) > liste.length) ek.push(h("li", null, h("small", { sinif: "not" }, `${r.veri!.toplam} sonuçtan ilk ${liste.length} gösteriliyor; aramayı daralt.`)));
      sonuclar.replaceChildren(...liste.map(satir), ...ek);
    };
    const aramaKutusu = h("div", { style: "display:grid;gap:6px" }, araGirdi, h("div", { style: "display:grid;grid-template-columns:1fr auto;gap:6px;align-items:center" }, cagSec, h("label", { sinif: "satir" }, acikKutu, "İttifaka açık")),
      h("button", { sinif: "kucuk", onclick: () => void arat() }, "🔎 Ara"));
    araGirdi.addEventListener("keydown", (e) => { if (e.key === "Enter") void arat(); });
    void arat();
    const bolum = (baslik: string, liste: HTMLElement[]) => liste.length ? h("div", null, h("h3", null, baslik), h("ul", { sinif: "liste" }, ...liste)) : null;
    return h("div", { style: "display:grid;gap:12px" }, h("h2", null, "Diplomasi"),
      h("p", { sinif: "bilgi" }, `🕊 ${puan} diplomasi puanı · ittifak 3, takas 1, savaş 5 puan`),
      d.kalkanBitis ? h("p", { sinif: "bilgi" }, "🛡 Kalkanın var: kalan ", h("b", { "data-bitis": d.kalkanBitis, "data-fark": String(fark) }, "")) : null,
      bolum("Gelen teklifler", [...d.ittifaklar.gelen.map((x) => ittifak(x, "gelen")), ...d.takaslar.gelen.map((t) => takas(t, true))]),
      bolum("Müttefikler", d.ittifaklar.aktif.map((x) => ittifak(x, "aktif"))),
      bolum("Gönderdiğin teklifler", [...d.ittifaklar.gonderilen.map((x) => ittifak(x, "gonderilen")), ...d.takaslar.gonderilen.map((t) => takas(t, false))]),
      h("h3", null, "Kabilen (komşulara görünen vitrin)"), vitrin,
      h("h3", null, "Komşu kabileler"), h("label", null, "Savaş taktiği", taktik), aramaKutusu, sonuclar,
      d.komsular.length ? h("div", { sinif: "ekip-meslek" }, h("h3", null, "Takas teklifi (1 puan)"), hedefSec, h("div", { style: "display:grid;grid-template-columns:1fr 1fr;gap:6px" }, verMik, verTur, isteMik, isteTur),
        h("button", { onclick: () => this.islem("/api/diplomasi/takas", { hedef: Number((hedefSec as HTMLSelectElement).value), verTur: (verTur as HTMLSelectElement).value, verMiktar: Number((verMik as HTMLInputElement).value), isteTur: (isteTur as HTMLSelectElement).value, isteMiktar: Number((isteMik as HTMLInputElement).value) }) }, "Takas teklif et")) : null);
  }

  /// <summary>Saldırmadan önce komşu kabilenin anlık durumu (sayılar yaklaşıktır): çağ, gelişim, halk, asker, ordu, silah, sur, moral, kalkan.</summary>
  private async kabileDurumu(id: number) {
    type Durum = { ad: string; cagAdi: string; halk: number; gelisim: number; gelisimHedef: number | null; asker: number; ordu: number; silah: number; sur: number; binaToplam: number; moral: number; kalkan: boolean; aciklama: string | null };
    const r = await al<Durum>(`/api/kabile/${id}/durum`);
    if (!r.ok || !r.veri) { this.hata.textContent = (r.veri as unknown as { hata?: string } | null)?.hata ?? "Durum alınamadı."; return; }
    const v = r.veri, yuzde = v.gelisimHedef ? Math.min(100, Math.round((v.gelisim / v.gelisimHedef) * 100)) : 100;
    const sat = (a: string, b: string | number) => h("li", null, h("span", { sinif: "kim" }, a), h("b", null, b));
    const kapat = () => perde.remove();
    const kutu = h("div", { sinif: "mini-kutu", role: "dialog", "aria-modal": "true", "aria-label": `${v.ad} durumu` }, h("h2", null, `🔍 ${v.ad}`),
      h("p", { sinif: "not" }, "Keşif bilgisi: asker, ordu, silah ve moral yaklaşık değerlerdir."),
      h("ul", { sinif: "liste" }, sat("Çağ", v.cagAdi), sat("Gelişim", v.gelisimHedef ? `${v.gelisim} / ${v.gelisimHedef} (%${yuzde})` : `${v.gelisim} (son çağ)`), sat("Halk", `${v.halk} kişi`),
        sat("Asker", `~${v.asker}`), sat("Ordu gücü", `~${v.ordu}`), sat("Silah stoğu", `~${v.silah}`), sat("Sur", v.sur ? `${v.sur}. seviye` : "yok"),
        sat("Binalar (toplam seviye)", v.binaToplam), sat("Moral", `~${v.moral}`), sat("Kalkan", v.kalkan ? "🛡 var: saldırılamaz" : "yok")),
      v.aciklama ? h("p", null, `“${v.aciklama}”`) : null, h("button", { onclick: kapat }, "Kapat"));
    const perde = h("div", { sinif: "mini-perde", onclick: (e) => { if (e.target === perde) kapat(); } }, kutu);
    document.body.append(perde);
  }

  /// <summary>En yüksek puanlı kabileler ve kendi sıran (açılınca yüklenir).</summary>
  private siralamaKutusu(): HTMLElement {
    const liste = h("div", { style: "display:grid;gap:6px" }, h("small", { sinif: "not" }, "Yükleniyor…"));
    const d = h("details", { ontoggle: async () => {
      if (!(d as HTMLDetailsElement).open) return;
      const r = await al<{ liste: { sira: number; id: number; ad: string; cag: string; puan: number }[]; ben: { sira: number; toplam: number; puan: number; odaId: number } | null }>("/api/siralama");
      if (!r.ok || !r.veri) { liste.replaceChildren(h("small", { sinif: "not" }, "Yüklenemedi.")); return; }
      const ben = r.veri.ben;
      liste.replaceChildren(ben ? h("p", { sinif: "bilgi" }, `Kabilen: ${ben.sira}. sırada (${ben.toplam} kabile) · ${ben.puan} puan`) : h("span"),
        h("ul", { sinif: "liste" }, ...r.veri.liste.map((x) => h("li", { sinif: ben?.odaId === x.id ? "bulundu" : "" }, h("span", { sinif: "kim" }, `${["🥇", "🥈", "🥉"][x.sira - 1] ?? x.sira + "."} ${x.ad}`, h("small", { sinif: "not" }, ` ${CAG_ADI[x.cag] ?? x.cag}`)), h("b", null, x.puan)))),
        h("small", { sinif: "not" }, "Puan: çağ, gelişim, nüfus, ordu, hazine ve bina seviyeleri. Her 10 oyun yılında sezon biter, üyelere rozet verilir."));
    } }, h("summary", null, "🏆 Sıralama"), liste);
    return d;
  }

  /// <summary>Engellediğim oyuncular (Ayarlar); buradan kaldırılır.</summary>
  private engellenenler(): HTMLElement {
    const liste = h("div", null, h("small", { sinif: "not" }, "Yükleniyor…"));
    const yukle = async () => {
      const r = await al<string[]>("/api/engellediklerim");
      liste.replaceChildren(r.veri?.length ? h("ul", { sinif: "liste" }, ...r.veri.map((ad) => h("li", null, h("span", { sinif: "kim" }, "@" + ad),
        h("button", { sinif: "kucuk ikincil", onclick: async () => { await gonder("/api/oyuncu-engel", { hedef: ad, engelle: false }); this.sohbet.engelKaldir(ad); await yukle(); } }, "Engeli kaldır"))))
        : h("small", { sinif: "not" }, "Kimseyi engellemedin. Sohbette bir mesajın yanındaki 🚫 ile oyuncuyu gizleyebilirsin."));
    };
    const d = h("details", { ontoggle: () => { if ((d as HTMLDetailsElement).open) void yukle(); } }, h("summary", null, "🚫 Engellediklerim"), liste);
    return d;
  }

  /// <summary>Sezon sonu rozetlerim (Ayarlar).</summary>
  private rozetKutusu(): HTMLElement {
    const liste = h("div", null, h("small", { sinif: "not" }, "Yükleniyor…"));
    const SIMGE: Record<string, string> = { altin: "🥇", gumus: "🥈", bronz: "🥉", katilim: "🎖" };
    const d = h("details", { ontoggle: async () => {
      if (!(d as HTMLDetailsElement).open) return;
      const r = await al<{ sezon: number; sira: number; puan: number; tur: string; kabile: string }[]>("/api/rozetlerim");
      liste.replaceChildren(r.veri?.length ? h("ul", { sinif: "liste" }, ...r.veri.map((x) => h("li", null, h("span", { sinif: "kim" }, `${SIMGE[x.tur] ?? "🎖"} Sezon ${x.sezon}: ${x.sira}. sıra`, h("small", { sinif: "not" }, ` ${x.kabile} · ${x.puan} puan`)))))
        : h("small", { sinif: "not" }, "Henüz rozetin yok. Sezon (10 oyun yılı) bitince kabilenin sırasına göre rozet alırsın."));
    } }, h("summary", null, "🎖 Rozetlerim"), liste);
    return d;
  }

  /// <summary>Şef: casusların ele geçirdiği belgeleri harcar.</summary>
  private belgeKutusu(): HTMLElement {
    const n = this.k?.oda.belge ?? 0;
    const sec = (tur: string, ad: string, bedel: number) => h("button", { sinif: "kucuk ikincil", disabled: n < bedel, onclick: () => void this.islem("/api/sef/belge", { tur }) }, `${ad} (${bedel} 📜)`);
    return h("details", { open: true }, h("summary", null, `📜 Ele geçirilen belgeler: ${n}`),
      h("p", { sinif: "not" }, "Casusların bulduğu belgelerle köyü büyütebilir, yeni imkânlar açabilirsin."),
      h("div", { sinif: "yardim-dugmeler" }, sec("barinak", "Köy planı: barınak +3", 2), sec("kesif", "Keşif notları +15", 1), sec("gelisim", "Yol haritası: gelişim +30", 3), sec("ordu", "Savaş planı: ordu +15", 2)));
  }

  /// <summary>Üye kendi mesleğini seçer; mesleği varsa 3 çağda bir değiştirebilir (şef istediği zaman değiştirebilir).</summary>
  private meslegimKutusu(): HTMLElement {
    const k = this.k, ben = k?.ben.meslek ?? "cirak";
    const sec = h("select", { "aria-label": "Mesleğim" }, ...(k?.meslekler ?? []).filter((m) => m.kod !== ben).map((m) => h("option", { value: m.kod }, m.ad)));
    return h("details", null, h("summary", null, `🛠 Mesleğim: ${MESLEKLER[ben] ?? ben}`),
      h("p", { sinif: "not" }, ben === "cirak" ? "Henüz mesleğin yok: istediğin açık mesleği seç." : "Mesleğini 3 çağda bir kendin değiştirebilirsin; daha önce değiştirmek istersen şefine yaz."),
      h("label", null, "Yeni meslek", sec), h("button", { sinif: "kucuk", onclick: () => { if (confirm("Meslek değişince ustalık puanın sıfırlanır. Devam edilsin mi?")) void this.islem("/api/oda/meslek", { meslek: (sec as HTMLSelectElement).value }); } }, "Mesleği seç / değiştir"));
  }

  /// <summary>Şef güvensizlik önergesi ve şef seçimi (kabile paneli).</summary>
  private secimKutusu(): HTMLElement {
    const k = this.k, s = k?.secim;
    if (!k) return h("div");
    const fark = new Date(k.sunucuSaati).getTime() - Date.now(), sefMi = k.oda.benSef;
    if (this.o?.sefsiz && !s?.acik) return h("div", { style: "display:grid;gap:8px" }, h("h2", null, "👑 Kabile şefsiz"),
      h("p", { sinif: "bilgi" }, "Şef ayrıldı. Üyeler kendi aralarında yeni şef seçebilir: biri seçim açar, adaylar çıkar, herkes oy verir."),
      h("button", { sinif: "kucuk", onclick: () => this.islem("/api/secim/ac") }, "🗳 Şef seçimi aç"));
    if (s?.acik) {
      const baslik = s.tip === "guven" ? "🗳 Güvensizlik önergesi: şef görevden alınsın mı?" : "🗳 Şef seçimi";
      return h("div", { style: "display:grid;gap:8px" }, h("h2", null, baslik), h("p", { sinif: "bilgi" }, "Kalan: ", h("b", { "data-bitis": s.kapanis, "data-fark": String(fark) }, "")),
        h("ul", { sinif: "liste" }, ...s.secenekler.map((x) => h("li", { sinif: s.benimOyum === x.id ? "bulundu" : "" }, h("span", { sinif: "kim" }, x.ad),
          s.benimOyum ? h("small", { sinif: "not" }, `${x.oy ?? 0} oy${s.benimOyum === x.id ? " · senin oyun" : ""}`) : h("button", { sinif: "kucuk", onclick: () => this.islem("/api/secim/oy", { secim: x.id }) }, "Oy ver")))),
        s.tip === "secim" && !s.adayim && !sefMi ? h("button", { sinif: "kucuk ikincil", onclick: () => this.islem("/api/secim/aday-ol") }, "Şef adayı ol") : null,
        s.tip === "guven" ? h("small", { sinif: "not" }, "Katılımın en az yarısı oy verirse ve evet çoğunluktaysa şef seçimi açılır.") : null);
    }
    const son = s && !s.acik ? h("p", { sinif: "not" }, `Son oylama: ${s.tip === "guven" ? "güvensizlik önergesi" : "şef seçimi"} · ${({ kabul: "kabul edildi", reddedildi: "reddedildi", "katilim yetersiz": "katılım yetersiz", degismedi: "şef değişmedi" } as Record<string, string>)[s.sonuc ?? ""] ?? "yeni şef seçildi"}`) : null;
    return h("div", { style: "display:grid;gap:6px" }, h("h2", null, "Şef güveni"), son,
      sefMi ? h("p", { sinif: "not" }, "Kabile güvenini kaybederse üyeler önerge verebilir; ayrıca her 3 yılda bir dönem seçimi yapılır.")
        : h("button", { sinif: "kucuk ikincil", onclick: () => { if (confirm("Şef için güvensizlik önergesi verilsin mi? Kabile 24 saat oylar.")) void this.islem("/api/secim/guven-ac"); } }, "Güvensizlik önergesi ver"));
  }

  /// <summary>Hesabım: e-posta adresi (doğrulama durumu), e-posta değiştirme ve şifre değiştirme.</summary>
  private hesapAyarlari(): HTMLElement {
    const mesaj = h("p", { sinif: "bilgi", role: "status" }), durum = h("p", { sinif: "not" });
    void al<{ eposta: string | null; epostaDogrulandi: boolean }>("/api/ben").then((r) => { if (r.ok) durum.textContent = r.veri?.eposta ? `E-posta: ${r.veri.eposta} (${r.veri.epostaDogrulandi ? "doğrulanmış ✅" : "doğrulanmamış"})` : "E-posta adresi yok."; });
    const form = (yol: string, govde: (f: FormData) => unknown, basari: string, ...alanlar: HTMLElement[]) => {
      const hata = h("p", { sinif: "hata", role: "alert" });
      const f = h("form", { onsubmit: async (e: Event) => {
        e.preventDefault(); hata.textContent = ""; mesaj.textContent = "";
        const r = await gonder(yol, govde(new FormData(f)));
        if (!r.ok) { hata.textContent = r.veri?.hata ?? "Yapılamadı."; return; }
        mesaj.textContent = basari; f.reset();
        const b = await al<{ eposta: string | null; epostaDogrulandi: boolean }>("/api/ben"); if (b.ok) durum.textContent = b.veri?.eposta ? `E-posta: ${b.veri.eposta} (${b.veri.epostaDogrulandi ? "doğrulanmış ✅" : "doğrulanmamış"})` : "";
      } }, ...alanlar, hata, h("button", { sinif: "kucuk" }, "Kaydet"));
      return f;
    };
    const girdi = (ad: string, etiket: string, tur: string, ek: Record<string, string> = {}) => h("label", null, etiket, h("input", { name: ad, type: tur, required: true, maxlength: "128", ...ek }));
    return h("details", null, h("summary", null, "Hesabım: e-posta ve şifre"), durum, mesaj,
      h("h3", null, "E-posta değiştir"), form("/api/eposta/degistir", (f) => ({ sifre: f.get("sifre"), yeniEposta: f.get("eposta") }), "E-posta güncellendi; yeni adresine doğrulama bağlantısı gönderildi.",
        girdi("eposta", "Yeni e-posta", "email", { maxlength: "120", autocomplete: "email" }), girdi("sifre", "Şifren (onay için)", "password", { autocomplete: "current-password" })),
      h("h3", null, "Şifre değiştir"), form("/api/sifre", (f) => ({ eskiSifre: f.get("eski"), yeniSifre: f.get("yeni") }), "Şifren değiştirildi.",
        girdi("eski", "Eski şifre", "password", { autocomplete: "current-password" }), girdi("yeni", "Yeni şifre (en az 10 karakter)", "password", { autocomplete: "new-password", minlength: "10" })));
  }

  /// <summary>KVKK: hesabı ve kişisel verileri kalıcı olarak silme (şifre ve onay ister).</summary>
  private hesapSil(): HTMLElement {
    const sifre = h("input", { type: "password", autocomplete: "current-password", maxlength: "128", "aria-label": "Şifren" }), onay = h("input", { type: "checkbox" }), hata = h("p", { sinif: "hata", role: "alert" });
    return h("details", null, h("summary", null, "Hesabımı sil"),
      h("p", { sinif: "not" }, "Hesabın, mesajların ve kişisel verilerin kalıcı olarak silinir; geri alınamaz. Şefsen şeflik sıradaki üyeye geçer, yalnızsan kabilen kapanır. Ayrıntı: ", h("a", { href: "/gizlilik.html", target: "_blank", rel: "noopener" }, "Gizlilik ve KVKK")),
      h("label", null, "Şifren", sifre), h("label", { sinif: "satir" }, onay, "Hesabımın kalıcı olarak silinmesini istiyorum"), hata,
      h("button", { sinif: "ikincil", onclick: async () => {
        if (!(onay as HTMLInputElement).checked) { hata.textContent = "Onay kutusunu işaretle."; return; }
        const r = await gonder("/api/hesap-sil", { sifre: (sifre as HTMLInputElement).value });
        if (!r.ok) { hata.textContent = r.veri?.hata ?? "Silinemedi."; return; }
        this.cikis();
      } }, "Hesabımı kalıcı olarak sil"));
  }

  private kesif(k: Koy): HTMLElement {
    const v = k.kesifOylamasi, ben = k.uyeler.find((u) => u.ad === this.kimlik), fark = new Date(k.sunucuSaati).getTime() - Date.now();
    const acabilir = k.oda.benSef || ben?.meslek === "tasusta";
    const oylama = v?.acik
      ? h("div", { style: "display:grid;gap:8px" }, h("p", { sinif: "bilgi" }, "Oylama açık · kalan: ", h("b", { "data-bitis": v.kapanis, "data-fark": String(fark) }, "")),
          h("ul", { sinif: "liste" }, ...v.secenekler.map((s) => h("li", { sinif: v.benimOyum === s.tur ? "bulundu" : "" },
            h("span", { sinif: "kim" }, h("span", null, s.ad, h("br"), h("small", { sinif: "not" }, `${s.seviye} puan`))),
            v.benimOyum ? h("small", { sinif: "not" }, `${s.oy ?? 0} oy${v.benimOyum === s.tur ? " · senin oyun" : ""}`)
              : h("button", { sinif: "kucuk", onclick: () => this.islem("/api/kesif-oylama/oy", { tur: s.tur }) }, "Oy ver")))),
          k.oda.benSef && h("button", { sinif: "ikincil kucuk", onclick: () => this.islem("/api/kesif-oylama/kapat") }, "Oylamayı şimdi kapat"))
      : h("div", { style: "display:grid;gap:8px" }, v?.sonuc ? h("p", { sinif: "bilgi" }, `Son oylama: ${k.kesifAgaci.find((x) => x.kod === v.sonuc)?.ad ?? v.sonuc}`) : null,
          acabilir ? h("button", { onclick: () => this.islem("/api/kesif-oylama/ac") }, "Keşif oylaması aç") : h("p", { sinif: "not" }, "Oylamayı şef ya da taş ustası açar."));
    return h("div", { style: "display:grid;gap:12px" }, h("h2", null, "Keşif ağacı"),
      h("p", { sinif: "not" }, `Keşif puanı: ${Math.floor(k.oda.kesifPuani)}. Hangi keşfin yapılacağına halk oy verir; kazanan, puan yetiyorsa yapılır. Alet yapımıyla puan birikir.`), oylama,
      h("ul", { sinif: "liste" }, ...k.kesifAgaci.map((x) => {
        const kilit = !!x.onKosul && !k.oda.kesifler.includes(x.onKosul);
        return h("li", { sinif: x.yapildi ? "bulundu" : kilit ? "kilitli" : "" }, h("span", { sinif: "kim" }, x.yapildi ? "✅" : kilit ? "🔒" : "✨", h("span", null, x.ad, h("br"), h("small", { sinif: "not" }, x.etki))),
          !x.yapildi && h("small", { sinif: "not" }, `${x.bedel} puan`));
      })));
  }

  private sef(o: Oda): HTMLElement[] {
    const digerleri = o.uyeler.filter((u) => !u.sef);
    const devret = h("select", { "aria-label": "Yeni şef" }, ...digerleri.map((u) => h("option", { value: u.ad }, "@" + u.ad)));
    const onay = h("input", { type: "checkbox" });
    const parca: (HTMLElement | false)[] = [
      o.benSef && h("div", null, h("h2", null, "Davet kodu"), h("p", { sinif: "kod" }, o.davetKodu), h("p", { sinif: "not" }, "Arkadaşların bu kodla katılır. Kodu yenilersen eskisi geçersiz olur."),
        h("button", { sinif: "ikincil kucuk", onclick: () => this.islem("/api/sef/davet") }, "Kodu yenile")),
      o.benSef && digerleri.length > 0 && h("details", null, h("summary", null, "Şefliği devret"), h("label", null, "Yeni şef", devret), h("label", { sinif: "satir" }, onay, "Şefliği bırakıyorum"),
        h("button", { sinif: "ikincil", onclick: () => { if ((onay as HTMLInputElement).checked) this.islem("/api/sef/devret", { hedef: (devret as HTMLSelectElement).value }); } }, "Devret")),
      h("button", { sinif: "ikincil", onclick: () => this.anaSayfayaDon() }, "🏠 Ana sayfaya dön"),
      this.rozetKutusu(),
      this.engellenenler(),
      this.hesapAyarlari(),
      this.hesapSil(),
      h("button", { sinif: "ikincil", onclick: async () => { if (!confirm(o.benSef ? "Şef olarak ayrılırsan kabile şefsiz kalır; üyeler kendi aralarında yeni şef seçer. Ayrılmak istiyor musun?" : "Odadan ayrılmak istiyor musun? Ana sayfadan eski odana dönebilirsin.")) return; const r = await gonder("/api/oda/ayril"); if (!r.ok) this.hata.textContent = r.veri?.hata ?? "Yapılamadı."; else this.odadanCik(); } }, "🚪 Odadan ayrıl"),
    ];
    return parca.filter((x): x is HTMLElement => !!x);
  }

  // ---------- durum geldikçe ----------
  guncelle(o: Oda, k: Koy | null) {
    const eskiGorev = this.k?.acikGorev;
    this.o = o; this.k = k;
    if (k) void this.masaustuBildirimi(k.bildirimSayisi);
    this.sohbet.ataMi = k?.ben.durum === "ata";
    if (k?.sonRapor) void this.yilRaporu(k.sonRapor.yil, o.ad);
    if (k?.acikGorev?.sefVerdi && eskiGorev?.kod !== k.acikGorev.kod && this.k) this.bildir(`📣 Şef sana görev verdi: ${k.acikGorev.ad}`);
    if (this.sefYazi) { const y = o.benSef ? "Şef" : "Ayarlar"; this.sefYazi.textContent = y; this.rayDugme.get("sef")?.setAttribute("aria-label", y); this.rayDugme.get("sef")?.setAttribute("title", y); }
    this.kok.dataset.cag = k?.oda.cag ?? "cag1";
    const kd = k?.oda;
    const cip = (simge: string, ad: string, deger: number | string, az = false) => h("span", { sinif: "ambar" + (az ? " az" : ""), title: ad }, simge, " ", h("b", null, deger));
    this.ust.replaceChildren(...[
      h("div", { sinif: "hud-baslik" }, h("b", null, o.ad), h("small", { sinif: "not" }, kd ? `${kd.yil}. yıl · ${CAG_ADI[kd.cag] ?? kd.cag} · ${kd.mevsimSimge} ${kd.mevsimAd}` : "", o.sefsiz ? " · 👑 şefsiz: Kabile panelinden seçim aç" : null)),
      kd && h("div", { sinif: "gelisim", title: `Gelişim ${kd.gelisim}/${kd.gelisimHedef}` }, h("div", { sinif: "cubuk" }, h("i", { style: `width:${Math.min(100, (kd.gelisim / kd.gelisimHedef) * 100)}%` })), h("small", null, `Gelişim ${kd.gelisim}/${kd.gelisimHedef}`)),
      kd && k && k.cagrilar.length > 0 && h("div", { sinif: "cagri", title: k.cagrilar.map((c) => c.mesaj).join(" ") }, "⚡ " + k.cagrilar[0]!.mesaj.split("!")[0] + "!"),
      kd && h("div", { sinif: "ambarlar" }, cip("🍖", "yiyecek", Math.floor(kd.yiyecek), kd.yiyecek < kd.halk * 25), cip("🪵", "odun", Math.floor(kd.odun), kd.odun < kd.halk * 8), cip("🪨", "taş", Math.floor(kd.tas)), cip("🌿", "ot", Math.floor(kd.ot)),
        cip("✨", "keşif", Math.floor(kd.kesifPuani)), cip("🛖", "barınak", `${kd.halk}/${kd.barinak}`, kd.halk > kd.barinak), cip("⚔", "ordu", `${Math.floor(kd.orduGucu)} · ${kd.asker} asker`), cip("🗡", "silah", Math.floor(kd.silah)), kd.belge > 0 ? cip("📜", "belge", kd.belge) : false, cip("🕊", "diplomasi", Math.floor(kd.diplomasi)), kd.cag !== "cag1" && kd.cag !== "cag2" ? cip("💰", "hazine", Math.floor(kd.hazine)) : false, cip("🙂", "moral", Math.round(kd.moral), kd.moral < 35)),
      h("button", { sinif: "ikincil kucuk zil", "aria-label": `Bildirimler${k?.bildirimSayisi ? `, ${k.bildirimSayisi} okunmamış` : ""}`, onclick: () => this.ac(this.acik === "bildirim" ? null : "bildirim") }, k?.bildirimSayisi ? `🔔 ${k.bildirimSayisi}` : "🔔"),
      h("button", { sinif: "ikincil kucuk ust-toggle", "aria-label": this.ustKapali ? "Üst çubuğu aç" : "Üst çubuğu küçült", title: this.ustKapali ? "Kaynakları göster" : "Küçült: köyü daha geniş gör", onclick: () => { this.ustKapali = !this.ustKapali; this.ust.classList.toggle("kapali", this.ustKapali); this.guncelleUstDugme(); } }, this.ustKapali ? "▾" : "▴"),
      h("button", { sinif: "ikincil kucuk cikis", onclick: () => this.cikis() }, "Çıkış")].filter((x): x is HTMLDivElement => !!x));
    // görev kartı: şefin görev çubuğu yoktur, onun yerine diplomasi ve toplantı kartı görünür
    if (k?.oda.benSef) {
      const fark = new Date(k.sunucuSaati).getTime() - Date.now();
      const oy = k.binaOylamasi?.acik;
      this.kart.replaceChildren(h("b", null, "Şef paneli"), h("small", { sinif: "not" }, ` 🕊 ${Math.floor(k.oda.diplomasi)} diplomasi`),
        h("div", { sinif: "sef-eylem" },
          oy ? h("button", { sinif: "kucuk", onclick: () => this.ac("bina") }, "🗳 Anketi gör / oy ver")
            : h("button", { sinif: "kucuk", disabled: !!k.oda.yukseltHedefi, onclick: () => this.islem("/api/bina-oylama/ac") }, k.oda.yukseltHedefi ? "🗳 Emir bekliyor" : "🗳 Bina anketi aç"),
          h("button", { sinif: "kucuk", disabled: !k.oda.toplantiHazir, onclick: () => this.islem("/api/sef/toplanti") }, k.oda.toplantiHazir ? "🕊 Toplantı yap" : "🕊 Toplantı: bekle"),
          h("button", { sinif: "kucuk", onclick: () => this.ac("ekip") }, "📣 Ekibe görev"),
          h("button", { sinif: "kucuk", onclick: () => this.ortakGorevDialogu() }, k.oda.ortak ? "🎯 Ortak görev sürüyor" : "🎯 Ortak görev ver"),
          h("button", { sinif: "kucuk ikincil", onclick: () => this.ac("kesif") }, "✨ Keşif oylaması"),
          h("button", { sinif: "kucuk ikincil", onclick: () => this.ac("diplo") }, "🌍 Diplomasi"),
          h("button", { sinif: "kucuk ikincil", onclick: () => this.ac("kabile") }, "👥 Meslek ver")),
        h("small", { sinif: "not", hidden: k.oda.toplantiHazir }, "Sonraki toplantı: ", h("b", { "data-bitis": k.oda.toplantiBitis ?? "", "data-fark": String(fark) }, "")),
        h("small", { sinif: "not", hidden: k.oda.ekipEmriHazir }, "Sonraki ekip emri: ", h("b", { "data-bitis": k.oda.ekipEmriBitis ?? "", "data-fark": String(fark) }, "")));
    } else if (k) {
      const fark = new Date(k.sunucuSaati).getTime() - Date.now(), a = k.acikGorev;
      const al = k.anlik;
      this.kart.replaceChildren(h("b", null, "Görevim"), h("small", { sinif: "not" }, " ", al ? `⚡ ${al.adim}/${al.toplam}` : "●".repeat(k.kalanHak) + "○".repeat(Math.max(0, 2 - k.kalanHak))),
        a ? h("div", { sinif: "kart-gorev" }, h("span", null, a.sefVerdi ? "📣 " : "", a.ad, " · ", h("b", { "data-bitis": a.bitis, "data-fark": String(fark) }, "")), h("button", { sinif: "kucuk", disabled: !a.hazir, onclick: () => this.islem("/api/gorev/topla") }, "Topla"))
          : al ? h("button", { onclick: () => void this.anlik(al.gorev) }, `${al.gorev.simge} ${al.gorev.ad}`)         // tek dokunuşla sıradaki anlık görev
            : h("button", { sinif: "kucuk", onclick: () => this.ac("gorev") }, k.kalanHak ? "Görev seç" : "Bugünlük hakkın bitti"));
    } else this.kart.replaceChildren();
    if (k) {
      void this.sahne.guncelle({ cag: k.oda.cag, barinak: k.oda.barinak, halk: k.oda.halk, binalar: k.binalar, yukseltHedefi: k.oda.yukseltHedefi, moral: k.oda.moral, gelisim: k.oda.gelisim, mevsim: k.oda.mevsim, olaylar: k.oda.olaylar, calisanlar: k.calisanlar.map((c) => ({ ad: c.ad, gorev: c.gorev, meslek: c.meslek })), uyeler: k.uyeler });
      this.binaYaz();
    }
    if (!this.yazıyor()) this.doldur();
    geriSayim();
  }
}
export { sure };
