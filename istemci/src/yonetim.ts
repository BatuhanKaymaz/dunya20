import { al, gonder } from "./api";
import { h } from "./h";

/** Bir oyuncuyu (isteğe bağlı bir mesajıyla) yöneticilere şikâyet eder. */
export async function sikayetEt(hedef: string, mesajId?: number) {
  const neden = window.prompt(`@${hedef} için şikâyet nedeni (3–300 karakter):`);
  if (neden === null) return;
  const r = await gonder("/api/sikayet", { hedef, neden, mesajId });
  window.alert(r.ok ? "Şikâyetin yöneticilere iletildi." : r.veri?.hata ?? "Gönderilemedi.");
}

/** Site duyurusu: tüm ekranların üstünde ince bir şerit; dakikada bir yenilenir. */
export function duyuruBaslat() {
  const serit = h("div", { sinif: "duyuru", role: "status", hidden: true });
  document.body.append(serit);
  const yukle = async () => { const r = await al<{ metin: string | null }>("/api/duyuru"); const m = r.ok ? r.veri?.metin : null; serit.hidden = !m; serit.textContent = m ? "📢 " + m : ""; document.body.classList.toggle("duyurulu", !!m); };
  void yukle(); setInterval(() => { if (!document.hidden) void yukle(); }, 60_000);
}

type Sikayet = { id: number; kimden: string; hedef: string; neden: string; zaman: string; mesaj: string | null; hedefEngelli: boolean; hedefSikayetSayisi: number };
type Engelli = { ad: string; sebep: string | null; bitis: string | null };

/** Site yöneticisi sayfası: duyuru, şikâyetler, engelliler. */
export function yoneticiSayfasi(geri: () => void): HTMLElement {
  const hata = h("p", { sinif: "hata", role: "alert" });
  const govde = h("div", { style: "display:grid;gap:16px" });
  const islem = async (yol: string, veri: unknown) => { const r = await gonder(yol, veri); hata.textContent = r.ok ? "" : r.veri?.hata ?? "Yapılamadı."; await yukle(); };
  async function yukle() {
    const [s, e, d] = await Promise.all([al<Sikayet[]>("/api/yonetici/sikayetler"), al<Engelli[]>("/api/yonetici/engelliler"), al<{ metin: string | null }>("/api/duyuru")]);
    const duyuru = h("textarea", { rows: "2", maxlength: "300", "aria-label": "Duyuru metni" }); duyuru.value = d.veri?.metin ?? "";
    const sikayetler = (s.veri ?? []).map((x) => {
      const karar = h("input", { type: "text", maxlength: "200", placeholder: "Karar (isteğe bağlı)", "aria-label": "Karar" });
      return h("li", { sinif: "sikayet" },
        h("div", null, h("b", null, `@${x.kimden} → @${x.hedef}`), h("small", { sinif: "not" }, ` · ${new Date(x.zaman).toLocaleString("tr-TR")} · bu oyuncuya ${x.hedefSikayetSayisi} şikâyet`),
          h("p", null, x.neden), x.mesaj ? h("p", { sinif: "not" }, "Mesaj: “" + x.mesaj + "”") : null, x.hedefEngelli ? h("p", { sinif: "bilgi" }, "Bu oyuncu zaten engelli.") : null),
        karar,
        h("div", { sinif: "sefsatir" },
          h("button", { sinif: "kucuk", onclick: () => islem("/api/yonetici/sikayet-kapat", { id: x.id, karar: karar.value }) }, "Kapat"),
          h("button", { sinif: "kucuk ikincil", onclick: async () => { await islem("/api/yonetici/engelle", { hedef: x.hedef, sebep: karar.value || x.neden, saat: 24 }); await islem("/api/yonetici/sikayet-kapat", { id: x.id, karar: karar.value || "24 saat engellendi" }); } }, "24 sa engelle"),
          h("button", { sinif: "kucuk ikincil", onclick: async () => { if (confirm(`@${x.hedef} süresiz engellensin mi?`)) { await islem("/api/yonetici/engelle", { hedef: x.hedef, sebep: karar.value || x.neden, saat: 0 }); await islem("/api/yonetici/sikayet-kapat", { id: x.id, karar: karar.value || "Süresiz engellendi" }); } } }, "Süresiz engelle")));
    });
    govde.replaceChildren(
      h("section", { sinif: "panel" }, h("h2", null, "Site duyurusu"), h("p", { sinif: "not" }, "Tüm oyunculara üstte görünür. Boş bırakıp kaydedersen kalkar."), duyuru,
        h("div", { sinif: "sefsatir" }, h("button", { sinif: "kucuk", onclick: () => islem("/api/yonetici/duyuru", { metin: duyuru.value }) }, "Kaydet"))),
      h("section", { sinif: "panel" }, h("h2", null, `Açık şikâyetler (${sikayetler.length})`), sikayetler.length ? h("ul", { sinif: "liste" }, ...sikayetler) : h("p", { sinif: "not" }, "Açık şikâyet yok.")),
      h("section", { sinif: "panel" }, h("h2", null, "Engelli hesaplar"), (e.veri ?? []).length ? h("ul", { sinif: "liste" }, ...(e.veri ?? []).map((x) => h("li", null,
        h("span", { sinif: "kim" }, `@${x.ad}`, h("small", { sinif: "not" }, ` ${x.sebep ?? ""} · ${x.bitis ? "bitiş: " + new Date(x.bitis).toLocaleString("tr-TR") : "süresiz"}`)),
        h("button", { sinif: "kucuk ikincil", onclick: () => islem("/api/yonetici/engel-kaldir", { hedef: x.ad }) }, "Engeli kaldır")))) : h("p", { sinif: "not" }, "Engelli hesap yok.")));
  }
  void yukle();
  return h("div", { style: "display:grid;gap:16px" }, h("div", { sinif: "sefsatir" }, h("h1", null, "Yönetici paneli"), h("button", { sinif: "ikincil kucuk", onclick: geri }, "← Geri")), hata, govde);
}
