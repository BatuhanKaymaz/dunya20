import { al } from "./api";
import { h } from "./h";

/** Dünya haritası: kabileler haritada görünür (çağa göre renk, halka göre boyut), müttefikler çizgiyle bağlanır, kabileye dokununca durum penceresi açılır. */
type Kabile = { id: number; ad: string; cag: string; halk: number; ordu: number; kalkan: boolean; ittifak: string };
const RENK = ["#c9a46a", "#b8c26a", "#d98a4a", "#9aa4b4", "#e0c060", "#c46a6a", "#b0a090", "#6ab4ff"];
const CAG_ADI: Record<string, string> = { cag1: "Yontma Taş", cag2: "Cilalı Taş", cag3: "Tunç", cag4: "Demir", cag5: "Antik", cag6: "Orta Çağ", cag7: "Sanayi", cag8: "Günümüz" };

const tohum = (n: number) => { let x = (n * 2654435761) >>> 0; return () => { x = (Math.imul(x ^ (x >>> 15), 2246822507) + 374761393) >>> 0; return x / 4294967296; }; };

export async function dunyaHaritasiAc(kok: HTMLElement, kendiAd: string, kendiCag: string, durumAc: (id: number) => void) {
  kok.querySelector(".harita-perde")?.remove();
  const kapat = () => perde.remove();
  const tuval = h("canvas", { sinif: "harita-tuval" }) as HTMLCanvasElement;
  const bilgi = h("small", { sinif: "not" }, "Yükleniyor…");
  const perde = h("div", { sinif: "harita-perde", onclick: (e) => { if (e.target === perde) kapat(); } },
    h("div", { sinif: "harita", role: "dialog", "aria-modal": "true", "aria-label": "Dünya haritası" },
      h("header", { sinif: "defter-ust" }, h("h2", null, "🗺 Dünya haritası"), bilgi, h("button", { sinif: "kucuk ikincil", onclick: kapat, "aria-label": "Kapat" }, "✕")),
      h("div", { sinif: "harita-alan" }, tuval),
      h("footer", { sinif: "harita-ipucu" }, "Sürükle: gez · Tekerlek: yaklaş · Kabileye dokun: durumunu gör")));
  kok.append(perde);

  const r = await al<{ kabileler: Kabile[]; toplam: number }>("/api/kabileler?ara=&cag=&ittifagaAcik=false");
  const liste = r.veri?.kabileler ?? [];
  bilgi.textContent = r.ok ? `${r.veri?.toplam ?? liste.length} kabile` : "Harita yüklenemedi.";

  // yerleşim: kimliğe göre sabit konum, birbirine çok yaklaşanlar itilir
  const GEN = 1400, YUK = 900;
  type Nokta = Kabile & { x: number; y: number; r: number; ben?: boolean };
  const noktalar: Nokta[] = [{ id: 0, ad: kendiAd, cag: kendiCag, halk: 10, ordu: 0, kalkan: false, ittifak: "ben", x: GEN / 2, y: YUK / 2, r: 22, ben: true },
    ...liste.map((k) => { const rn = tohum(k.id * 7919 + 13); return { ...k, x: 90 + rn() * (GEN - 180), y: 90 + rn() * (YUK - 180), r: 12 + Math.min(14, k.halk * 0.6) } as Nokta; })];
  for (let t = 0; t < 40; t++) for (const a of noktalar) for (const b of noktalar) {
    if (a === b) continue; const dx = b.x - a.x, dy = b.y - a.y, d = Math.hypot(dx, dy) || 1, min = a.r + b.r + 46;
    if (d < min) { const it = (min - d) / 2 * (a.ben ? 0 : b.ben ? 2 : 1); a.x -= (dx / d) * it; a.y -= (dy / d) * it; if (!b.ben) { b.x += (dx / d) * it * 0.5; b.y += (dy / d) * it * 0.5; } }
  }
  // arazi: sabit tohumdan dağlar, ormanlar, göller
  const rn = tohum(4242), arazi: { t: "dag" | "orman" | "gol"; x: number; y: number; s: number }[] = [];
  for (let i = 0; i < 70; i++) arazi.push({ t: i % 7 === 0 ? "gol" : i % 3 === 0 ? "dag" : "orman", x: rn() * GEN, y: rn() * YUK, s: 0.7 + rn() * 1.2 });

  let olcek = 0.8, ox = 0, oy = 0, secili: Nokta | null = null;
  const ctx = tuval.getContext("2d")!;
  const boyutla = () => { const k = tuval.parentElement!; tuval.width = k.clientWidth * devicePixelRatio; tuval.height = k.clientHeight * devicePixelRatio; };
  const ekrana = (x: number, y: number): [number, number] => [(x * olcek + ox) * devicePixelRatio, (y * olcek + oy) * devicePixelRatio];
  const ciz = () => {
    const W = tuval.width, H = tuval.height;
    const gr = ctx.createLinearGradient(0, 0, W, H); gr.addColorStop(0, "#d9c79a"); gr.addColorStop(1, "#bda877"); ctx.fillStyle = gr; ctx.fillRect(0, 0, W, H);
    ctx.save(); ctx.scale(devicePixelRatio, devicePixelRatio); ctx.translate(ox, oy); ctx.scale(olcek, olcek);
    ctx.strokeStyle = "rgba(90,60,30,.35)"; ctx.lineWidth = 4; ctx.strokeRect(0, 0, GEN, YUK);                              // harita kenarı
    for (const a of arazi) {
      if (a.t === "gol") { ctx.fillStyle = "rgba(90,140,190,.55)"; ctx.beginPath(); ctx.ellipse(a.x, a.y, 50 * a.s, 28 * a.s, 0.3, 0, 7); ctx.fill(); }
      else if (a.t === "dag") { ctx.fillStyle = "rgba(120,100,80,.6)"; ctx.beginPath(); ctx.moveTo(a.x - 26 * a.s, a.y + 16 * a.s); ctx.lineTo(a.x, a.y - 22 * a.s); ctx.lineTo(a.x + 26 * a.s, a.y + 16 * a.s); ctx.fill(); ctx.fillStyle = "rgba(255,255,255,.55)"; ctx.beginPath(); ctx.moveTo(a.x - 8 * a.s, a.y - 10 * a.s); ctx.lineTo(a.x, a.y - 22 * a.s); ctx.lineTo(a.x + 8 * a.s, a.y - 10 * a.s); ctx.fill(); }
      else { ctx.fillStyle = "rgba(70,110,60,.55)"; for (let j = 0; j < 4; j++) { ctx.beginPath(); ctx.arc(a.x + j * 16 * a.s - 24, a.y + (j % 2) * 8, 11 * a.s, 0, 7); ctx.fill(); } }
    }
    const ben = noktalar[0]!;
    for (const n of noktalar) if (n.ittifak === "aktif") { ctx.strokeStyle = "rgba(40,150,80,.9)"; ctx.lineWidth = 3; ctx.setLineDash([10, 7]); ctx.beginPath(); ctx.moveTo(ben.x, ben.y); ctx.lineTo(n.x, n.y); ctx.stroke(); ctx.setLineDash([]); }
    for (const n of noktalar) {
      const c = RENK[(Number(n.cag.replace("cag", "")) || 1) - 1]!;
      ctx.fillStyle = "rgba(40,25,10,.35)"; ctx.beginPath(); ctx.ellipse(n.x + 3, n.y + n.r * 0.7, n.r, n.r * 0.5, 0, 0, 7); ctx.fill();
      ctx.fillStyle = c; ctx.strokeStyle = n.ben ? "#fff" : n === secili ? "#fff" : "#3a2a1a"; ctx.lineWidth = n.ben || n === secili ? 4 : 2.5;
      ctx.beginPath(); ctx.arc(n.x, n.y, n.r, 0, 7); ctx.fill(); ctx.stroke();
      ctx.fillStyle = "#2a1a0a"; ctx.font = `${Math.round(n.r * 1.1)}px system-ui`; ctx.textAlign = "center"; ctx.textBaseline = "middle"; ctx.fillText(n.ben ? "🚩" : n.kalkan ? "🛡" : "🏘", n.x, n.y + 1);
      ctx.font = "700 13px Nunito,system-ui,sans-serif"; ctx.fillStyle = "#2a1a0a"; ctx.strokeStyle = "rgba(255,245,220,.9)"; ctx.lineWidth = 3;
      const ad = n.ben ? `${n.ad} (sen)` : n.ad; ctx.strokeText(ad, n.x, n.y + n.r + 14); ctx.fillText(ad, n.x, n.y + n.r + 14);
    }
    ctx.restore();
    void ekrana;
  };
  const yaz = () => { bilgi.textContent = secili ? `${secili.ad} · ${CAG_ADI[secili.cag] ?? secili.cag}${secili.ben ? "" : ` · ${secili.halk} kişi · ordu ~${secili.ordu}${secili.ittifak === "aktif" ? " · müttefik" : ""}`}` : `${noktalar.length - 1} kabile`; };
  boyutla(); ox = (tuval.width / devicePixelRatio - GEN * olcek) / 2; oy = (tuval.height / devicePixelRatio - YUK * olcek) / 2; ciz(); yaz();
  new ResizeObserver(() => { boyutla(); ciz(); }).observe(tuval.parentElement!);
  const dunyaya = (e: PointerEvent | WheelEvent): [number, number] => { const k = tuval.getBoundingClientRect(); return [(e.clientX - k.left - ox) / olcek, (e.clientY - k.top - oy) / olcek]; };
  let surukle: { x: number; y: number; ox: number; oy: number; hareket: number } | null = null;
  tuval.addEventListener("pointerdown", (e) => { surukle = { x: e.clientX, y: e.clientY, ox, oy, hareket: 0 }; tuval.setPointerCapture(e.pointerId); });
  tuval.addEventListener("pointermove", (e) => { if (!surukle) return; surukle.hareket += Math.abs(e.movementX) + Math.abs(e.movementY); ox = surukle.ox + e.clientX - surukle.x; oy = surukle.oy + e.clientY - surukle.y; ciz(); });
  tuval.addEventListener("pointerup", (e) => {
    const s = surukle; surukle = null; if (!s || s.hareket > 6) return;
    const [x, y] = dunyaya(e), n = noktalar.find((p) => Math.hypot(p.x - x, p.y - y) < p.r + 6);
    secili = n ?? null; yaz(); ciz(); if (n && !n.ben) durumAc(n.id);
  });
  tuval.addEventListener("wheel", (e) => {
    e.preventDefault(); const [x, y] = dunyaya(e), eski = olcek; olcek = Math.min(2.5, Math.max(0.35, olcek * (e.deltaY < 0 ? 1.12 : 0.89)));
    const k = tuval.getBoundingClientRect(); ox = e.clientX - k.left - x * olcek; oy = e.clientY - k.top - y * olcek; void eski; ciz();
  }, { passive: false });
}
