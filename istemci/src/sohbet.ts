import * as signalR from "@microsoft/signalr";
import { al, gonder } from "./api";
import { avatar } from "./gorunum";
import { h } from "./h";
import { sikayetEt } from "./yonetim";

type Mesaj = { id: number; ad: string; metin: string | null; zaman: string; kanal?: string };

/** Sohbet paneli yalnızca bir kez kurulur; oda ekranı yenilense de düğüm ve bağlantı korunur. */
export class Sohbet {
  readonly kok: HTMLElement;
  private liste = h("ul", { sinif: "mesajlar", "aria-live": "polite" });
  private genelListe = h("ul", { sinif: "mesajlar", "aria-live": "polite", hidden: true });
  private sekme: "kabile" | "genel" = "kabile";
  private okunmamis = { kabile: 0, genel: 0 };
  private sekmeDugme = {
    kabile: h("button", { type: "button", role: "tab", onclick: () => this.sekmeSec("kabile") }),
    genel: h("button", { type: "button", role: "tab", onclick: () => this.sekmeSec("genel") }),
  };
  private hata = h("p", { sinif: "hata", role: "alert" });
  private girdi = h("input", { name: "metin", maxlength: "500", autocomplete: "off", placeholder: "Kabileye yaz…", "aria-label": "Mesaj", required: true });
  private baglanti: signalR.HubConnection | null = null;
  private kimlik = "";
  private atildi: () => void = () => {};
  private engelliler = new Set<string>();
  private kanalSec = h("select", { "aria-label": "Sohbet kanalı", hidden: true }, h("option", { value: "oda" }, "Kabile"), h("option", { value: "atalar" }, "👻 Atalar"));

  /// <summary>Ata ruhları atalar kanalına da yazabilir: seçici yalnızca onlara görünür.</summary>
  private ata = false;
  set ataMi(v: boolean) { this.ata = v; this.kanalSec.hidden = !v || this.sekme === "genel"; if (!v) (this.kanalSec as HTMLSelectElement).value = "oda"; }
  engelKaldir(ad: string) { this.engelliler.delete(ad); void this.gecmis(); }

  constructor() {
    const form = h("form", {
      onsubmit: async (e) => {
        e.preventDefault();
        const metin = this.girdi.value.trim();
        if (!metin || !this.baglanti) return;
        this.girdi.value = "";
        try { const kanal = this.sekme === "genel" ? "genel" : (this.kanalSec as HTMLSelectElement).value; await (kanal === "oda" ? this.baglanti.invoke("Yaz", metin) : this.baglanti.invoke("YazKanal", metin, kanal)); this.hata.textContent = ""; }
        catch (x) { this.girdi.value = metin; this.hata.textContent = String((x as Error).message).replace(/^.*HubException: /, ""); }
      },
    }, this.kanalSec, this.girdi, h("button", null, "Gönder"));
    this.kok = h("section", { sinif: "panel" }, h("h2", null, "Sohbet"),
      h("div", { sinif: "sekmeler", role: "tablist" }, this.sekmeDugme.kabile, this.sekmeDugme.genel),
      this.liste, this.genelListe, form, this.hata,
      h("small", { sinif: "not" }, "Genel sohbet tüm kabilelerin oyuncularına açıktır: kişisel bilgi paylaşma. Rahatsız eden olursa mesajın yanındaki düğmelerle engelle ya da şikâyet et."));
    this.sekmeSec("kabile");
  }

  private sekmeYaz() {
    const ad = { kabile: "Kabile", genel: "🌍 Genel" } as const;
    for (const s of ["kabile", "genel"] as const) {
      const b = this.sekmeDugme[s]; b.replaceChildren(ad[s], this.okunmamis[s] > 0 ? ` ●${this.okunmamis[s]}` : "");
      b.setAttribute("aria-selected", String(this.sekme === s)); b.classList.toggle("secili", this.sekme === s);
    }
  }

  private sekmeSec(s: "kabile" | "genel") {
    this.sekme = s; this.okunmamis[s] = 0;
    this.liste.hidden = s !== "kabile"; this.genelListe.hidden = s !== "genel";
    this.girdi.setAttribute("placeholder", s === "genel" ? "Herkese yaz…" : "Kabileye yaz…");
    this.kanalSec.hidden = s === "genel" || !this.ata;
    this.sekmeYaz();
  }

  private satir(m: Mesaj): HTMLElement {
    return h("li", { sinif: (m.ad === this.kimlik ? "benim" : "") + (m.kanal === "atalar" ? " atalar" : ""), "data-id": m.id, "data-ad": m.ad },
      avatar(m.ad, 34), h("div", { sinif: "balon" }, h("b", null, (m.kanal === "atalar" ? "👻 " : "") + "@" + m.ad), " ", h("small", { sinif: "not" }, new Date(m.zaman).toLocaleTimeString("tr-TR", { hour: "2-digit", minute: "2-digit" })),
        h("div", null, m.metin ?? h("i", { sinif: "not" }, "Mesaj silindi.")), m.ad !== this.kimlik && m.metin ? h("button", { sinif: "kucuk ikincil sik", title: "Yöneticilere şikâyet et", "aria-label": "Şikâyet et", onclick: () => void sikayetEt(m.ad, m.id) }, "⚑") : null, m.ad !== this.kimlik && m.metin ? h("button", { sinif: "kucuk ikincil sik", title: "Bu oyuncuyu gizle (engelle)", "aria-label": "Engelle", onclick: () => void this.engelle(m.ad) }, "🚫") : null));
  }

  private async engelle(ad: string) {
    if (!confirm(`@${ad} engellensin mi? Mesajlarını görmeyeceksin (Ayarlar → Engellediklerim'den kaldırabilirsin).`)) return;
    const r = await gonder("/api/oyuncu-engel", { hedef: ad, engelle: true });
    if (!r.ok) { this.hata.textContent = r.veri?.hata ?? "Engellenemedi."; return; }
    this.engelliler.add(ad);
    this.kok.querySelectorAll(`li[data-ad="${CSS.escape(ad)}"]`).forEach((e) => e.remove());
  }

  private async gecmis() {
    const r = await al<Mesaj[]>("/api/mesajlar");
    if (r.ok) this.liste.replaceChildren(...(r.veri as Mesaj[]).map((m) => this.satir(m)).reverse());
    const g = await al<Mesaj[]>("/api/mesajlar/genel");
    if (g.ok) this.genelListe.replaceChildren(...(g.veri as Mesaj[]).map((m) => this.satir(m)).reverse());
  }

  async baslat(kullanici: string, atildi: () => void) {
    if (this.baglanti) return;
    this.kimlik = kullanici; this.atildi = atildi;
    const e = await al<string[]>("/api/engellediklerim"); this.engelliler = new Set(e.ok ? e.veri ?? [] : []);
    const b = new signalR.HubConnectionBuilder().withUrl("/hub/oda").withAutomaticReconnect().build();
    b.on("Mesaj", (m: Mesaj) => {
      if (this.engelliler.has(m.ad)) return;
      const s = m.kanal === "genel" ? "genel" : "kabile";
      (s === "genel" ? this.genelListe : this.liste).prepend(this.satir(m));                                  // en yeni üstte; liste ters sıralı gösterilir
      if (this.sekme !== s && m.ad !== this.kimlik) { this.okunmamis[s]++; this.sekmeYaz(); }
    });
    b.on("Atildin", () => { this.durdur(); this.atildi(); });
    b.onreconnected(() => this.gecmis());                               // bağlantı koptuysa eksikleri çek
    this.baglanti = b;
    await b.start();
    await this.gecmis();
  }

  async durdur() { const b = this.baglanti; this.baglanti = null; this.liste.replaceChildren(); this.genelListe.replaceChildren(); await b?.stop(); }
}
