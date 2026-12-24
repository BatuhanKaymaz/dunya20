import { gonder } from "./api";
import type { AnlikGorev } from "./alanoyunu";
import { h } from "./h";

export type Gorev = { kod: string; ad: string; saat: number; odul: string; miktar: number; bedel: string | null; bedelMiktar: number; aciklama: string; kilit: string | null; seviye: number; cagri: boolean };
export type Takas = { id: number; oda: number; ad: string; verTur: string; verMiktar: number; isteTur: string; isteMiktar: number };
export type Acik = { kod: string; ad: string; bitis: string; hazir: boolean; bonus: number; miniOynandi: boolean; sefVerdi: boolean } | null;
export type Koy = {
  oda: { yil: number; cag: string; gelisim: number; gelisimHedef: number; yiyecek: number; odun: number; tas: number; ot: number; kesifPuani: number; barinak: number; hazine: number; cagAdi: string; halk: number; moral: number; suru: number; ipucu: string | null; yukseltHedefi: string | null; benSef: boolean; kesifler: string[]; orduGucu: number; askerSayisi: number; asker: number; silah: number; belge: number; olaylar: string[]; ortak?: { tur: string; ad: string; hedef: number; ilerleme: number; bitis: string } | null; mevsim: string; mevsimAd: string; mevsimSimge: string; mevsimIpucu: string; diplomasi: number; toplantiHazir: boolean; toplantiBitis: string | null; ekipEmriHazir: boolean; ekipEmriBitis: string | null; yilBitis: string | null };
  binalar: { tur: string; ad: string; seviye: number; maks: number }[];
  ekipSecenekleri: { meslek: string; kisi: number; gorevler: { kod: string; ad: string; saat: number; seviye: number; odul: string; miktar: number; bedel: string | null; bedelMiktar: number; aciklama: string; kilit: string | null }[] }[];
  ben: { meslek: string; durum: string; evrim?: { kod: string; ad: string }[]; ustalik: { puan: number; seviye: number; sonraki: number | null; onceki: number; unvan: string; minioyun: string | null } };
  bildirimSayisi: number;
  secim: { id: number; tip: "guven" | "secim"; acik: boolean; kapanis: string; sonuc: string | null; benimOyum: string | null; adayim: boolean; secenekler: { id: string; ad: string; oy: number | null }[] } | null;
  sonRapor: { yil: number } | null;
  casusHedefler?: { id: number; ad: string; cag: string }[];
  istekler?: { id: number; isteyen: string; tur: string; miktar: number; karsilanan: number; benim: boolean; yardimEdebilir: boolean }[];
  anlik?: { adim: number; toplam: number; tur: number; sonraki: string | null; siradakiler?: string[]; gorev: AnlikGorev } | null;
  cagHedefi: { sonraki: { kod: string; ad: string } | null; hazir: boolean; gelisim?: { mevcut: number; hedef: number }; kesifler?: { kod: string; ad: string; yapildi: boolean }[]; uretim?: { mevcut: number; hedef: number };
    katilim?: { mevcut: number; hedef: number; kisiBasiGorev: number }; gelisimEylemi?: { mevcut: number; hedef: number }; ticaret?: { mevcut: number; hedef: number; gerekli: boolean };
    ittifak?: { var: boolean; gerekli: boolean }; savasOrdu?: { savas: number; ordu: number; orduHedef: number; gerekli: boolean }
    moral?: { mevcut: number; enAz: number }; bekleme?: { var: boolean } };
  olasiliklar: { yil: number; ad: string; olasilik: number }[];
  cagrilar: { tur: string; mesaj: string }[];
  katki: { ad: string; sayi: number }[];
  kesifAgaci: { kod: string; ad: string; bedel: number; onKosul: string | null; etki: string; yapildi: boolean }[];
  gorevler: Gorev[]; acikGorev: Acik; kalanHak: number; sunucuSaati: string;
  calisanlar: { ad: string; gorev: string; bitis: string; meslek: string }[];
  uyeler: { ad: string; meslek: string; durum: string; seviye: number; unvan: string }[];
  meslekler: { kod: string; ad: string; cag: number }[];
  diplomasi: {
    vitrin?: { aciklama: string | null; ittifagaAcik: boolean };
    komsular: { id: number; ad: string; cag: string; halk: number; ordu: number; kalkan: boolean; ittifak: string }[];
    ittifaklar: { aktif: { id: number; oda: number; ad: string }[]; gelen: { id: number; oda: number; ad: string }[]; gonderilen: { id: number; oda: number; ad: string }[] };
    takaslar: { gelen: Takas[]; gonderilen: Takas[] };
    kalkanBitis: string | null;
  };
  kesifOylamasi: Koy["binaOylamasi"];
  binaOylamasi: { id: number; acik: boolean; kapanis: string; sonuc: string | null; benimOyum: string | null; secenekler: { tur: string; ad: string; seviye: number; oy: number | null }[] } | null;
};

const ODUL: Record<string, string> = { yagma: "🕵️ yağma", silah: "🗡 silah", asker: "🪖 asker", yiyecek: "🍖 yiyecek", odun: "🪵 odun", tas: "🪨 taş", ot: "🌿 şifalı ot", kesif: "✨ keşif puanı", barinak: "🛖 barınak", moral: "🙂 moral", bina: "🏗 bina seviyesi", ipucu: "👁 ipucu", sefer: "🧭 keşif ve yiyecek", ordu: "⚔ ordu gücü", devriye: "⚔ ordu gücü ve moral", diplomasi: "🕊 diplomasi puanı", hazine: "💰 hazine" };
const BEDEL: Record<string, string> = { silah: "silah", odun: "odun", tas: "taş", yiyecek: "yiyecek", ot: "ot", hazine: "hazine" };
/** "34 🍖 yiyecek" gibi okunur ödül ve bedel metni. */
export const odulYaz = (g: { odul: string; miktar: number; bedel: string | null; bedelMiktar: number }) =>
  `${g.miktar ? g.miktar + " " : ""}${ODUL[g.odul] ?? g.odul}${g.bedel ? ` · bedel: ${g.bedelMiktar} ${BEDEL[g.bedel] ?? g.bedel}` : ""}`;
export const sure = (sn: number) => { const s = Math.max(0, Math.ceil(sn)); const sa = Math.floor(s / 3600), d = Math.floor((s % 3600) / 60); if (sa >= 24) return `${Math.floor(sa / 24)} gün ${sa % 24} sa`; return sa ? `${sa} sa ${d} dk` : d ? `${d} dk ${s % 60} sn` : `${s} sn`; };

/** Sonraki çağın koşulları: hepsi sağlandığı anda çağ kendiliğinden atlanır. */
export function cagHedefiKutusu(k: Koy, acikBaslat = true): HTMLElement | null {
  const c = k.cagHedefi;
  if (!c?.sonraki) return null;
  const kosul: [boolean, string][] = [
    [c.gelisim!.mevcut >= c.gelisim!.hedef, `Gelişim: ${c.gelisim!.mevcut} / ${c.gelisim!.hedef}`],
    ...c.kesifler!.map((x): [boolean, string] => [x.yapildi, `Keşif: ${x.ad}`]),
    [c.uretim!.mevcut >= c.uretim!.hedef, `Üretim: ${Math.floor(c.uretim!.mevcut)} / ${Math.floor(c.uretim!.hedef)}`],
    [c.katilim!.mevcut >= c.katilim!.hedef, `Görev katılımı: ${c.katilim!.mevcut} / ${c.katilim!.hedef} kişi (kişi başı en az ${c.katilim!.kisiBasiGorev} görev)`],
    [c.gelisimEylemi!.mevcut >= c.gelisimEylemi!.hedef, `Bina yükseltme ya da keşif: ${c.gelisimEylemi!.mevcut} / ${c.gelisimEylemi!.hedef}`],
    ...(c.ticaret?.gerekli ? [[c.ticaret.mevcut >= c.ticaret.hedef, `Ticaret: komşuyla takas ${c.ticaret.mevcut} / ${c.ticaret.hedef}`] as [boolean, string]] : []),
    ...(c.ittifak?.gerekli ? [[c.ittifak.var, "İttifak: bir komşuyla aktif ittifak"] as [boolean, string]] : []),
    ...(c.savasOrdu?.gerekli ? [[c.savasOrdu.savas >= 1 || c.savasOrdu.ordu >= c.savasOrdu.orduHedef, `Savaş ya da ordu: ${c.savasOrdu.savas} savaş, ordu gücü ${Math.floor(c.savasOrdu.ordu)} / ${c.savasOrdu.orduHedef}`] as [boolean, string]] : []),
    [c.moral!.mevcut >= c.moral!.enAz, `Moral: ${Math.round(c.moral!.mevcut)} (en az ${c.moral!.enAz})`],
    ...(c.bekleme?.var ? [[false, "Yeni çağa alışma: kısa bir bekleme"] as [boolean, string]] : []),
  ];
  const tamam = kosul.filter((x) => x[0]).length, yuzde = Math.round((tamam / kosul.length) * 100);
  return h("details", { sinif: "cag-hedef", open: acikBaslat && !c.hazir },
    h("summary", null, h("span", null, c.hazir ? `🏁 ${c.sonraki.ad}: koşullar tamam` : `🏁 Sonraki çağ: ${c.sonraki.ad}`), h("b", { sinif: "cag-sayi" }, `${tamam}/${kosul.length}`)),
    h("div", { sinif: "cubuk" }, h("i", { style: `width:${yuzde}%` })),
    h("ul", { sinif: "kosullar" }, ...kosul.map(([t, m]) => h("li", { sinif: t ? "tamam" : "" }, h("span", { sinif: "tik", "aria-hidden": "true" }, t ? "✓" : ""), h("span", null, m)))),
    h("p", { sinif: "not" }, "Koşulların hepsi sağlandığı anda çağ kendiliğinden atlanır."));
}

/** Şefin ortak görevi: herkesin aynı türdeki anlık görevleri ortak çubuğu doldurur. */
export function ortakGorevKutusu(k: Koy): HTMLElement | null {
  const o = k.oda.ortak; if (!o) return null;
  const fark = new Date(k.sunucuSaati).getTime() - Date.now(), yuzde = Math.min(100, Math.round((o.ilerleme / o.hedef) * 100));
  return h("div", { sinif: "ortak-gorev" }, h("b", null, `📣 Şefin ortak görevi: ${o.hedef} ${o.ad} görevi`),
    h("div", { sinif: "cubuk" }, h("i", { style: `width:${yuzde}%` })),
    h("small", { sinif: "not" }, `${o.ilerleme} / ${o.hedef} tamamlandı · kalan: `, h("b", { "data-bitis": o.bitis, "data-fark": String(fark) }, ""), " · aynı türde ödül veren anlık görevler sayılır; dolunca kabile ödül alır."));
}

export function gorevPaneli(k: Koy, hata: HTMLElement, yenile: () => Promise<void>, ekipAc?: () => void, miniAc?: (tur: string) => void, anlikAc?: (g: AnlikGorev) => void, yardimAc?: (id: number) => void, sizmaAc?: (odaId: number) => void, defterAc?: () => void, ortakAc?: () => void): HTMLElement {
  const fark = new Date(k.sunucuSaati).getTime() - Date.now();          // sunucu saati ile bu cihazın farkı
  const git = (yol: string, govde?: unknown) => async () => { const r = await gonder(yol, govde); hata.textContent = r.ok ? "" : r.veri?.hata ?? "Yapılamadı."; await yenile(); };
  if (k.oda.benSef) {
    const toplantiKalan = !k.oda.toplantiHazir && k.oda.toplantiBitis ? h("small", { sinif: "not" }, "Sonraki toplantıya: ", h("b", { "data-bitis": k.oda.toplantiBitis, "data-fark": String(fark) }, "")) : null;
    return h("section", { sinif: "panel gorev-sade sef-gorev" }, h("h2", null, "Şef paneli"), ortakGorevKutusu(k), cagHedefiKutusu(k),
      h("div", { sinif: "sef-kart" }, h("div", null, h("b", null, `🕊 Diplomasi puanı: ${Math.floor(k.oda.diplomasi)}`), h("small", { sinif: "not" }, "Bina oylaması açmak +2, müzakere toplantısı +6 (7 saatte bir) kazandırır.")),
        h("button", { sinif: "kucuk", disabled: !k.oda.toplantiHazir, onclick: git("/api/sef/toplanti") }, k.oda.toplantiHazir ? "🕊 Toplantı yap" : "Toplantı bekleniyor"), toplantiKalan),
      h("div", { sinif: "sef-kart" }, h("div", null, h("b", null, "🎯 Ortak görev"), h("small", { sinif: "not" }, "Kabileye ortak hedef ver; herkesin görevleri çubuğu doldurur, dolunca ödül gelir.")),
        ortakAc && h("button", { sinif: "kucuk", onclick: ortakAc }, k.oda.ortak ? "Görevi yönet" : "Ortak görev ver")),
      h("div", { sinif: "sef-kart" }, h("div", null, h("b", null, "📣 Ekibe görev"), h("small", { sinif: "not" }, "Mesleklere özel emir ver (7 saatte bir).")),
        ekipAc && h("button", { sinif: "kucuk ikincil", onclick: ekipAc }, "Ekibe görev ver")));
  }
  const acik = k.acikGorev, u = k.ben.ustalik;
  const kalan = acik ? h("b", { "data-bitis": acik.bitis, "data-fark": String(fark) }, "") : null;
  const mini = acik && !acik.hazir && u.minioyun && !acik.miniOynandi && miniAc
    ? h("button", { sinif: "kucuk", onclick: () => miniAc(u.minioyun!) }, "🎮 Mini oyun oyna (+%25'e kadar bonus)") : null;
  const ust = acik
    ? h("div", { sinif: "acikgorev" }, h("div", null, h("b", null, acik.ad), acik.sefVerdi ? h("span", { sinif: "rozet" }, "📣 Şef verdi") : null, h("p", { sinif: "not" }, acik.hazir ? "Görev bitti, ödülünü topla." : "Devam ediyor: ", acik.hazir ? null : kalan, acik.bonus > 0 ? ` · bonus +%${Math.round(acik.bonus * 100)}` : ""), mini),
        h("button", { disabled: !acik.hazir, onclick: git("/api/gorev/topla") }, "Topla"))
    : h("p", { sinif: "not" }, "Şu an açık görevin yok.");
  const yuzde = u.sonraki ? Math.min(100, Math.round(((u.puan - u.onceki) / (u.sonraki - u.onceki)) * 100)) : 100;
  const ustalik = h("div", { sinif: "ustalik" }, h("b", null, u.unvan), h("small", { sinif: "not" }, `Ustalık ${u.seviye}. seviye · ödüller +%${(u.seviye - 1) * 5}${u.sonraki ? ` · sonraki seviyeye ${u.sonraki - u.puan} puan` : " · en üst seviye"}`),
    h("div", { sinif: "cubuk" }, h("i", { style: `width:${yuzde}%` })));
  const OZEL = ["bina_yukselt", "elcilik", "elci_muzakere"];                                      // panelde yalnız bina, elçilik ve özel (usta) süreli görevler; gerisi görev defterinde
  const al0 = k.anlik;
  const sirali = k.gorevler.filter((g) => !g.kilit && (!al0 || OZEL.includes(g.kod) || g.seviye >= 3)).sort((a, b) => Number(b.kod === "bina_yukselt") - Number(a.kod === "bina_yukselt")).slice(0, 4);   // süreli görevler az: en çok 4 (bina emri varsa önde)
  const liste = h("ul", { sinif: "gorevler" }, ...sirali.map((g) => h("li", { sinif: g.kilit ? "kilitli" : "" },
    h("div", null, h("b", null, g.ad), h("small", { sinif: "not" }, ` · ${g.saat} saat`), g.cagri && !g.kilit ? h("span", { sinif: "rozet" }, "⚡ çift ödül") : null, h("p", { sinif: "not" }, g.aciklama),
      h("p", { sinif: "odul" }, g.kod === "bina_yukselt" ? `Emir: ${k.binalar.find((b) => b.tur === k.oda.yukseltHedefi)?.ad ?? "halk oylamasıyla belirlenir"} +1 seviye` : `Ödül: ${g.miktar ? g.miktar + " " : ""}${ODUL[g.odul] ?? g.odul}`, g.bedel ? ` · Bedel: ${g.bedelMiktar} ${BEDEL[g.bedel] ?? g.bedel}` : "")),
    g.kilit ? h("small", { sinif: "not" }, "🔒 " + g.kilit) : h("button", { sinif: "kucuk", disabled: !!acik || k.kalanHak === 0, onclick: git("/api/gorev/basla", { kod: g.kod }) }, "Başlat"))));
  const al = k.anlik;
  const anlikKutu = al && anlikAc ? h("div", { sinif: "anlik" }, h("h3", null, `⚡ Anlık görev · ${al.adim}/${al.toplam}${al.tur > 1 ? ` · ${al.tur}. tur` : ""}`),
    h("div", { sinif: "anlik-adimlar", "aria-hidden": "true" }, ...Array.from({ length: al.toplam }, (_, i) => h("i", { sinif: i + 1 < al.adim ? "bitti" : i + 1 === al.adim ? "simdi" : "" }))),
    h("p", { sinif: "not" }, al.gorev.aciklama),
    h("small", { sinif: "not" }, `${k.oda.mevsimSimge} ${k.oda.mevsimIpucu}`),
    h("button", { onclick: () => anlikAc(al.gorev) }, `${al.gorev.simge} ${al.gorev.ad} · ${al.gorev.odul} ${ODUL[al.gorev.odulTuru] ?? al.gorev.odulTuru}`),
    h("small", { sinif: "not" }, `Sıradakiler: ${(al.siradakiler?.length ? al.siradakiler : [al.sonraki ?? "—"]).join(" → ")}`)) : null;
  const durum = k.ben.durum === "ata" ? h("div", { sinif: "cagri", role: "status" }, "👻 Ata ruhusun: görev yapamaz, oy veremezsin ama sohbet edebilirsin. Ertesi yıl yeni doğan olarak döneceksin.")
    : k.ben.durum === "hasta" ? h("div", { sinif: "cagri", role: "status" }, "🤒 Hastasın: bir şifacının tedavisini bekle. Tedavi edilmezsen bir sonraki yıl sonunda ölürsün.") : null;
  const tehlike = k.olasiliklar.length ? h("div", null, h("h3", null, "Yaklaşan tehlikeler"), h("ul", { sinif: "liste" }, ...k.olasiliklar.map((o) => h("li", null, h("span", { sinif: "kim" }, `${o.yil}. yıl · ${o.ad}`), h("small", { sinif: "not" }, `ihtimal %${o.olasilik}`))))) : null;
  const katkiEl = k.katki.length ? h("div", null, h("h3", null, "Bu haftanın emektarları"), h("ul", { sinif: "liste" }, ...k.katki.map((x, i) => h("li", null, h("span", { sinif: "kim" }, `${["🥇", "🥈", "🥉"][i] ?? "•"} @${x.ad}`), h("small", { sinif: "not" }, `${x.sayi} görev`))))) : null;
  const TUR: Record<string, string> = { ot: "🌿 Ot", yiyecek: "🍖 Yiyecek", odun: "🪵 Odun", tas: "🪨 Taş" };
  const istekler = k.istekler ?? [], yardimimVar = istekler.some((x) => x.yardimEdebilir);
  const yardim = h("details", { sinif: "yardim", open: yardimimVar },
    h("summary", null, `🙋 Yardımlaşma${istekler.length ? ` (${istekler.length})` : ""}`),
    h("p", { sinif: "not" }, "Bir şeye ihtiyacın varsa iste: ilgili meslekler bildirim alır ve süresiz görevle sana yardım eder."),
    h("div", { sinif: "yardim-dugmeler" }, ...Object.entries(TUR).map(([t, ad]) => h("button", { sinif: "kucuk ikincil", onclick: git("/api/istek", { tur: t }) }, `${ad} iste`)),
      acik && !acik.hazir ? h("button", { sinif: "kucuk ikincil", onclick: git("/api/istek/sure") }, "⏳ Görevime yardım iste") : null),
    istekler.length ? h("ul", { sinif: "liste" }, ...istekler.map((x) => h("li", null,
      h("span", { sinif: "kim" }, x.tur === "sure" ? `@${x.isteyen}: görev süresine yardım (${Math.floor(x.karsilanan)}/${x.miktar})` : `@${x.isteyen}: ${TUR[x.tur] ?? x.tur} · ${Math.floor(x.karsilanan)}/${x.miktar}`),
      x.benim ? h("small", { sinif: "not" }, "senin isteğin") : x.yardimEdebilir && yardimAc ? h("button", { sinif: "kucuk", onclick: () => yardimAc(x.id) }, "Yardım et ▶") : null))) : null);
  let gizli: HTMLElement | null = null;
  if (k.ben.meslek === "casus" && sizmaAc) {
    const sec = h("select", { "aria-label": "Hedef kabile" }, ...(k.casusHedefler ?? []).map((x) => h("option", { value: String(x.id) }, x.ad)));
    gizli = h("details", { sinif: "gizli", open: true }, h("summary", null, "🕵️ Gizli operasyon"),
      h("p", { sinif: "not" }, "Başka bir kabileye gizlice sız: ambarından eşya al, belge bul. Kimliğin herkese çırak görünür; hedef kabile yalnızca eşyanın kaybolduğunu görür."),
      (k.casusHedefler ?? []).length ? h("div", { sinif: "yardim-dugmeler" }, sec, h("button", { sinif: "kucuk", onclick: () => sizmaAc(Number((sec as HTMLSelectElement).value)) }, "🕵️ Sız ▶")) : h("p", { sinif: "not" }, "Henüz sızılacak başka kabile yok."));
  }
  const sureliAcik = !al || (!!k.oda.yukseltHedefi && k.ben.meslek === "insaatci");           // bina emri inşaatçıya süreli görevden yapılır; anlık görevi olmayan mesleklerde liste açık gelir
  const sureli = h("details", { sinif: "sureli", open: sureliAcik },
    h("summary", null, "⏳ Özel süreli görevler"),
    h("p", { sinif: "not" }, "Bekleyerek tamamlanan görevler. Günlük hakkın: ", h("b", null, "●".repeat(k.kalanHak) + "○".repeat(Math.max(0, 2 - k.kalanHak)))), liste);
  const bilgi = katkiEl || tehlike ? h("details", null, h("summary", null, "📊 Köy bilgisi"), katkiEl, tehlike) : null;
  const evrim = (k.ben.evrim ?? []).length ? h("div", { sinif: "evrim" }, h("b", null, "🧬 Mesleğin evrimleşebilir"), h("small", { sinif: "not" }, "Çağın ilerledi: ustalığını koruyarak yeni çağın mesleğine geçebilirsin. Görev zincirin yeniden başlar."),
    h("div", { sinif: "yardim-dugmeler" }, ...k.ben.evrim!.map((x) => h("button", { sinif: "kucuk", onclick: () => { if (confirm(`Mesleğin ${x.ad} olarak evrimleşsin mi?`)) void git("/api/oda/meslek-evrim", { meslek: x.kod })(); } }, `→ ${x.ad}`)))) : null;
  return h("section", { sinif: "panel gorev-sade" }, h("h2", null, "Görevler"), durum, evrim,
    ...k.cagrilar.map((c) => h("div", { sinif: "cagri", role: "status" }, "⚡ " + c.mesaj)),
    defterAc ? h("button", { sinif: "defter-ac", onclick: defterAc }, "📜 Görev defterini aç (tüm görevler)") : null,
    ortakGorevKutusu(k), acik ? ust : null, anlikKutu, gizli, yardim, ustalik, sureli, cagHedefiKutusu(k, false), bilgi);
}

/** Geri sayımlar her saniye yalnızca metni günceller; ekran yeniden çizilmez. */
export function geriSayim() {
  document.querySelectorAll<HTMLElement>("[data-bitis]").forEach((e) => {
    const kalan = (new Date(e.dataset.bitis!).getTime() - (Date.now() + Number(e.dataset.fark))) / 1000;
    e.textContent = kalan > 0 ? sure(kalan) : "bitti";
  });
}
