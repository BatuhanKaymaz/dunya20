import { gonder } from "./api";
import { h } from "./h";

export type Gorev = { kod: string; ad: string; saat: number; odul: string; miktar: number; bedel: string | null; bedelMiktar: number; aciklama: string; kilit: string | null };
export type Acik = { kod: string; ad: string; bitis: string; hazir: boolean } | null;
export type Koy = {
  oda: { yil: number; cag: string; gelisim: number; gelisimHedef: number; yiyecek: number; odun: number; tas: number; ot: number; kesifPuani: number; barinak: number; halk: number; moral: number; suru: number; ipucu: string | null; yukseltHedefi: string | null; benSef: boolean; kesifler: string[]; orduGucu: number; askerSayisi: number; diplomasi: number; toplantiHazir: boolean; toplantiBitis: string | null; ekipEmriHazir: boolean; ekipEmriBitis: string | null };
  binalar: { tur: string; ad: string; seviye: number; maks: number }[];
  ekipSecenekleri: { meslek: string; kisi: number; gorevler: { kod: string; ad: string; saat: number; odul: string; miktar: number; bedel: string | null; bedelMiktar: number; aciklama: string; kilit: string | null }[] }[];
  kesifAgaci: { kod: string; ad: string; bedel: number; onKosul: string | null; etki: string; yapildi: boolean }[];
  gorevler: Gorev[]; acikGorev: Acik; kalanHak: number; sunucuSaati: string;
  calisanlar: { ad: string; gorev: string; bitis: string; meslek: string }[];
  uyeler: { ad: string; meslek: string }[];
  meslekler: { kod: string; ad: string; cag: number }[];
  binaOylamasi: { id: number; acik: boolean; kapanis: string; sonuc: string | null; benimOyum: string | null; secenekler: { tur: string; ad: string; seviye: number; oy: number | null }[] } | null;
};

const ODUL: Record<string, string> = { yiyecek: "🍖 yiyecek", odun: "🪵 odun", tas: "🪨 taş", ot: "🌿 şifalı ot", kesif: "✨ keşif puanı", barinak: "🛖 barınak", moral: "🙂 moral", bina: "🏗 bina seviyesi", ipucu: "👁 ipucu", sefer: "🧭 keşif ve yiyecek", ordu: "⚔ ordu gücü", devriye: "⚔ ordu gücü ve moral", diplomasi: "🕊 diplomasi puanı" };
const BEDEL: Record<string, string> = { odun: "odun", tas: "taş", yiyecek: "yiyecek", ot: "ot" };
/** "34 🍖 yiyecek" gibi okunur ödül ve bedel metni. */
export const odulYaz = (g: { odul: string; miktar: number; bedel: string | null; bedelMiktar: number }) =>
  `${g.miktar ? g.miktar + " " : ""}${ODUL[g.odul] ?? g.odul}${g.bedel ? ` · bedel: ${g.bedelMiktar} ${BEDEL[g.bedel] ?? g.bedel}` : ""}`;
export const sure = (sn: number) => { const s = Math.max(0, Math.ceil(sn)); const sa = Math.floor(s / 3600), d = Math.floor((s % 3600) / 60); return sa ? `${sa} sa ${d} dk` : d ? `${d} dk ${s % 60} sn` : `${s} sn`; };

export function gorevPaneli(k: Koy, hata: HTMLElement, yenile: () => Promise<void>, ekipAc?: () => void): HTMLElement {
  const fark = new Date(k.sunucuSaati).getTime() - Date.now();          // sunucu saati ile bu cihazın farkı
  const git = (yol: string, govde?: unknown) => async () => { const r = await gonder(yol, govde); hata.textContent = r.ok ? "" : r.veri?.hata ?? "Yapılamadı."; await yenile(); };
  if (k.oda.benSef) {
    return h("section", { sinif: "panel" }, h("h2", null, "Şefin işi: diplomasi"),
      h("p", { sinif: "not" }, "Şefin görev çubuğu yoktur. Diplomasi puanı iki yoldan kendiliğinden işlenir:"),
      h("ul", { sinif: "liste" }, h("li", null, "🗳 Bina oylaması açmak: danışma kurulu sayılır (+2)"), h("li", null, "🕊 Müzakere toplantısı yapmak (+6, 7 saatte bir)")),
      h("p", { sinif: "bilgi" }, `Diplomasi puanı: ${Math.floor(k.oda.diplomasi)}`),
      h("button", { disabled: !k.oda.toplantiHazir, onclick: git("/api/sef/toplanti") }, k.oda.toplantiHazir ? "Müzakere toplantısı yap" : "Toplantı bekleniyor"),
      ekipAc && h("button", { sinif: "ikincil", onclick: ekipAc }, "📣 Ekibe görev ver (7 saatte bir)"),
      !k.oda.toplantiHazir && k.oda.toplantiBitis && h("p", { sinif: "not" }, "Sonraki toplantıya: ", h("b", { "data-bitis": k.oda.toplantiBitis, "data-fark": String(fark) }, "")));
  }
  const acik = k.acikGorev;
  const kalan = acik ? h("b", { "data-bitis": acik.bitis, "data-fark": String(fark) }, "") : null;
  const ust = acik
    ? h("div", { sinif: "acikgorev" }, h("div", null, h("b", null, acik.ad), h("p", { sinif: "not" }, acik.hazir ? "Görev bitti, ödülünü topla." : "Devam ediyor: ", kalan)),
        h("button", { disabled: !acik.hazir, onclick: git("/api/gorev/topla") }, "Topla"))
    : h("p", { sinif: "not" }, "Şu an açık görevin yok.");
  return h("section", { sinif: "panel" }, h("h2", null, "Görevim"),
    h("p", { sinif: "not" }, "Kalan hakkın: ", h("b", null, "●".repeat(k.kalanHak) + "○".repeat(Math.max(0, 2 - k.kalanHak))), " (günde 2 görev)"), ust,
    h("ul", { sinif: "gorevler" }, ...k.gorevler.map((g) => h("li", { sinif: g.kilit ? "kilitli" : "" },
      h("div", null, h("b", null, g.ad), h("small", { sinif: "not" }, ` · ${g.saat} saat`), h("p", { sinif: "not" }, g.aciklama),
        h("p", { sinif: "odul" }, g.kod === "bina_yukselt" ? `Emir: ${k.binalar.find((b) => b.tur === k.oda.yukseltHedefi)?.ad ?? "halk oylamasıyla belirlenir"} +1 seviye` : `Ödül: ${g.miktar ? g.miktar + " " : ""}${ODUL[g.odul] ?? g.odul}`, g.bedel ? ` · Bedel: ${g.bedelMiktar} ${BEDEL[g.bedel] ?? g.bedel}` : "")),
      g.kilit ? h("small", { sinif: "not" }, "🔒 " + g.kilit) : h("button", { sinif: "kucuk", disabled: !!acik || k.kalanHak === 0, onclick: git("/api/gorev/basla", { kod: g.kod }) }, "Başlat")))));
}

/** Geri sayımlar her saniye yalnızca metni günceller; ekran yeniden çizilmez. */
export function geriSayim() {
  document.querySelectorAll<HTMLElement>("[data-bitis]").forEach((e) => {
    const kalan = (new Date(e.dataset.bitis!).getTime() - (Date.now() + Number(e.dataset.fark))) / 1000;
    e.textContent = kalan > 0 ? sure(kalan) : "bitti";
  });
}
