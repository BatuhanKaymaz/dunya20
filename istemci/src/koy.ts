import { svg } from "./h";

export type Bina = { tur: string; ad: string; seviye: number; maks: number };
export type Calisan = { ad: string; gorev: string; bitis: string; meslek: string };
export type KoyDurumu = { cag: string; barinak: number; binalar: Bina[]; calisanlar: Calisan[]; kesifler: string[]; yukseltHedefi: string | null };
export type Tikla = (tur: string) => void;

// Köyün sabit arsaları (CoC gibi): her bina türünün kendi yeri var.
const ARSA: Record<string, [number, number]> = {
  ambar: [500, 178], av_kulubesi: [235, 262], odunluk: [770, 262], sifaci_cadiri: [175, 408], tas_atolyesi: [828, 408], gozcu_kulesi: [655, 520],
};
const MESLEK_BINA: Record<string, string> = { avci: "av_kulubesi", oduncu: "odunluk", sifaci: "sifaci_cadiri", tasusta: "tas_atolyesi", izci: "gozcu_kulesi", insaatci: "ambar", toplayici: "ambar" };
const ozet = (s: string) => { let h = 2166136261; for (const c of s) { h ^= c.charCodeAt(0); h = Math.imul(h, 16777619); } return h >>> 0; };
const SKIN = ["#9c5b3c", "#b3704a", "#8a4e33"], KIL = ["#c98a5a", "#d9a06a", "#b97a4a"];

function cadir(x: number, y: number, i: number, cag: string, olcek = 1): string {
  const c = cag === "cag2"
    ? `<path d="M-30 22v-34q30-26 60 0v34z" fill="${KIL[i % 3]}"/><path d="M-36-10q36-38 72 0-36-12-72 0z" fill="#d8b24f"/><rect x="-7" y="4" width="14" height="18" rx="6" fill="#3a1c10"/>`
    : `<path d="M-32 22L0-42l32 64z" fill="${SKIN[i % 3]}"/><path d="M0-42l32 64H9z" fill="#6f3d2b"/><path d="M-9 22L0 -2l9 24z" fill="#ffb347" opacity=".8"/><path d="M-5-50L0-42l5-8" stroke="#e8dcc0" stroke-width="3" fill="none"/>`;
  return `<g transform="translate(${x} ${y}) scale(${olcek})">${c}</g>`;
}

/** Bir binanın çağa ve seviyeye göre çizimi. Taban merkezi (0,0); seviye büyüdükçe ayrıntı ve boy artar. */
function bina(tur: string, s: number, cag: string): string {
  const k = cag === "cag2";
  const L = (n: number) => s >= n;
  const govde: Record<string, string> = {
    ambar: k
      ? `<ellipse cy="6" rx="${34 + s * 6}" ry="12" fill="#00000030"/><path d="M-26 6q-4-34 26-34t26 34z" fill="#c98a5a"/><path d="M-12-26q12-10 24 0" stroke="#7a4a2a" stroke-width="4" fill="none"/>${L(2) ? `<path d="M30 6q-3-26 18-26t18 26z" fill="#d9a06a"/>` : ""}${L(3) ? `<path d="M-58 6q-3-22 16-22t16 22z" fill="#b97a4a"/>` : ""}`
      : `<ellipse cy="4" rx="${30 + s * 8}" ry="${11 + s * 2}" fill="#1a0f0c"/><ellipse cy="2" rx="${30 + s * 8}" ry="${11 + s * 2}" fill="none" stroke="#8a8f99" stroke-width="5" stroke-dasharray="9 5"/>${L(2) ? `<path d="M-38 6L0-24l38 30z" fill="#9c5b3c"/>` : ""}${L(3) ? `<path d="M-50 12h-30M-50 0h-30" stroke="#e8dcc0" stroke-width="4"/>` : ""}`,
    av_kulubesi: k
      ? `<rect x="-34" y="-30" width="68" height="36" fill="#b3804e"/><path d="M-42-28L0-62l42 34z" fill="#8a4e33"/>${L(2) ? `<path d="M40 6v-30M52 6v-30M40-12h12" stroke="#5a3620" stroke-width="3"/>` : ""}${L(3) ? `<circle cx="-24" cy="-4" r="7" fill="#e8dcc0"/>` : ""}`
      : `<path d="M-34 6L-6-44l40 50z" fill="${SKIN[1]}"/><path d="M-6-44l40 50H8z" fill="#6f3d2b"/><path d="M-44-6L-38-50M-34-8L-30-46" stroke="#e8dcc0" stroke-width="3"/>${L(2) ? `<path d="M40 6l8-44M48 6l8-40" stroke="#5a3620" stroke-width="4"/>` : ""}${L(3) ? `<path d="M-52 6q-22-30 6-52" stroke="#e8dcc0" stroke-width="6" fill="none" stroke-linecap="round"/>` : ""}`,
    odunluk: k
      ? `<rect x="-36" y="-26" width="72" height="30" fill="#8a5a33"/><path d="M-44-24L0-50l44 26z" fill="#6f4426"/>${L(2) ? `<rect x="40" y="-14" width="26" height="18" fill="#a06a3c"/>` : ""}${L(3) ? `<rect x="-66" y="-14" width="26" height="18" fill="#a06a3c"/>` : ""}`
      : Array.from({ length: 4 + s * 4 }, (_, i) => `<rect x="${-30 + (i % 6) * 11}" y="${-6 - Math.floor(i / 6) * 9}" width="10" height="8" rx="4" fill="${i % 2 ? "#8a5a33" : "#a06a3c"}"/>`).join("") + (L(2) ? `<path d="M-40-2L-34-40M40-2L34-40M-40-40h80" stroke="#5a3620" stroke-width="4"/>` : ""),
    sifaci_cadiri: k
      ? `<path d="M-30 6v-26q30-34 60 0v26z" fill="#c98a5a"/><path d="M-34-20q34-30 68 0-34-8-68 0z" fill="#7aa84f"/><circle cx="46" cy="-2" r="6" fill="#6ea04a"/><circle cx="58" cy="2" r="5" fill="#8fd16a"/>${L(3) ? `<circle cx="-48" cy="0" r="6" fill="#ff8a6a"/>` : ""}`
      : `<path d="M-28 6L0-44l28 50z" fill="#7a8a4a"/><path d="M-6 6L0-14l6 20z" fill="#2b1a12"/><path d="M-14-20l-4 14M8-24l4 16" stroke="#8fd16a" stroke-width="3"/>${L(2) ? `<path d="M36 6v-34h26v34M36-16h26" stroke="#5a3620" stroke-width="3" fill="none"/>` : ""}${L(3) ? `<rect x="-52" y="-34" width="10" height="40" fill="#5a3620"/><rect x="-55" y="-30" width="16" height="9" fill="#ff5a36"/>` : ""}`,
    tas_atolyesi: k
      ? `<rect x="-34" y="-24" width="68" height="28" fill="#a89a8a"/><path d="M-40-22L0-48l40 26z" fill="#6f5a4a"/><rect x="-8" y="-12" width="16" height="16" fill="#3a2a22"/>${L(2) ? `<rect x="40" y="-6" width="22" height="10" fill="#7d7d85"/>` : ""}${L(3) ? `<rect x="-62" y="-6" width="22" height="10" fill="#9a9aa2"/>` : ""}`
      : `<path d="M-30 6l8-22h44l8 22z" fill="#8a8f99"/><path d="M-6-16h36l-6-10h-24z" fill="#b8bcc6"/>${Array.from({ length: s + 1 }, (_, i) => `<ellipse cx="${-44 - i * 12}" cy="4" rx="8" ry="6" fill="#7d7d85"/>`).join("")}${L(2) ? `<path d="M30-16l22-20" stroke="#5a3620" stroke-width="5"/><path d="M48-40l12 8-14 6z" fill="#8a8f99"/>` : ""}${L(3) ? `<rect x="-24" y="-60" width="48" height="6" fill="#5a3620"/><path d="M-24 6V-54M24 6V-54" stroke="#5a3620" stroke-width="4"/>` : ""}`,
    gozcu_kulesi: k
      ? `<rect x="-14" y="-${46 + s * 18}" width="28" height="${46 + s * 18}" fill="#8a5a33"/><rect x="-26" y="-${50 + s * 18}" width="52" height="10" fill="#6f4426"/><path d="M-26-${50 + s * 18}L0-${72 + s * 18}l26 22z" fill="#a06a3c"/>`
      : `<path d="M-30 6L-14-${30 + s * 18}h28L30 6z" fill="#7d7d85"/><path d="M-20-${30 + s * 18}h40v-6h-40z" fill="#5a3620"/>${L(2) ? `<path d="M-16-${34 + s * 18}v-22M16-${34 + s * 18}v-22" stroke="#5a3620" stroke-width="4"/>` : ""}${L(3) ? `<ellipse cy="-${64 + s * 14}" rx="12" ry="8" fill="#ff5a36"/><ellipse cy="-${68 + s * 14}" rx="7" ry="6" fill="#ffd27a"/>` : ""}`,
  };
  return govde[tur] ?? "";
}

function arsaBos(tur: string): string {
  return `<g class="bos"><path d="M-36 6l36-16 36 16-36 16z" fill="none" stroke="#ffb547" stroke-width="3" stroke-dasharray="7 6"/><text y="-16" text-anchor="middle" font-size="26">🏗</text></g>`;
}

export function koyCiz(d: KoyDurumu, tikla: Tikla): SVGSVGElement {
  const k = d.cag === "cag2";
  const yildiz = k ? "" : Array.from({ length: 50 }, (_, i) => { const x = ozet("y" + i); return `<circle class="yildiz" cx="${x % 1000}" cy="${(x >>> 11) % 150}" r="${1 + ((x >>> 22) % 3) / 2}" fill="#fff4e0" style="animation-delay:-${((x >>> 5) % 40) / 10}s"/>`; }).join("");
  const cadirlar = Array.from({ length: Math.min(14, d.barinak) }, (_, i) => {
    const a = (i / Math.min(14, Math.max(d.barinak, 6))) * Math.PI * 2 + 0.5;
    return cadir(500 + Math.cos(a) * 205, 345 + Math.sin(a) * 88, i, d.cag, 0.78 + 0.1 * Math.sin(a));
  }).sort().join("");
  const binalar = d.binalar.map((b) => {
    const [x, y] = ARSA[b.tur]!;
    const sec = d.yukseltHedefi === b.tur ? `<ellipse cy="10" rx="58" ry="20" fill="none" stroke="#6ee7a0" stroke-width="3" stroke-dasharray="4 5" class="hedef"/>` : "";
    const rozet = b.seviye ? `<g transform="translate(0 26)"><rect x="-28" y="-9" width="56" height="18" rx="9" fill="#0d0a1fcc" stroke="#ffffff30"/><text text-anchor="middle" y="5" font-size="12" font-weight="800" fill="#ffb547">${b.ad.split(" ")[0]} ${"★".repeat(b.seviye)}</text></g>` : `<g transform="translate(0 28)"><text text-anchor="middle" font-size="12" font-weight="700" fill="#b7aed4">${b.ad}</text></g>`;
    return `<g class="bina" tabindex="0" role="button" aria-label="${b.ad}, seviye ${b.seviye}" data-tur="${b.tur}" transform="translate(${x} ${y})">${sec}${b.seviye ? bina(b.tur, b.seviye, d.cag) : arsaBos(b.tur)}${rozet}</g>`;
  }).join("");
  const isciler = d.calisanlar.map((c, i) => {
    const hedef = MESLEK_BINA[c.meslek] ?? "ambar";
    const [x, y] = ARSA[hedef]!;
    return `<g transform="translate(${x + 40 + (i % 3) * 14} ${y + 16})"><g class="nefes"><path d="M-9 14q0-22 9-22t9 22z" fill="#ffb547"/><circle cy="-12" r="7" fill="#e0b48a"/></g><text y="30" text-anchor="middle" font-size="11" font-weight="800" fill="#fff4e0" stroke="#0d0a1f" stroke-width="3" paint-order="stroke">${c.ad.slice(0, 10)}</text></g>`;
  }).join("");
  const gok = k ? ["#3d8fc4", "#9fd3d8", "#ffd99a"] : ["#090b25", "#2b2259", "#c5603f"];
  const zemin = k ? ["#6f9a52", "#8fae4c"] : ["#3a2430", "#4b3140"];
  const el = svg(`<svg class="koy" viewBox="0 0 1000 620" role="img" aria-label="Köy">
    <defs><linearGradient id="kgok" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${gok[0]}"/><stop offset=".55" stop-color="${gok[1]}"/><stop offset="1" stop-color="${gok[2]}"/></linearGradient>
    <radialGradient id="kisik"><stop offset="0" stop-color="#ffb347" stop-opacity=".7"/><stop offset="1" stop-color="#ffb347" stop-opacity="0"/></radialGradient></defs>
    <rect width="1000" height="620" fill="url(#kgok)"/>${yildiz}
    ${k ? `<circle cx="860" cy="90" r="40" fill="#fff3c4"/>` : `<circle cx="860" cy="95" r="32" fill="#ffe9c2"/><circle cx="871" cy="88" r="28" fill="#2b2259" opacity=".55"/>`}
    <path d="M0 250L120 130l80 80 120-130 150 150 120-100 140 120 120-150 130 130 140-80v250H0z" fill="${k ? "#5f8a4a" : "#241c4a"}"/>
    <path d="M0 290q250-60 500-20t500-30v380H0z" fill="${k ? "#7ea34a" : "#1a1536"}"/>
    <ellipse cx="500" cy="360" rx="470" ry="230" fill="${zemin[0]}"/><ellipse cx="500" cy="360" rx="420" ry="200" fill="${zemin[1]}"/>
    <ellipse cx="500" cy="350" rx="240" ry="108" fill="${k ? "#c9a96a" : "#5b4033"}" opacity=".7"/>
    ${k ? `<g stroke="#8a5a33" stroke-width="5">${Array.from({ length: 36 }, (_, i) => { const a = (i / 36) * Math.PI * 2; return `<path d="M${500 + Math.cos(a) * 440} ${360 + Math.sin(a) * 214}v-16"/>`; }).join("")}</g>` : `<g fill="#8a8f99">${Array.from({ length: 30 }, (_, i) => { const a = (i / 30) * Math.PI * 2; return `<ellipse cx="${500 + Math.cos(a) * 440}" cy="${360 + Math.sin(a) * 214}" rx="9" ry="6"/>`; }).join("")}</g>`}
    ${k ? "" : `<path d="M20 210q40-6 70 40t30 120H20z" fill="#2a1a2c"/><path d="M40 360q-4-70 48-70t48 70z" fill="#0b0716"/>`}
    <circle class="hale" cx="500" cy="345" r="170" fill="url(#kisik)"/>
    ${cadirlar}${binalar}
    <g transform="translate(500 350) scale(1.5)"><path d="M-34 14L34 0M-34 0l68 14" stroke="#5a3620" stroke-width="11" stroke-linecap="round"/>
      <path class="alev" d="M-24 6C-30-26 2-38-2-72C20-46 36-22 22 6z" fill="#ff5a36"/><path class="alev a2" d="M-15 6C-16-18 4-24 4-48C16-28 24-12 14 6z" fill="#ff9d3c"/><path class="alev a3" d="M-7 6C-8-8 2-12 3-26C11-14 12-4 7 6z" fill="#ffe08a"/></g>
    ${isciler}</svg>`);
  el.querySelectorAll<SVGGElement>(".bina").forEach((g) => {
    const git = () => tikla(g.dataset.tur!);
    g.addEventListener("click", git);
    g.addEventListener("keydown", (e) => { if ((e as KeyboardEvent).key === "Enter" || (e as KeyboardEvent).key === " ") { e.preventDefault(); git(); } });
  });
  return el;
}
