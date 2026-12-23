import { avatar } from "./gorunum";
import { h } from "./h";

/** Anlık görev penceresi: karakter elle yürütülür (dokun/tıkla ya da ok tuşları/WASD). Bekleme yoktur; sonuç 0–100 skordur, ödülü sunucu hesaplar. */
export type AnlikGorev = { kod: string; ad: string; mod: "topla" | "av" | "kes" | "kesif" | "ulastir"; simge: string; simgeler?: string | null; odulTuru: string; odul: number; sure: number; hedef?: number; aciklama: string };

type Nesne = { el: HTMLElement; x: number; y: number; vx: number; vy: number; ilerleme: number; acildi?: boolean };

const HIZ = 175;            // karakter hızı (px/sn)
const rast = (a: number, b: number) => a + Math.random() * (b - a);
const mesafe = (a: { x: number; y: number }, b: { x: number; y: number }) => Math.hypot(a.x - b.x, a.y - b.y);

/** Mod başına: hedef sayısı, nesne simgeleri ve kısa yönerge. */
const AYAR: Record<AnlikGorev["mod"], { hedef: number; yonerge: string }> = {
  topla: { hedef: 12, yonerge: "Dokunduğun yere yürü; nesnelerin üstünden geçerek topla!" },
  av: { hedef: 5, yonerge: "Hayvanlara yaklaş: kaçarlar. Köşeye sıkıştırıp yakala!" },
  kes: { hedef: 5, yonerge: "Bir hedefin yanında kısa süre bekleyerek işi bitir, sonra sıradakine geç." },
  kesif: { hedef: 5, yonerge: "Soru işaretli mağaralara yürü: içinde ne saklı, gör!" },
  ulastir: { hedef: 3, yonerge: "Haberi karşı bayrağa ulaştır; kurtlara değme!" },
};

/** Pencereyi açar; oyun bitince skoru (0–100), vazgeçilirse null döndürür. */
export function alanOyna(g: AnlikGorev, ad: string): Promise<number | null> {
  return new Promise((coz) => {
    const ay = AYAR[g.mod], hedefSayi = g.hedef && g.hedef > 0 ? g.hedef : ay.hedef;
    const havuz = g.simgeler ? g.simgeler.split(",") : [g.simge];
    const alan = h("div", { sinif: "alan-oyun", tabindex: "0", "aria-label": g.ad });
    const sayac = h("b", null, ""), puan = h("b", null, "0");
    const bar = h("div", { sinif: "alan-bar" }, h("span", null, "⏱ ", sayac, " sn"), h("span", null, `${g.simge} `, puan, ` / ${hedefSayi}`));
    const vazgec = h("button", { sinif: "ikincil kucuk", onclick: () => { if (!bitti) kapat(null); } }, "Vazgeç");   // oyun bitince düğme "Ödülü al" olur; eski vazgeç davranışı çalışmaz
    const kutu = h("div", { sinif: "mini-kutu", role: "dialog", "aria-modal": "true", "aria-label": g.ad }, h("h2", null, `${g.simge} ${g.ad}`), h("p", { sinif: "not" }, g.aciklama + " " + ay.yonerge), bar, alan, vazgec);
    const perde = h("div", { sinif: "mini-perde" }, kutu);
    document.body.append(perde);

    const W = () => alan.clientWidth, H = () => alan.clientHeight;
    const oyuncu = h("div", { sinif: "alan-oyuncu" }, avatar(ad, 42));
    alan.append(oyuncu);
    const isaret = h("div", { sinif: "alan-isaret" }); alan.append(isaret);
    const o = { x: 40, y: H() / 2 };
    let hedef: { x: number; y: number } | null = null;
    const tus = new Set<string>();
    const nesneler: Nesne[] = [];
    let puanDeger = 0, vurus = 0, kalan = g.sure, son = performance.now(), bitti = false, raf = 0, yaratilan = 0;
    let bayrak = { x: W() - 36, y: H() / 2 }, bayrakEl: HTMLElement | null = null;

    const yerles = (n: Nesne) => { n.el.style.transform = `translate(${n.x - 14}px, ${n.y - 16}px)`; };
    const ekle = (simge: string, x = rast(30, W() - 30), y = rast(30, H() - 30), ek: Partial<Nesne> = {}) => {
      const n: Nesne = { el: h("div", { sinif: "alan-nesne" }, simge), x, y, vx: 0, vy: 0, ilerleme: 0, ...ek };
      alan.append(n.el); yerles(n); nesneler.push(n); return n;
    };
    const kaldir = (n: Nesne) => { n.el.remove(); nesneler.splice(nesneler.indexOf(n), 1); };
    const puanla = (d = 1) => { puanDeger += d; puan.textContent = String(Math.min(puanDeger, hedefSayi)); };

    // başlangıç düzeni
    const hayvan = g.mod === "av" && g.simgeler ? havuz : ["🦌", "🐗", "🐇"], mag = "❓";
    const secim = () => havuz[Math.floor(rast(0, havuz.length))]!;
    if (g.mod === "topla") for (let i = 0; i < 7; i++) { ekle(secim()); yaratilan++; }
    if (g.mod === "av") for (let i = 0; i < 4; i++) ekle(hayvan[i % hayvan.length]!, rast(W() * 0.4, W() - 30), rast(30, H() - 30));
    if (g.mod === "kes") for (let i = 0; i < hedefSayi; i++) ekle(havuz[i % havuz.length]!, 60 + (i * (W() - 120)) / (hedefSayi - 1), rast(40, H() - 40));
    if (g.mod === "kesif") for (let i = 0; i < hedefSayi; i++) ekle(mag, 70 + (i * (W() - 120)) / (hedefSayi - 1), rast(40, H() - 40));
    if (g.mod === "ulastir") {
      bayrakEl = h("div", { sinif: "alan-nesne" }, "🚩"); alan.append(bayrakEl);
      const k = (b: { x: number; y: number }) => { if (bayrakEl) bayrakEl.style.transform = `translate(${b.x - 14}px, ${b.y - 16}px)`; }; k(bayrak);
      for (let i = 0; i < 3; i++) ekle("🐺", rast(W() * 0.3, W() * 0.7), rast(30, H() - 30), { vy: (i % 2 ? 1 : -1) * rast(70, 110) });
    }

    // girdi: dokun/tıkla ile hedefe yürü, tuşlarla yürü
    const imlec = (e: PointerEvent) => {
      const r = alan.getBoundingClientRect(); hedef = { x: e.clientX - r.left, y: e.clientY - r.top };
      isaret.style.transform = `translate(${hedef.x - 13}px, ${hedef.y - 13}px)`; isaret.classList.remove("goster"); void isaret.offsetWidth; isaret.classList.add("goster");   // dokunulan yere hedef halkası (strateji oyunlarındaki gibi)
    };
    alan.addEventListener("pointerdown", (e) => { alan.setPointerCapture?.(e.pointerId); imlec(e); alan.focus(); });
    alan.addEventListener("pointermove", (e) => { if (e.buttons || e.pointerType === "touch") imlec(e); });
    const yon: Record<string, [number, number]> = { ArrowLeft: [-1, 0], a: [-1, 0], ArrowRight: [1, 0], d: [1, 0], ArrowUp: [0, -1], w: [0, -1], ArrowDown: [0, 1], s: [0, 1] };
    const tusAsagi = (e: KeyboardEvent) => { if (e.key in yon) { tus.add(e.key); hedef = null; e.preventDefault(); } else if (e.key === "Escape") kapat(null); };
    const tusYukari = (e: KeyboardEvent) => tus.delete(e.key);
    document.addEventListener("keydown", tusAsagi); document.addEventListener("keyup", tusYukari);

    const temizle = () => { cancelAnimationFrame(raf); document.removeEventListener("keydown", tusAsagi); document.removeEventListener("keyup", tusYukari); };
    function kapat(skor: number | null) { temizle(); perde.remove(); coz(skor); }

    function bitir() {
      if (bitti) return; bitti = true; temizle();
      let skor = Math.round(Math.min(1, puanDeger / hedefSayi) * 100);
      if (g.mod === "ulastir") skor = Math.max(0, skor - vurus * 10);
      alan.replaceChildren(h("div", { sinif: "mini-sonuc" }, h("b", null, `Skor: ${skor}`), h("p", { sinif: "not" }, g.mod === "kesif" ? `${puanDeger} mağara keşfedildi.` : `${Math.min(puanDeger, hedefSayi)} / ${hedefSayi} tamamlandı.`)));
      vazgec.textContent = "Ödülü al"; vazgec.onclick = () => kapat(skor);
    }

    function adim(simdi: number) {
      if (bitti) return;
      const dt = Math.min(0.05, (simdi - son) / 1000); son = simdi;
      kalan -= dt; sayac.textContent = String(Math.max(0, Math.ceil(kalan)));
      // karakter
      let dx = 0, dy = 0;
      for (const t of tus) { const y = yon[t]; if (y) { dx += y[0]; dy += y[1]; } }
      if (dx || dy) { const l = Math.hypot(dx, dy); o.x += (dx / l) * HIZ * dt; o.y += (dy / l) * HIZ * dt; }
      else if (hedef) { const m = mesafe(o, hedef); if (m < 4) hedef = null; else { o.x += ((hedef.x - o.x) / m) * HIZ * dt; o.y += ((hedef.y - o.y) / m) * HIZ * dt; } }
      o.x = Math.min(W() - 14, Math.max(14, o.x)); o.y = Math.min(H() - 14, Math.max(14, o.y));
      oyuncu.style.transform = `translate(${o.x - 21}px, ${o.y - 24}px)`;
      oyuncu.classList.toggle("yuruyor", !!(dx || dy || hedef));

      for (const n of [...nesneler]) {
        if (g.mod === "topla") {
          if (mesafe(o, n) < 26) { kaldir(n); puanla(); }
        } else if (g.mod === "av") {                                            // yaklaşınca kaçar, duvara sıkışınca yakalanır
          const m = mesafe(o, n);
          if (m < 24) { kaldir(n); puanla(); ekle(hayvan[Math.floor(rast(0, hayvan.length))]!, rast(W() * 0.5, W() - 30), rast(30, H() - 30)); continue; }
          const kac = m < 120 ? 120 : 0;
          if (kac) { n.vx = ((n.x - o.x) / m) * kac; n.vy = ((n.y - o.y) / m) * kac; }
          else if (Math.random() < 0.02) { n.vx = rast(-40, 40); n.vy = rast(-40, 40); }
          n.x = Math.min(W() - 14, Math.max(14, n.x + n.vx * dt)); n.y = Math.min(H() - 14, Math.max(16, n.y + n.vy * dt)); yerles(n);
        } else if (g.mod === "kes") {                                          // yanında bekledikçe ilerler
          if (mesafe(o, n) < 38) { n.ilerleme += dt; n.el.style.opacity = String(Math.max(0.25, 1 - n.ilerleme / 1.2)); if (n.ilerleme >= 1.2) { kaldir(n); puanla(); } }
        } else if (g.mod === "kesif") {
          if (!n.acildi && mesafe(o, n) < 28) { n.acildi = true; n.el.textContent = Math.random() < 0.6 ? "💎" : "🕳️"; puanla(); }
        } else if (g.mod === "ulastir") {                                       // kurtlar dikey gezer; değerse başa dön
          n.y += n.vy * dt; if (n.y < 20 || n.y > H() - 20) n.vy *= -1; yerles(n);
          if (mesafe(o, n) < 24) { vurus++; o.x = bayrak.x > W() / 2 ? 30 : W() - 30; o.y = H() / 2; hedef = null; }
        }
      }
      if (g.mod === "topla" && yaratilan < hedefSayi + 4 && nesneler.length < 8 && Math.random() < 0.05) { ekle(secim()); yaratilan++; }
      if (g.mod === "ulastir" && mesafe(o, bayrak) < 28) {                       // teslimat: bayrak karşı tarafa geçer
        puanla(); bayrak = { x: bayrak.x > W() / 2 ? 36 : W() - 36, y: rast(40, H() - 40) };
        if (bayrakEl) bayrakEl.style.transform = `translate(${bayrak.x - 14}px, ${bayrak.y - 16}px)`;
      }
      if (kalan <= 0 || puanDeger >= hedefSayi) { bitir(); return; }
      raf = requestAnimationFrame(adim);
    }
    sayac.textContent = String(g.sure);
    alan.focus();
    raf = requestAnimationFrame((t) => { son = t; adim(t); });
  });
}
