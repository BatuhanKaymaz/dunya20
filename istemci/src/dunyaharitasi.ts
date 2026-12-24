import { al } from "./api";
import { h } from "./h";

/** Dünya haritası: kabileler haritada görünür (çağa göre renk, halka göre boyut), müttefikler çizgiyle bağlanır, kabileye dokununca durum penceresi açılır. */
type Kabile = { id: number; ad: string; cag: string; halk: number; ordu: number; kalkan: boolean; ittifak: string };
const RENK = ["#c9a46a", "#b8c26a", "#d98a4a", "#9aa4b4", "#e0c060", "#c46a6a", "#b0a090", "#6ab4ff"];
const CAG_ADI: Record<string, string> = { cag1: "Yontma Taş", cag2: "Cilalı Taş", cag3: "Tunç", cag4: "Demir", cag5: "Antik", cag6: "Orta Çağ", cag7: "Sanayi", cag8: "Günümüz" };

const tohum = (n: number) => { let x = (n * 2654435761) >>> 0; return () => { x = (Math.imul(x ^ (x >>> 15), 2246822507) + 374761393) >>> 0; return x / 4294967296; }; };

/** Tohumdan tutarlı gürültü: herkes aynı haritayı görür. */
function gurultu(tohumSayi: number) {
  const hash = (x: number, y: number) => { let h = (x * 374761393 + y * 668265263 + tohumSayi * 2246822519) | 0; h = Math.imul(h ^ (h >>> 13), 1274126177); return ((h ^ (h >>> 16)) >>> 0) / 4294967296; };
  const yumusat = (t: number) => t * t * (3 - 2 * t);
  const deger = (x: number, y: number) => { const xi = Math.floor(x), yi = Math.floor(y), fx = yumusat(x - xi), fy = yumusat(y - yi);
    const a = hash(xi, yi), b = hash(xi + 1, yi), c = hash(xi, yi + 1), d = hash(xi + 1, yi + 1); return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy; };
  return (x: number, y: number, oktav = 6) => { let t = 0, a = 0.5, f = 1, top = 0; for (let i = 0; i < oktav; i++) { t += deger(x * f, y * f) * a; top += a; a *= 0.5; f *= 2; } return t / top; };
}
const SU = 0.4;                                                               // deniz seviyesi
type Arazi = { tuval: HTMLCanvasElement; yukseklik: (x: number, y: number) => number; kara: (x: number, y: number) => boolean };

/** Gerçekçi harita: kıtalar, deniz, kıyı, ovalar, ormanlar, dağlar, karlı doruklar, nehirler ve tepe gölgeleri (hillshade). */
function araziUret(GEN: number, YUK: number): Arazi {
  const W = 900, H = Math.round(900 * YUK / GEN), n1 = gurultu(11), n2 = gurultu(97), n3 = gurultu(5);
  const yuk = new Float32Array(W * H), nem = new Float32Array(W * H);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    const nx = x / W, ny = y / H, dx = (nx - 0.5) * 1.15, dy = (ny - 0.5) * 1.5, d = Math.hypot(dx, dy);
    const kita = 1 - Math.pow(d * 1.55, 1.7);                                    // ortada kıta, kenarlarda deniz
    const g = n1(nx * 5, ny * 5 * H / W * 1.5, 6), kayma = n3(nx * 2.5 + 7, ny * 2.5 + 3, 3);
    yuk[y * W + x] = Math.max(0, Math.min(1, g * 0.7 + kita * 0.36 + kayma * 0.2 - 0.1));
    nem[y * W + x] = n2(nx * 4 + 20, ny * 4 + 20, 4);
  }
  // nehirler: yüksek yerden denize doğru en alçak komşuya akar
  const nehir = new Uint8Array(W * H), rn = gurultu(3);
  for (let k = 0; k < 26; k++) {
    let x = Math.floor(W * (0.15 + 0.7 * rn(k * 3.1, 1.3, 1))), y = Math.floor(H * (0.15 + 0.7 * rn(k * 1.7, 9.2, 1))), iz = 0;
    for (let t = 0; t < 900 && yuk[y * W + x]! > SU + 0.01; t++) {
      if (yuk[y * W + x]! > 0.52 || t > 60) nehir[y * W + x] = 1;
      let en = 1e9, ex = x, ey = y; for (const [ax, ay] of [[1, 0], [-1, 0], [0, 1], [0, -1], [1, 1], [-1, -1], [1, -1], [-1, 1]] as const) { const qx = x + ax * 2, qy = y + ay * 2; if (qx < 1 || qy < 1 || qx >= W - 1 || qy >= H - 1) continue; const v = yuk[qy * W + qx]! + rn(qx * 0.3, qy * 0.3, 1) * 0.01; if (v < en) { en = v; ex = qx; ey = qy; } }
      if (ex === x && ey === y) break; x = ex; y = ey; iz++; if (iz > 2000) break;
    }
  }
  const tuval = document.createElement("canvas"); tuval.width = W; tuval.height = H; const cx = tuval.getContext("2d")!, img = cx.createImageData(W, H), px = img.data;
  const karis = (a: number[], b: number[], t: number) => [a[0]! + (b[0]! - a[0]!) * t, a[1]! + (b[1]! - a[1]!) * t, a[2]! + (b[2]! - a[2]!) * t];
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    const i = y * W + x, e = yuk[i]!, m = nem[i]!;
    const sol = yuk[y * W + Math.max(0, x - 1)]!, sag = yuk[y * W + Math.min(W - 1, x + 1)]!, ust = yuk[Math.max(0, y - 1) * W + x]!, alt = yuk[Math.min(H - 1, y + 1) * W + x]!;
    const golge = Math.max(-0.5, Math.min(0.5, ((sol - sag) + (ust - alt)) * 9));    // kuzeybatıdan ışık
    let c: number[];
    if (e < SU) { const t = Math.max(0, (e - 0.15) / (SU - 0.15)); c = karis([18, 54, 96], [58, 128, 170], Math.pow(t, 1.4)); if (e > SU - 0.02) c = karis(c, [150, 205, 215], (e - (SU - 0.02)) / 0.02 * 0.55); }
    else if (e < SU + 0.025) c = [222, 205, 150];                                  // kumsal
    else if (e < 0.64) { const orman = m > 0.46 ? Math.min(1, (m - 0.46) * 3.2) : 0, kurak = m < 0.4 ? Math.min(1, (0.4 - m) * 3.5) : 0; c = karis(karis([128, 160, 72], [190, 172, 106], kurak), [54, 104, 52], orman); }
    else if (e < 0.76) c = karis([112, 124, 72], [128, 112, 90], (e - 0.64) / 0.12);   // tepeler
    else if (e < 0.88) c = karis([128, 112, 90], [118, 112, 108], (e - 0.76) / 0.12); // kayalık
    else c = karis([200, 204, 210], [248, 249, 252], Math.min(1, (e - 0.88) / 0.07));  // kar
    if (nehir[i] && e >= SU) c = [70, 130, 180];
    const k = e < SU ? 0.92 + golge * 0.25 : 1 + golge * 0.9;
    px[i * 4] = Math.max(0, Math.min(255, c[0]! * k)); px[i * 4 + 1] = Math.max(0, Math.min(255, c[1]! * k)); px[i * 4 + 2] = Math.max(0, Math.min(255, c[2]! * k)); px[i * 4 + 3] = 255;
  }
  cx.putImageData(img, 0, 0);
  const oku = (x: number, y: number) => { const ix = Math.max(0, Math.min(W - 1, Math.round((x / GEN) * W))), iy = Math.max(0, Math.min(H - 1, Math.round((y / YUK) * H))); return yuk[iy * W + ix]!; };
  return { tuval, yukseklik: oku, kara: (x, y) => oku(x, y) > SU + 0.03 && oku(x, y) < 0.85 };
}

export async function dunyaHaritasiAc(kok: HTMLElement, kendiAd: string, kendiCag: string, durumAc: (id: number) => void) {
  kok.querySelector(".harita-perde")?.remove();
  const kapat = () => perde.remove();
  const tuval = h("canvas", { sinif: "harita-tuval" }) as HTMLCanvasElement;
  const bilgi = h("small", { sinif: "not" }, "Yükleniyor…");
  const perde = h("div", { sinif: "harita-perde", onclick: (e) => { if (e.target === perde) kapat(); } },
    h("div", { sinif: "harita", role: "dialog", "aria-modal": "true", "aria-label": "Dünya haritası" },
      h("div", { sinif: "defter-ust" }, h("h2", null, "🗺 Dünya haritası"), bilgi, h("button", { sinif: "kucuk ikincil", onclick: kapat, "aria-label": "Kapat" }, "✕")),
      h("div", { sinif: "harita-alan" }, tuval),
      h("div", { sinif: "harita-ipucu" }, "Sürükle: gez · Tekerlek: yaklaş · Kabileye dokun: durumunu gör")));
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
  const arazi = araziUret(GEN, YUK);
  for (const n of noktalar) {                                                  // kabileler yalnız karaya kurulur: denizdeyse haritanın ortasına doğru kaydırılır
    for (let t = 0; t < 200 && !arazi.kara(n.x, n.y); t++) { n.x += (GEN / 2 - n.x) * 0.04; n.y += (YUK / 2 - n.y) * 0.04; }
  }
  for (let t = 0; t < 30; t++) for (const a of noktalar) for (const b of noktalar) {
    if (a === b) continue; const dx = b.x - a.x, dy = b.y - a.y, d = Math.hypot(dx, dy) || 1, min = a.r + b.r + 36;
    if (d < min && !b.ben) { const nx = b.x + (dx / d) * (min - d) * 0.5, ny = b.y + (dy / d) * (min - d) * 0.5; if (arazi.kara(nx, ny)) { b.x = nx; b.y = ny; } }
  }

  let olcek = 0.8, ox = 0, oy = 0, secili: Nokta | null = null;
  const ctx = tuval.getContext("2d")!;
  const boyutla = () => { const k = tuval.parentElement!; tuval.width = k.clientWidth * devicePixelRatio; tuval.height = k.clientHeight * devicePixelRatio; };
  const ekrana = (x: number, y: number): [number, number] => [(x * olcek + ox) * devicePixelRatio, (y * olcek + oy) * devicePixelRatio];
  const ciz = () => {
    const W = tuval.width, H = tuval.height;
    ctx.fillStyle = "#143a60"; ctx.fillRect(0, 0, W, H);
    ctx.save(); ctx.scale(devicePixelRatio, devicePixelRatio); ctx.translate(ox, oy); ctx.scale(olcek, olcek);
    ctx.imageSmoothingEnabled = true; ctx.imageSmoothingQuality = "high"; ctx.drawImage(arazi.tuval, 0, 0, GEN, YUK);
    ctx.strokeStyle = "rgba(255,255,255,.35)"; ctx.lineWidth = 1; for (let gx = 0; gx <= GEN; gx += 175) { ctx.beginPath(); ctx.moveTo(gx, 0); ctx.lineTo(gx, YUK); ctx.stroke(); } for (let gy = 0; gy <= YUK; gy += 150) { ctx.beginPath(); ctx.moveTo(0, gy); ctx.lineTo(GEN, gy); ctx.stroke(); }   // enlem-boylam ızgarası
    ctx.strokeStyle = "#e8d9a8"; ctx.lineWidth = 6; ctx.strokeRect(0, 0, GEN, YUK);
    ctx.save(); ctx.translate(GEN - 90, YUK - 90); ctx.fillStyle = "rgba(20,15,10,.85)"; ctx.strokeStyle = "#e8d9a8"; ctx.lineWidth = 2; ctx.beginPath(); ctx.arc(0, 0, 40, 0, 7); ctx.stroke(); ctx.beginPath(); ctx.moveTo(0, -38); ctx.lineTo(9, 0); ctx.lineTo(0, 38); ctx.lineTo(-9, 0); ctx.closePath(); ctx.fill(); ctx.beginPath(); ctx.moveTo(-38, 0); ctx.lineTo(0, 9); ctx.lineTo(38, 0); ctx.lineTo(0, -9); ctx.closePath(); ctx.fillStyle = "rgba(232,217,168,.9)"; ctx.fill(); ctx.fillStyle = "#fff"; ctx.font = "800 15px Nunito,sans-serif"; ctx.textAlign = "center"; ctx.fillText("K", 0, -46); ctx.restore();   // pusula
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
