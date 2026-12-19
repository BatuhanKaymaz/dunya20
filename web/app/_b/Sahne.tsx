import type { Cag } from "@/lib/cag";
import { ozet, RENK } from "./Avatar";
import { GOK, Manzara } from "./Manzara";

/** Gece kampı. Her figür bir üyedir; oyun başlayınca ateş büyür. */
export function Sahne({ uyeler, yanik = true, barinak, tarla, cag = "yontma" }: { uyeler: string[]; yanik?: boolean; barinak?: number; tarla?: boolean; cag?: Cag }) {
  const [ust, orta, ufuk] = GOK[cag];
  const figurler = uyeler.slice(0, 14);
  const cadir = Math.min(5, Math.ceil((barinak ?? uyeler.length) / 3));
  return (
    <svg className="sahne" viewBox="0 0 1200 360" preserveAspectRatio="xMidYMax slice" role="img" aria-label={`Kamp ateşi başında ${uyeler.length} kişi`}>
      <defs>
        <linearGradient id={`gok-${cag}`} x1="0" y1="0" x2="0" y2="1"><stop offset="0" stopColor={ust} /><stop offset=".55" stopColor={orta} /><stop offset="1" stopColor={ufuk} /></linearGradient>
        <radialGradient id="isik"><stop offset="0" stopColor="#ffb347" stopOpacity=".75" /><stop offset="1" stopColor="#ffb347" stopOpacity="0" /></radialGradient>
      </defs>
      <rect width="1200" height="360" fill={`url(#gok-${cag})`} />
      {cag !== "cilali" && Array.from({ length: cag === "yontma" ? 70 : 30 }, (_, i) => {
        const h = ozet("yildiz" + i);
        return <circle key={i} className="yildiz" cx={h % 1200} cy={(h >>> 11) % 190} r={1 + ((h >>> 22) % 3) / 2} fill="#fff4e0" style={{ animationDelay: `${-((h >>> 5) % 40) / 10}s` }} />;
      })}
      <Manzara cag={cag} yapi={cadir} tarla={tarla} />
      <circle className="hale" cx="560" cy="300" r={yanik ? 170 : 110} fill="url(#isik)" />
      {figurler.map((ad, i) => {
        const yan = i % 2 ? 1 : -1, sira = Math.floor(i / 2);
        const x = 560 + yan * (72 + sira * 34), y = 316 + (sira % 2) * 10;
        return (
          <g key={ad} transform={`translate(${x} ${y})`}>
            <g className="nefes" style={{ animationDelay: `${-(ozet(ad) % 30) / 10}s` }}>
              <path d="M-13 22q0-30 13-30t13 30z" fill={RENK[ozet(ad) % RENK.length]} />
              <circle cy="-16" r="9" fill="#e0b48a" /><path d="M-10-17q10-16 20 0-10-6-20 0z" fill="#2b1a12" />
            </g>
          </g>
        );
      })}
      <g transform={`translate(560 322) scale(${yanik ? 1.35 : 0.9})`}>
        <path d="M-34 14L34 0M-34 0l68 14" stroke="#5a3620" strokeWidth="11" strokeLinecap="round" />
        <path className="alev" d="M-24 6C-30-26 2-38-2-72C20-46 36-22 22 6z" fill="#ff5a36" />
        <path className="alev a2" d="M-15 6C-16-18 4-24 4-48C16-28 24-12 14 6z" fill="#ff9d3c" />
        <path className="alev a3" d="M-7 6C-8-8 2-12 3-26C11-14 12-4 7 6z" fill="#ffe08a" />
        {[0, 1, 2, 3, 4, 5].map((i) => <circle key={i} className="kivilcim" cx={-14 + i * 6} cy="-40" r="2.2" fill="#ffd27a" style={{ animationDelay: `${-i * 0.55}s` }} />)}
      </g>
    </svg>
  );
}
