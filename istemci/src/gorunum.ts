import { svg } from "./h";

const ozet = (s: string) => { let h = 2166136261; for (const c of s) { h ^= c.charCodeAt(0); h = Math.imul(h, 16777619); } return h >>> 0; };
const TEN = ["#f0c9a0", "#e0b48a", "#d9a477", "#c98b5e", "#b97a4f", "#8a5a3c"];
const SAC = ["#2b1a12", "#3b2a20", "#4a3a2a", "#7a2e1a", "#c2562e", "#d8d2c8", "#111111"];
export const RENK = ["#f2b544", "#ff8a6a", "#8fd16a", "#b9a7ff", "#7fc8d6", "#ffb7a3", "#e3a64a"];
const POSTU = ["#7a5236", "#8a5a3a", "#6b4a30", "#5a4636", "#4a2a1a"];

/** Portre kullanıcı adından üretilir. Yalnızca sabit renk listelerinden değer alır. */
export function avatar(ad: string, boy = 36): SVGSVGElement {
  const h = ozet(ad), sec = (l: string[], k: number) => l[(h >>> k) % l.length]!;
  const sac = sec(SAC, 5), tip = (h >>> 17) % 3;
  return svg(`<svg class="avatar" width="${boy}" height="${boy}" viewBox="0 0 100 100" aria-hidden="true">
    <circle cx="50" cy="50" r="50" fill="${sec(RENK, 9)}"/><path d="M14 100C16 80 32 72 50 72s34 8 36 28z" fill="${sec(POSTU, 13)}"/>
    ${tip === 2 ? `<path d="M27 76C20 30 40 22 50 22s30 8 23 54z" fill="${sac}"/>` : ""}
    <ellipse cx="50" cy="49" rx="19" ry="22" fill="${sec(TEN, 1)}"/>
    ${tip === 1 ? `<circle cx="50" cy="20" r="10" fill="${sac}"/>` : ""}
    <path d="M30 45C27 20 73 20 70 45C66 31 34 31 30 45z" fill="${sac}"/>
    <circle cx="43" cy="49" r="2.6" fill="#1c2a2c"/><circle cx="57" cy="49" r="2.6" fill="#1c2a2c"/>
    <path d="M43 59q7 5 14 0" stroke="#1c2a2c" stroke-width="2.4" fill="none" stroke-linecap="round"/></svg>`);
}

/** Gece kampı: ateşin başında her üye için bir figür. */
export function sahne(uyeler: string[]): SVGSVGElement {
  const yildiz = Array.from({ length: 60 }, (_, i) => { const x = ozet("y" + i); return `<circle class="yildiz" cx="${x % 1200}" cy="${(x >>> 11) % 190}" r="${1 + ((x >>> 22) % 3) / 2}" fill="#fff4e0" style="animation-delay:-${((x >>> 5) % 40) / 10}s"/>`; }).join("");
  const cadir = Array.from({ length: Math.min(5, Math.ceil(uyeler.length / 3)) }, (_, i) =>
    `<g transform="translate(${790 + i * 80} ${300 - (i % 2) * 14})"><path d="M-34 24L0-42l34 66z" fill="${i % 2 ? "#9c5b3c" : "#b3704a"}"/><path d="M0-42l34 66H10z" fill="#6f3d2b"/><path d="M-10 24L0 0l10 24z" fill="#ffb347" opacity=".85"/></g>`).join("");
  const figur = uyeler.slice(0, 14).map((ad, i) => {
    const yan = i % 2 ? 1 : -1, sira = Math.floor(i / 2), x = 560 + yan * (72 + sira * 34), y = 316 + (sira % 2) * 10;
    return `<g transform="translate(${x} ${y})"><g class="nefes" style="animation-delay:-${(ozet(ad) % 30) / 10}s"><path d="M-13 22q0-30 13-30t13 30z" fill="${RENK[ozet(ad) % RENK.length]}"/><circle cy="-16" r="9" fill="#e0b48a"/><path d="M-10-17q10-16 20 0-10-6-20 0z" fill="#2b1a12"/></g></g>`;
  }).join("");
  return svg(`<svg class="sahne" viewBox="0 0 1200 360" preserveAspectRatio="xMidYMax slice" role="img" aria-label="Kamp ateşi başında ${uyeler.length} kişi">
    <defs><linearGradient id="gok" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#090b25"/><stop offset=".55" stop-color="#2b2259"/><stop offset="1" stop-color="#c5603f"/></linearGradient>
    <radialGradient id="isik"><stop offset="0" stop-color="#ffb347" stop-opacity=".75"/><stop offset="1" stop-color="#ffb347" stop-opacity="0"/></radialGradient></defs>
    <rect width="1200" height="360" fill="url(#gok)"/>${yildiz}
    <circle cx="960" cy="128" r="34" fill="#ffe9c2"/><circle cx="972" cy="120" r="30" fill="#2b2259" opacity=".55"/>
    <path d="M0 250L130 130l80 70 120-120 150 150 110-90 130 110 140-140 130 130 100-70 110 90v100H0z" fill="#241c4a"/>
    <path d="M0 270q200-60 400-20t420-10q200-40 380 10v110H0z" fill="#1a1536"/>
    <path d="M0 300q300-30 600-8t600-6v74H0z" fill="#3a2430"/><path d="M0 160q90-6 140 60t40 140H0z" fill="#2a1a2c"/><path d="M24 360q-4-90 62-90t62 90z" fill="#0b0716"/>
    ${cadir}<circle class="hale" cx="560" cy="300" r="170" fill="url(#isik)"/>${figur}
    <g transform="translate(560 322) scale(1.35)"><path d="M-34 14L34 0M-34 0l68 14" stroke="#5a3620" stroke-width="11" stroke-linecap="round"/>
    <path class="alev" d="M-24 6C-30-26 2-38-2-72C20-46 36-22 22 6z" fill="#ff5a36"/><path class="alev a2" d="M-15 6C-16-18 4-24 4-48C16-28 24-12 14 6z" fill="#ff9d3c"/>
    <path class="alev a3" d="M-7 6C-8-8 2-12 3-26C11-14 12-4 7 6z" fill="#ffe08a"/></g></svg>`);
}
