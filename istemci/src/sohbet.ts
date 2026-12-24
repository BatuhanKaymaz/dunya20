import * as signalR from "@microsoft/signalr";
import { al, gonder } from "./api";
import { avatar } from "./gorunum";
import { h } from "./h";
import { sikayetEt } from "./yonetim";

type Mesaj = { id: number; ad: string; metin: string | null; zaman: string; kanal?: string };

/** Sohbet paneli yalnızca bir kez kurulur; oda ekranı yenilense de düğüm ve bağlantı korunur. */
export class Sohbet {
  /** Kabile sohbeti penceresi. */
  readonly kok: HTMLElement;
  /** Genel sohbet penceresi: kabile sohbetinden tamamen ayrıdır (ayrı panel, ayrı liste). */
  readonly genelKok: HTMLElement;
  private liste = h("ul", { sinif: "mesajlar", "aria-live": "polite" });
  private genelListe = h("ul", { sinif: "mesajlar", "aria-live": "polite" });
  readonly okunmamis = { kabile: 0, genel: 0 };
  okunmamisDegisti: () => void = () => {};
  /** Yöneticinin canlı mesajı (bildirim) geldiğinde çağrılır. */
  yoneticiMesaji: (metin: string) => void = () => {};
  private hata = h("p", { sinif: "hata", role: "alert" });
  private genelHata = h("p", { sinif: "hata", role: "alert" });
  private genelGirdi = h("input", { name: "metin", maxlength: "500", autocomplete: "off", placeholder: "Herkese yaz…", "aria-label": "Genel sohbet mesajı", required: true });
  private girdi = h("input", { name: "metin", maxlength: "500", autocomplete: "off", placeholder: "Kabileye yaz…", "aria-label": "Mesaj", required: true });
  private baglanti: signalR.HubConnection | null = null;
  private aktif = false; private baglaniyor = false;
  private kimlik = "";
  private atildi: () => void = () => {};
  private engelliler = new Set<string>();
  private kanalSec = h("select", { "aria-label": "Sohbet kanalı", hidden: true }, h("option", { value: "oda" }, "Kabile"), h("option", { value: "atalar" }, "👻 Atalar"));

  /// <summary>Ata ruhları atalar kanalına da yazabilir: seçici yalnızca onlara görünür.</summary>
  private ata = false;
  set ataMi(v: boolean) { this.ata = v; this.kanalSec.hidden = !v; if (!v) (this.kanalSec as HTMLSelectElement).value = "oda"; }
  okundu(s: "kabile" | "genel") { if (this.okunmamis[s] === 0) return; this.okunmamis[s] = 0; this.okunmamisDegisti(); }
  engelKaldir(ad: string) { this.engelliler.delete(ad); void this.gecmis(); }

  constructor() {
    const form = h("form", {
      onsubmit: async (e) => {
        e.preventDefault();
        const metin = this.girdi.value.trim();
        if (!metin) return;
        if (!this.bagliMi()) { this.hata.textContent = "Sohbet bağlanıyor, birkaç saniye sonra yeniden dene."; void this.baglan(); return; }
        this.girdi.value = "";
        try { const kanal = (this.kanalSec as HTMLSelectElement).value; await (kanal === "oda" ? this.baglanti!.invoke("Yaz", metin) : this.baglanti!.invoke("YazKanal", metin, kanal)); this.hata.textContent = ""; }
        catch (x) { this.girdi.value = metin; this.hata.textContent = String((x as Error).message).replace(/^.*HubException: /, ""); }
      },
    }, this.kanalSec, this.girdi, h("button", null, "Gönder"));
    this.kok = h("section", { sinif: "panel" }, h("h2", null, "Kabile sohbeti"), this.liste, form, this.hata);
    const genelForm = h("form", {
      onsubmit: async (e) => {
        e.preventDefault();
        const metin = this.genelGirdi.value.trim();
        if (!metin) return;
        if (!this.bagliMi()) { this.genelHata.textContent = "Sohbet bağlanıyor, birkaç saniye sonra yeniden dene."; void this.baglan(); return; }
        this.genelGirdi.value = "";
        try { await this.baglanti!.invoke("YazKanal", metin, "genel"); this.genelHata.textContent = ""; }
        catch (x) { this.genelGirdi.value = metin; this.genelHata.textContent = String((x as Error).message).replace(/^.*HubException: /, ""); }
      },
    }, this.genelGirdi, h("button", null, "Gönder"));
    this.genelKok = h("section", { sinif: "panel" }, h("h2", null, "🌍 Genel sohbet"),
      h("small", { sinif: "not" }, "Tüm kabilelerin oyuncularına açık: kişisel bilgi paylaşma. Rahatsız eden olursa mesajın yanındaki düğmelerle engelle ya da şikâyet et."),
      this.genelListe, genelForm, this.genelHata);
  }

  private satir(m: Mesaj): HTMLElement {
    return h("li", { sinif: (m.ad === this.kimlik ? "benim" : "") + (m.kanal === "atalar" ? " atalar" : ""), "data-id": m.id, "data-ad": m.ad },
      avatar(m.ad, 34), h("div", { sinif: "balon" }, h("b", null, (m.kanal === "atalar" ? "👻 " : "") + "@" + m.ad), " ", h("small", { sinif: "not" }, new Date(m.zaman).toLocaleTimeString("tr-TR", { hour: "2-digit", minute: "2-digit" })),
        h("div", null, m.metin ?? h("i", { sinif: "not" }, "Mesaj silindi.")), m.ad !== this.kimlik && m.metin ? h("button", { sinif: "kucuk ikincil sik", title: "Yöneticilere şikâyet et", "aria-label": "Şikâyet et", onclick: () => void sikayetEt(m.ad, m.id) }, "⚑") : null, m.ad !== this.kimlik && m.metin ? h("button", { sinif: "kucuk ikincil sik", title: "Bu oyuncuyu gizle (engelle)", "aria-label": "Engelle", onclick: () => void this.engelle(m.ad) }, "🚫") : null));
  }

  private async engelle(ad: string) {
    if (!confirm(`@${ad} engellensin mi? Mesajlarını görmeyeceksin (Ayarlar → Engellediklerim'den kaldırabilirsin).`)) return;
    const r = await gonder("/api/oyuncu-engel", { hedef: ad, engelle: true });
    if (!r.ok) { this.hata.textContent = this.genelHata.textContent = r.veri?.hata ?? "Engellenemedi."; return; }
    this.engelliler.add(ad);
    for (const p of [this.kok, this.genelKok]) p.querySelectorAll(`li[data-ad="${CSS.escape(ad)}"]`).forEach((e) => e.remove());
  }

  private async gecmis() {
    const r = await al<Mesaj[]>("/api/mesajlar");
    if (r.ok) this.liste.replaceChildren(...(r.veri as Mesaj[]).map((m) => this.satir(m)).reverse());
    const g = await al<Mesaj[]>("/api/mesajlar/genel");
    if (g.ok) this.genelListe.replaceChildren(...(g.veri as Mesaj[]).map((m) => this.satir(m)).reverse());
  }

  private bagliMi() { return this.baglanti?.state === signalR.HubConnectionState.Connected; }
  private durumYaz(m: string) { this.hata.textContent = m; this.genelHata.textContent = m; }

  private yeniBaglanti(): signalR.HubConnection {
    const b = new signalR.HubConnectionBuilder().withUrl("/hub/oda").withAutomaticReconnect([0, 2000, 5000, 10000, 20000]).build();
    b.on("Mesaj", (m: Mesaj) => {
      if (this.engelliler.has(m.ad)) return;
      const s = m.kanal === "genel" ? "genel" : "kabile";
      (s === "genel" ? this.genelListe : this.liste).prepend(this.satir(m));                                  // en yeni üstte; liste ters sıralı gösterilir
      if (m.ad !== this.kimlik) { this.okunmamis[s]++; this.okunmamisDegisti(); }
    });
    b.on("YoneticiMesaji", (m: string) => this.yoneticiMesaji(m));
    b.on("Atildin", () => { this.durdur(); this.atildi(); });
    b.onreconnected(() => { this.durumYaz(""); void this.gecmis(); });   // bağlantı koptuysa eksikleri çek
    b.onreconnecting(() => this.durumYaz("Sohbet bağlantısı koptu, yeniden bağlanıyor…"));
    b.onclose(() => { if (this.aktif) { this.baglanti = null; this.durumYaz("Sohbet bağlantısı koptu, yeniden bağlanıyor…"); void this.baglan(); } });   // otomatik yeniden bağlanma pes ederse biz sürdürürüz
    return b;
  }

  /** İlk bağlantı kurulamazsa (sunucu uyuyor, ağ kesik...) bırakmaz: artan aralıklarla yeniden dener. Eskiden ilk deneme başarısız olunca sohbet sayfa yenilenene kadar ölü kalıyordu. */
  private async baglan(): Promise<void> {
    if (this.baglaniyor || this.bagliMi()) return;
    this.baglaniyor = true;
    try {
      for (let d = 0; this.aktif; d++) {
        const b = this.yeniBaglanti();
        try { await b.start(); if (!this.aktif) { await b.stop(); return; } this.baglanti = b; this.durumYaz(""); await this.gecmis(); return; }
        catch { try { await b.stop(); } catch { /* yoksay */ } this.durumYaz("Sohbet bağlanıyor…"); await new Promise((r) => setTimeout(r, Math.min(15000, 1000 * 2 ** d))); }
      }
    } finally { this.baglaniyor = false; }
  }

  async baslat(kullanici: string, atildi: () => void) {
    if (this.aktif) { if (!this.bagliMi()) void this.baglan(); return; }
    this.kimlik = kullanici; this.atildi = atildi; this.aktif = true;
    const e = await al<string[]>("/api/engellediklerim"); this.engelliler = new Set(e.ok ? e.veri ?? [] : []);
    await this.baglan();
  }

  async durdur() { this.aktif = false; const b = this.baglanti; this.baglanti = null; this.liste.replaceChildren(); this.genelListe.replaceChildren(); await b?.stop(); }
}
