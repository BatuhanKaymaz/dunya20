import * as signalR from "@microsoft/signalr";
import { al } from "./api";
import { avatar } from "./gorunum";
import { h } from "./h";
import { sikayetEt } from "./yonetim";

type Mesaj = { id: number; ad: string; metin: string | null; zaman: string };

/** Sohbet paneli yalnızca bir kez kurulur; oda ekranı yenilense de düğüm ve bağlantı korunur. */
export class Sohbet {
  readonly kok: HTMLElement;
  private liste = h("ul", { sinif: "mesajlar", "aria-live": "polite" });
  private hata = h("p", { sinif: "hata", role: "alert" });
  private girdi = h("input", { name: "metin", maxlength: "500", autocomplete: "off", placeholder: "Kabileye yaz…", "aria-label": "Mesaj", required: true });
  private baglanti: signalR.HubConnection | null = null;
  private kimlik = "";
  private atildi: () => void = () => {};

  constructor() {
    const form = h("form", {
      onsubmit: async (e) => {
        e.preventDefault();
        const metin = this.girdi.value.trim();
        if (!metin || !this.baglanti) return;
        this.girdi.value = "";
        try { await this.baglanti.invoke("Yaz", metin); this.hata.textContent = ""; }
        catch (x) { this.girdi.value = metin; this.hata.textContent = String((x as Error).message).replace(/^.*HubException: /, ""); }
      },
    }, this.girdi, h("button", null, "Gönder"));
    this.kok = h("section", { sinif: "panel" }, h("h2", null, "Ateş başı"), this.liste, form, this.hata);
  }

  private satir(m: Mesaj): HTMLElement {
    return h("li", { sinif: m.ad === this.kimlik ? "benim" : "", "data-id": m.id },
      avatar(m.ad, 34), h("div", { sinif: "balon" }, h("b", null, "@" + m.ad), " ", h("small", { sinif: "not" }, new Date(m.zaman).toLocaleTimeString("tr-TR", { hour: "2-digit", minute: "2-digit" })),
        h("div", null, m.metin ?? h("i", { sinif: "not" }, "Mesaj silindi.")), m.ad !== this.kimlik && m.metin ? h("button", { sinif: "kucuk ikincil sik", title: "Yöneticilere şikâyet et", "aria-label": "Şikâyet et", onclick: () => void sikayetEt(m.ad, m.id) }, "⚑") : null));
  }

  private async gecmis() {
    const r = await al<Mesaj[]>("/api/mesajlar");
    if (r.ok) this.liste.replaceChildren(...(r.veri as Mesaj[]).map((m) => this.satir(m)).reverse());
  }

  async baslat(kullanici: string, atildi: () => void) {
    if (this.baglanti) return;
    this.kimlik = kullanici; this.atildi = atildi;
    const b = new signalR.HubConnectionBuilder().withUrl("/hub/oda").withAutomaticReconnect().build();
    b.on("Mesaj", (m: Mesaj) => this.liste.prepend(this.satir(m)));     // en yeni üstte; liste ters sıralı gösterilir
    b.on("Atildin", () => { this.durdur(); this.atildi(); });
    b.onreconnected(() => this.gecmis());                               // bağlantı koptuysa eksikleri çek
    this.baglanti = b;
    await b.start();
    await this.gecmis();
  }

  async durdur() { const b = this.baglanti; this.baglanti = null; this.liste.replaceChildren(); await b?.stop(); }
}
