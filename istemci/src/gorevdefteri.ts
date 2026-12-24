import { gonder } from "./api";
import type { AnlikGorev } from "./alanoyunu";
import { h } from "./h";
import { cagHedefiKutusu, odulYaz, ortakGorevKutusu, type Koy } from "./gorevler";

/** Büyük görev penceresi (MMO görev defteri gibi): solda kategoriler, sağda ayrıntı. Panelde yalnızca bina, elçilik ve özel süreli görevler kalır; gerisi burada. */
export type DefterIslev = {
  anlikAc: (g: AnlikGorev) => void;
  istekAc: (id: number) => void;
  sizmaAc: (odaId: number) => void;
  ekipAc?: () => void;
  /** İşlemden sonra köy yeniden yüklenir ve defter aynı kategoride yeniden açılır. */
  yenile: (kategori: string) => Promise<void>;
};

const TUR: Record<string, string> = { ot: "🌿 Ot", yiyecek: "🍖 Yiyecek", odun: "🪵 Odun", tas: "🪨 Taş" };
const ODUL_AD: Record<string, string> = { yiyecek: "🍖 yiyecek", odun: "🪵 odun", tas: "🪨 taş", ot: "🌿 şifalı ot", kesif: "✨ keşif puanı", diplomasi: "🕊 diplomasi", ordu: "⚔ ordu gücü" };

export function gorevDefteri(k: Koy, hata: HTMLElement, i: DefterIslev, kapat: () => void, ilk = "anlik"): HTMLElement {
  const fark = new Date(k.sunucuSaati).getTime() - Date.now();
  const git = (yol: string, govde?: unknown, kat = ilk) => async () => { const r = await gonder(yol, govde); hata.textContent = r.ok ? "" : r.veri?.hata ?? "Yapılamadı."; await i.yenile(kat); };
  const al = k.anlik, acik = k.acikGorev, istekler = k.istekler ?? [];
  const u = k.ben.ustalik, yuzde = u.sonraki ? Math.min(100, Math.round(((u.puan - u.onceki) / (u.sonraki - u.onceki)) * 100)) : 100;

  const bolum = (baslik: string, ...cocuk: (HTMLElement | null | false)[]) => h("div", { sinif: "defter-bolum" }, h("h3", null, baslik), ...cocuk);
  const kart = (ad: string, alt: string, odul: string, dugme: HTMLElement | null, kilitli = false) =>
    h("div", { sinif: "defter-gorev" + (kilitli ? " kilitli" : "") }, h("div", null, h("b", null, ad), h("small", { sinif: "not" }, alt), h("span", { sinif: "defter-odul" }, odul)), dugme);

  // 1) Anlık görev zinciri
  const anlikSayfa = () => al
    ? bolum(`⚡ Anlık görev zinciri · ${al.adim}/${al.toplam}${al.tur > 1 ? ` · ${al.tur}. tur` : ""}`,
        h("div", { sinif: "anlik-adimlar", "aria-hidden": "true" }, ...Array.from({ length: al.toplam }, (_, n) => h("i", { sinif: n + 1 < al.adim ? "bitti" : n + 1 === al.adim ? "simdi" : "" }))),
        kart(`${al.gorev.simge} ${al.gorev.ad}`, al.gorev.aciklama, `Ödül: ${al.gorev.odul} ${ODUL_AD[al.gorev.odulTuru] ?? al.gorev.odulTuru}`, h("button", { onclick: () => { kapat(); i.anlikAc(al.gorev); } }, "Göreve çık ▶")),
        h("small", { sinif: "not" }, `${k.oda.mevsimSimge} ${k.oda.mevsimIpucu}`),
        h("h4", null, "Sıradaki görevler"),
        ...(al.siradakiler ?? []).map((s, n) => kart(`${al.adim + n + 1}. ${s}`, "Önceki görev bitince açılır", "", null, true)))
    : bolum("⚡ Anlık görevler", h("p", { sinif: "not" }, "Mesleğinin anlık görev zinciri yok. Süreli görevlere bak."));

  // 2) Yardımlaşma
  const yardimSayfa = () => bolum("🙋 Yardımlaşma",
    h("p", { sinif: "not" }, "İhtiyacın varsa iste; ilgili meslekler bildirim alır. Başkasının isteğine yardım edersen ödül kazanırsın."),
    h("div", { sinif: "yardim-dugmeler" }, ...Object.entries(TUR).map(([t, ad]) => h("button", { sinif: "kucuk ikincil", onclick: git("/api/istek", { tur: t }, "yardim") }, `${ad} iste`)),
      acik && !acik.hazir ? h("button", { sinif: "kucuk ikincil", onclick: git("/api/istek/sure", undefined, "yardim") }, "⏳ Görevime yardım iste") : null),
    h("h4", null, `Açık istekler (${istekler.length})`),
    ...(istekler.length ? istekler.map((x) => kart(x.tur === "sure" ? `@${x.isteyen}: görev süresine yardım` : `@${x.isteyen}: ${TUR[x.tur] ?? x.tur}`, `${Math.floor(x.karsilanan)}/${x.miktar}`, x.benim ? "senin isteğin" : "",
      x.benim || !x.yardimEdebilir ? null : h("button", { sinif: "kucuk", onclick: () => { kapat(); i.istekAc(x.id); } }, "Yardım et ▶"))) : [h("p", { sinif: "not" }, "Şu an açık istek yok.")]));

  // 3) Gizli operasyon (casus)
  const gizliSayfa = () => {
    const sec = h("select", { "aria-label": "Hedef kabile" }, ...(k.casusHedefler ?? []).map((x) => h("option", { value: String(x.id) }, x.ad)));
    return bolum("🕵️ Gizli operasyon", h("p", { sinif: "not" }, "Başka bir kabileye gizlice sız: ambarından eşya al, belge bul. Kimliğin herkese çırak görünür."),
      (k.casusHedefler ?? []).length ? h("div", { sinif: "yardim-dugmeler" }, sec, h("button", { sinif: "kucuk", onclick: () => { kapat(); i.sizmaAc(Number((sec as HTMLSelectElement).value)); } }, "🕵️ Sız ▶")) : h("p", { sinif: "not" }, "Henüz sızılacak başka kabile yok."));
  };

  // 4) Süreli görevler (tümü)
  const sureliSayfa = () => {
    const liste = k.gorevler;
    return bolum("⏳ Süreli görevler",
      h("p", { sinif: "not" }, "Bekleyerek tamamlanır. Günlük hakkın: ", h("b", null, "●".repeat(k.kalanHak) + "○".repeat(Math.max(0, 2 - k.kalanHak)))),
      acik ? kart(`▶ ${acik.ad}`, acik.hazir ? "Bitti, ödülünü topla." : "Devam ediyor", "", h("button", { disabled: !acik.hazir, onclick: git("/api/gorev/topla", undefined, "sureli") }, "Topla")) : null,
      ...liste.map((g) => kart(g.ad, `${g.saat} saat · ${g.aciklama}`, g.kod === "bina_yukselt" ? `Emir: ${k.binalar.find((b) => b.tur === k.oda.yukseltHedefi)?.ad ?? "halk oylamasıyla belirlenir"} +1 seviye` : `Ödül: ${odulYaz(g)}`,
        g.kilit ? h("small", { sinif: "not" }, "🔒 " + g.kilit) : h("button", { sinif: "kucuk", disabled: !!acik || k.kalanHak === 0, onclick: git("/api/gorev/basla", { kod: g.kod }, "sureli") }, "Başlat"), !!g.kilit)));
  };

  // 5) Çağ hedefi, ustalık, köy bilgisi
  const cagSayfa = () => bolum("🏁 Çağ hedefi", cagHedefiKutusu(k, true) ?? h("p", { sinif: "not" }, "Son çağdasınız."));
  const ustalikSayfa = () => bolum("🏅 Ustalık", h("b", null, u.unvan), h("small", { sinif: "not" }, `Ustalık ${u.seviye}. seviye · ödüller +%${(u.seviye - 1) * 5}${u.sonraki ? ` · sonraki seviyeye ${u.sonraki - u.puan} puan` : " · en üst seviye"}`), h("div", { sinif: "cubuk" }, h("i", { style: `width:${yuzde}%` })));
  const bilgiSayfa = () => bolum("📊 Köy bilgisi",
    k.katki.length ? h("div", null, h("h4", null, "Bu haftanın emektarları"), h("ul", { sinif: "liste" }, ...k.katki.map((x, n) => h("li", null, h("span", { sinif: "kim" }, `${["🥇", "🥈", "🥉"][n] ?? "•"} @${x.ad}`), h("small", { sinif: "not" }, `${x.sayi} görev`))))) : h("p", { sinif: "not" }, "Henüz kayıt yok."),
    k.olasiliklar.length ? h("div", null, h("h4", null, "Yaklaşan tehlikeler"), h("ul", { sinif: "liste" }, ...k.olasiliklar.map((o) => h("li", null, h("span", { sinif: "kim" }, `${o.yil}. yıl · ${o.ad}`), h("small", { sinif: "not" }, `ihtimal %${o.olasilik}`))))) : null);

  const kategoriler: { id: string; simge: string; ad: string; sayi?: number; goster: () => HTMLElement }[] = [
    ...(k.oda.ortak ? [{ id: "ortak", simge: "📣", ad: "Ortak görev", sayi: 1, goster: () => bolum("📣 Kabilenin ortak görevi", ortakGorevKutusu(k)) }] : []),
    { id: "anlik", simge: "⚡", ad: "Anlık görevler", sayi: al ? 1 : 0, goster: anlikSayfa },
    { id: "sureli", simge: "⏳", ad: "Süreli görevler", sayi: k.gorevler.filter((g) => !g.kilit).length, goster: sureliSayfa },
    { id: "yardim", simge: "🙋", ad: "Yardımlaşma", sayi: istekler.length, goster: yardimSayfa },
    ...(k.ben.meslek === "casus" ? [{ id: "gizli", simge: "🕵️", ad: "Gizli operasyon", goster: gizliSayfa }] : []),
    { id: "cag", simge: "🏁", ad: "Çağ hedefi", goster: cagSayfa },
    { id: "ustalik", simge: "🏅", ad: "Ustalık", goster: ustalikSayfa },
    { id: "bilgi", simge: "📊", ad: "Köy bilgisi", goster: bilgiSayfa },
  ];
  const sag = h("div", { sinif: "defter-sag" });
  const sol = h("nav", { sinif: "defter-sol", "aria-label": "Görev kategorileri" });
  const sec = (id: string) => {
    const kat = kategoriler.find((c) => c.id === id) ?? kategoriler[0]!;
    sag.replaceChildren(kat.goster());
    sol.querySelectorAll("button").forEach((b) => b.classList.toggle("secili", b.dataset.kat === kat.id));
  };
  sol.append(...kategoriler.map((c) => h("button", { sinif: "defter-kat", "data-kat": c.id, onclick: () => sec(c.id) }, h("span", null, `${c.simge} ${c.ad}`), c.sayi ? h("b", { sinif: "defter-sayi" }, String(c.sayi)) : null)));
  sec(ilk);
  const perde = h("div", { sinif: "defter-perde", onclick: (e) => { if (e.target === perde) kapat(); } },
    h("div", { sinif: "defter", role: "dialog", "aria-modal": "true", "aria-label": "Görev defteri" },
      h("div", { sinif: "defter-ust" }, h("h2", null, "📜 Görev defteri"), h("span", { sinif: "not" }, `${k.oda.cagAdi} · ${k.oda.yil}. yıl`), h("button", { sinif: "kucuk ikincil", onclick: kapat, "aria-label": "Kapat" }, "✕")),
      h("div", { sinif: "defter-govde" }, sol, sag)));
  void fark;
  return perde;
}
