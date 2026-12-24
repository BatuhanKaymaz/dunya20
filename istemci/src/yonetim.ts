import { al, gonder } from "./api";
import { h } from "./h";

/** Bir oyuncuyu (isteğe bağlı bir mesajıyla) yöneticilere şikâyet eder: neden seçilir, istenirse açıklama yazılır. */
export function sikayetEt(hedef: string, mesajId?: number): Promise<void> {
  return new Promise((bitti) => {
    const nedenler = ["Hakaret ya da küfür", "Taciz", "Spam", "Hile", "Uygunsuz içerik", "Diğer"];
    let secim = nedenler[0]!;
    const detay = h("textarea", { rows: "3", maxlength: "250", placeholder: "Ek açıklama (isteğe bağlı)", "aria-label": "Ek açıklama" });
    const hata = h("p", { sinif: "hata", role: "alert" });
    const chips = nedenler.map((n) => h("button", { type: "button", sinif: "gorev-sec" + (n === secim ? " secili" : ""), "aria-pressed": String(n === secim),
      onclick: () => { secim = n; chips.forEach((c) => { const ac = c.dataset.neden === n; c.classList.toggle("secili", ac); c.setAttribute("aria-pressed", String(ac)); }); } }, n));
    chips.forEach((c, i) => (c.dataset.neden = nedenler[i]!));
    const kapat = () => { document.removeEventListener("keydown", tus); perde.remove(); bitti(); };
    const tus = (e: KeyboardEvent) => { if (e.key === "Escape") kapat(); };
    const gonderDugme = h("button", { onclick: async () => {
      gonderDugme.disabled = true;
      const ek = detay.value.trim(), neden = ek ? `${secim}: ${ek}` : secim;
      const r = await gonder("/api/sikayet", { hedef, neden, mesajId });
      if (!r.ok) { hata.textContent = r.veri?.hata ?? "Gönderilemedi."; gonderDugme.disabled = false; return; }
      kutu.replaceChildren(h("h2", null, "✅ İletildi"), h("p", { sinif: "not" }, "Şikâyetin yöneticilere ulaştı. İncelenecek; teşekkürler."), h("button", { onclick: kapat }, "Tamam"));
    } }, "Gönder");
    const kutu = h("div", { sinif: "mini-kutu", role: "dialog", "aria-modal": "true", "aria-label": `@${hedef} şikâyeti` },
      h("h2", null, `@${hedef} şikâyeti`), h("p", { sinif: "not" }, "Neden şikâyet ediyorsun? Yöneticiler inceleyip karar verir. Yanlış şikâyetler hesabına zarar verebilir."),
      h("div", { sinif: "sik-nedenler" }, ...chips), detay, hata, h("div", { sinif: "sefsatir" }, gonderDugme, h("button", { sinif: "ikincil kucuk", onclick: kapat }, "Vazgeç")));
    const perde = h("div", { sinif: "mini-perde", onclick: (e) => { if (e.target === perde) kapat(); } }, kutu);
    document.addEventListener("keydown", tus);
    document.body.append(perde);
    chips[0]!.focus();
  });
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
/** Canlı bildirim: herkese, bir kabileye ya da tek oyuncuya; zil listesine yazılır, oyunda olanlara anında düşer. */
function bildirimKutusu(): HTMLElement {
  const kime = h("select", { "aria-label": "Kime" }, h("option", { value: "herkes" }, "Herkese"), h("option", { value: "kabile" }, "Bir kabileye"), h("option", { value: "oyuncu" }, "Tek oyuncuya"));
  const ad = h("input", { type: "text", maxlength: "40", placeholder: "Kabile adı ya da oyuncu adı", "aria-label": "Hedef adı" });
  const metin = h("textarea", { rows: "2", maxlength: "190", placeholder: "Mesaj (en çok 190 karakter)", "aria-label": "Mesaj" });
  const sonuc = h("p", { sinif: "bilgi", role: "status" }), hata = h("p", { sinif: "hata", role: "alert" });
  const guncelle = () => { ad.hidden = (kime as HTMLSelectElement).value === "herkes"; };
  kime.addEventListener("change", guncelle); guncelle();
  return h("section", { sinif: "panel" }, h("h2", null, "📣 Canlı bildirim gönder"), h("p", { sinif: "not" }, "Mesaj oyuncuların zil listesine yazılır; oyunda olanlara anında bildirim olarak düşer."),
    kime, ad, metin, hata, sonuc, h("div", { sinif: "sefsatir" }, h("button", { sinif: "kucuk", onclick: async () => {
      hata.textContent = ""; sonuc.textContent = "";
      const r = await gonder("/api/yonetici/bildirim", { kime: (kime as HTMLSelectElement).value, ad: (ad as HTMLInputElement).value, metin: (metin as HTMLTextAreaElement).value });
      if (!r.ok) { hata.textContent = r.veri?.hata ?? "Gönderilemedi."; return; }
      sonuc.textContent = `${r.veri.gonderilen} kişiye gönderildi.`; (metin as HTMLTextAreaElement).value = "";
    } }, "Gönder")));
}

/** E-posta ayarı: kullanılan sunucu (şifre gösterilmez) ve test iletisi. */
function epostaKutusu(): HTMLElement {
  const durum = h("p", { sinif: "not" }, "Yükleniyor…");
  const kime = h("input", { type: "email", maxlength: "120", placeholder: "Test iletisi gidecek adres", "aria-label": "Test e-postası adresi" });
  const sonuc = h("p", { sinif: "bilgi", role: "status" }), hata = h("p", { sinif: "hata", role: "alert" });
  void al<{ smtp: boolean; sunucu: string | null; port: string; gonderen: string | null }>("/api/yonetici/eposta-durum").then((r) => {
    const v = r.veri; durum.textContent = !r.ok || !v ? "Durum alınamadı." : v.smtp ? `✅ Ayarlı: ${v.sunucu}:${v.port} · gönderen: ${v.gonderen}` : "⚠ E-posta sunucusu ayarlı değil: doğrulama ve şifre sıfırlama e-postaları gönderilmez.";
  });
  return h("section", { sinif: "panel" }, h("h2", null, "✉ E-posta ayarı"), durum, kime, hata, sonuc,
    h("div", { sinif: "sefsatir" }, h("button", { sinif: "kucuk", onclick: async () => {
      hata.textContent = ""; sonuc.textContent = "";
      const r = await gonder("/api/yonetici/eposta-test", { kime: (kime as HTMLInputElement).value });
      if (!r.ok) { hata.textContent = r.veri?.hata ?? "Gönderilemedi."; return; }
      sonuc.textContent = "Test iletisi gönderildi; gelen kutunu (ve gereksiz kutusunu) kontrol et.";
    } }, "Test iletisi gönder")));
}

export function yoneticiSayfasi(geri: (() => void) | null): HTMLElement {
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
      bildirimKutusu(),
      epostaKutusu(),
      h("section", { sinif: "panel" }, h("h2", null, `Açık şikâyetler (${sikayetler.length})`), sikayetler.length ? h("ul", { sinif: "liste" }, ...sikayetler) : h("p", { sinif: "not" }, "Açık şikâyet yok.")),
      h("section", { sinif: "panel" }, h("h2", null, "Engelli hesaplar"), (e.veri ?? []).length ? h("ul", { sinif: "liste" }, ...(e.veri ?? []).map((x) => h("li", null,
        h("span", { sinif: "kim" }, `@${x.ad}`, h("small", { sinif: "not" }, ` ${x.sebep ?? ""} · ${x.bitis ? "bitiş: " + new Date(x.bitis).toLocaleString("tr-TR") : "süresiz"}`)),
        h("button", { sinif: "kucuk ikincil", onclick: () => islem("/api/yonetici/engel-kaldir", { hedef: x.ad }) }, "Engeli kaldır")))) : h("p", { sinif: "not" }, "Engelli hesap yok.")));
  }
  void yukle();
  return h("div", { style: "display:grid;gap:16px" }, h("div", { sinif: "sefsatir" }, h("h1", null, "Yönetici paneli"), geri ? h("button", { sinif: "ikincil kucuk", onclick: geri }, "← Geri") : null), hata, govde);
}
