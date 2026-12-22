import { h } from "./h";

/** Görev beklerken elle oynanan kısa mini oyunlar. Sonuç 0–100 skor; sunucu bunu en çok %25 bonusa çevirir. */
type Oyun = { baslik: string; yonerge: string; calistir: (alan: HTMLElement, bitir: (skor: number) => void) => () => void };

const rast = (a: number, b: number) => a + Math.random() * (b - a);

/** Avcı: ortaya çıkan hayvanlara zamanında tıkla. */
const nisan: Oyun = {
  baslik: "🎯 Av nişanı", yonerge: "Çıkan hayvana hızla tıkla! 10 av, her biri kısa süre görünür.",
  calistir(alan, bitir) {
    let vurulan = 0, sayi = 0, zaman = 0, bitti = false;
    const sonuc = h("div", { sinif: "mini-bilgi" }, "Vuruş: 0/10");
    alan.append(sonuc);
    const sonraki = () => {
      if (bitti) return;
      if (sayi >= 10) { bitti = true; bitir(Math.round((vurulan / 10) * 100)); return; }
      sayi++;
      const hedef = h("button", { sinif: "mini-hedef", "aria-label": "Hayvan", style: `left:${rast(8, 82)}%;top:${rast(12, 78)}%` }, "🦌");
      let islendi = false;
      const kapat = (vurdu: boolean) => { if (islendi || bitti) return; islendi = true; if (vurdu) vurulan++; sonuc.textContent = `Vuruş: ${vurulan}/10`; hedef.remove(); zaman = window.setTimeout(sonraki, 250); };
      hedef.addEventListener("pointerdown", () => kapat(true));
      alan.append(hedef);
      zaman = window.setTimeout(() => kapat(false), 1250);
    };
    zaman = window.setTimeout(sonraki, 500);
    return () => { bitti = true; clearTimeout(zaman); };
  },
};

/** Oduncu: kayan işaret yeşil bölgedeyken balta vur. */
const ritim: Oyun = {
  baslik: "🪓 Balta ritmi", yonerge: "İşaret yeşil bölgedeyken “Vur!” (ya da Boşluk). 6 vuruş; ortaya ne kadar yakınsan o kadar iyi.",
  calistir(alan, bitir) {
    const serit = h("div", { sinif: "mini-serit" }, h("div", { sinif: "mini-bolge" })), isaret = h("div", { sinif: "mini-isaret" });
    serit.append(isaret);
    const bilgi = h("div", { sinif: "mini-bilgi" }, "Vuruş: 0/6");
    let vurus = 0, toplam = 0, konum = 0, yon = 1, hiz = 0.9, dur = false, bitti = false, raf = 0, son = performance.now();
    const vur = () => {
      if (bitti) return;
      const yakin = Math.max(0, 1 - Math.abs(konum - 0.5) / 0.5);       // ortada 1, kenarda 0
      toplam += yakin >= 0.8 ? 1 : yakin; vurus++; hiz += 0.15;
      bilgi.textContent = `Vuruş: ${vurus}/6`;
      if (vurus >= 6) { bitti = true; cancelAnimationFrame(raf); bitir(Math.round((toplam / 6) * 100)); }
    };
    const dugme = h("button", { onclick: vur }, "Vur!");
    const tus = (e: KeyboardEvent) => { if (e.code === "Space") { e.preventDefault(); vur(); } };
    document.addEventListener("keydown", tus);
    const kare = (t: number) => {
      if (bitti || dur) return;
      const dt = (t - son) / 1000; son = t; konum += yon * hiz * dt;
      if (konum > 1) { konum = 1; yon = -1; } else if (konum < 0) { konum = 0; yon = 1; }
      isaret.style.left = `${konum * 100}%`; raf = requestAnimationFrame(kare);
    };
    raf = requestAnimationFrame(kare);
    alan.append(serit, bilgi, dugme);
    return () => { bitti = true; dur = true; cancelAnimationFrame(raf); document.removeEventListener("keydown", tus); };
  },
};

/** Toplayıcı: düşen meyveleri yere düşmeden tıkla. */
const toplama: Oyun = {
  baslik: "🍎 Meyve toplama", yonerge: "Düşen meyveleri yere düşmeden yakala! 14 meyve.",
  calistir(alan, bitir) {
    let dusen = 0, yakalanan = 0, biten = 0, bitti = false, zaman = 0;
    const bilgi = h("div", { sinif: "mini-bilgi" }, "Yakalanan: 0/14");
    alan.append(bilgi);
    const kontrol = () => { if (!bitti && biten >= 14) { bitti = true; bitir(Math.round((yakalanan / 14) * 100)); } };
    const dus = () => {
      if (bitti || dusen >= 14) return;
      dusen++;
      const m = h("button", { sinif: "mini-meyve", "aria-label": "Meyve", style: `left:${rast(6, 86)}%;animation-duration:${rast(1.7, 2.4).toFixed(2)}s` }, ["🍎", "🍐", "🍇", "🥭"][dusen % 4]);
      let islendi = false;
      const kapat = (tuttu: boolean) => { if (islendi) return; islendi = true; if (tuttu) yakalanan++; biten++; bilgi.textContent = `Yakalanan: ${yakalanan}/14`; m.remove(); kontrol(); };
      m.addEventListener("pointerdown", () => kapat(true));
      m.addEventListener("animationend", () => kapat(false));
      alan.append(m);
      zaman = window.setTimeout(dus, rast(520, 880));
    };
    zaman = window.setTimeout(dus, 400);
    return () => { bitti = true; clearTimeout(zaman); };
  },
};

const OYUNLAR: Record<string, Oyun> = { nisan, ritim, toplama };

/** Mini oyunu tam ekran pencerede açar; bitince skor (0–100), vazgeçilirse null döner. */
export function miniOyun(tur: string): Promise<number | null> {
  const oyun = OYUNLAR[tur];
  if (!oyun) return Promise.resolve(null);
  return new Promise((coz) => {
    const alan = h("div", { sinif: "mini-alan" });
    const kapat = h("button", { sinif: "ikincil kucuk", onclick: () => bitir(null) }, "Vazgeç");
    const kutu = h("div", { sinif: "mini-kutu", role: "dialog", "aria-modal": "true", "aria-label": oyun.baslik }, h("h2", null, oyun.baslik), h("p", { sinif: "not" }, oyun.yonerge), alan, kapat);
    const perde = h("div", { sinif: "mini-perde" }, kutu);
    let temizle = () => {}, bitti = false;
    function bitir(skor: number | null) {
      if (bitti) return; bitti = true; temizle();
      if (skor === null) { perde.remove(); coz(null); return; }
      alan.replaceChildren(h("div", { sinif: "mini-sonuc" }, h("b", null, `Skor: ${skor}`), h("p", { sinif: "not" }, `Görev ödülüne +%${Math.round(skor * 0.25)} bonus`)));
      kapat.textContent = "Tamam"; kapat.onclick = () => { perde.remove(); coz(skor); };
    }
    document.body.append(perde);
    temizle = oyun.calistir(alan, (s) => bitir(s));
  });
}
