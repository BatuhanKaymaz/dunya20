import { ozet, RENK } from "./Avatar";

/** Gece kampı. Her figür bir üyedir; oyun başlayınca ateş büyür. */
export function Sahne({ uyeler, yanik = true, barinak, tarla, ev }: { uyeler: string[]; yanik?: boolean; barinak?: number; tarla?: boolean; ev?: boolean }) {
  const figurler = uyeler.slice(0, 14);
  const cadir = Math.min(5, Math.ceil((barinak ?? uyeler.length) / 3));
  return (
    <svg className="sahne" viewBox="0 0 1200 360" preserveAspectRatio="xMidYMax slice" role="img" aria-label={`Kamp ateşi başında ${uyeler.length} kişi`}>
      <defs>
        <linearGradient id="gok" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stopColor="#090b25" /><stop offset=".55" stopColor="#2b2259" /><stop offset="1" stopColor="#c5603f" /></linearGradient>
        <radialGradient id="isik"><stop offset="0" stopColor="#ffb347" stopOpacity=".75" /><stop offset="1" stopColor="#ffb347" stopOpacity="0" /></radialGradient>
      </defs>
      <rect width="1200" height="360" fill="url(#gok)" />
      {Array.from({ length: 70 }, (_, i) => {
        const h = ozet("yildiz" + i);
        return <circle key={i} className="yildiz" cx={h % 1200} cy={(h >>> 11) % 190} r={1 + ((h >>> 22) % 3) / 2} fill="#fff4e0" style={{ animationDelay: `${-((h >>> 5) % 40) / 10}s` }} />;
      })}
      <circle cx="960" cy="128" r="34" fill="#ffe9c2" /><circle cx="972" cy="120" r="30" fill="#2b2259" opacity=".55" />
      <path d="M0 250L130 130l80 70 120-120 150 150 110-90 130 110 140-140 130 130 100-70 110 90v100H0z" fill="#241c4a" />
      <path d="M0 270q200-60 400-20t420-10q200-40 380 10v110H0z" fill="#1a1536" />
      <g className="suru">
        {[0, 90, 170].map((x, i) => (
          <g key={x} transform={`translate(${x} ${252 + (i % 2) * 8}) scale(${i ? 0.62 : 0.85})`} fill="#0f0c24">
            <ellipse cx="0" cy="0" rx="34" ry="24" /><circle cx="30" cy="-10" r="17" />
            <path d="M42 -6q16 16 4 34" stroke="#0f0c24" strokeWidth="8" fill="none" strokeLinecap="round" />
            <path d="M36 6q14 16 28 2" stroke="#e8dcc0" strokeWidth="3.5" fill="none" />
            <rect x="-24" y="14" width="10" height="22" /><rect x="12" y="14" width="10" height="22" />
          </g>
        ))}
      </g>
      <path d="M0 300q300-30 600-8t600-6v74H0z" fill="#3a2430" />
      <path d="M0 160q90-6 140 60t40 140H0z" fill="#2a1a2c" /><path d="M24 360q-4-90 62-90t62 90z" fill="#0b0716" />
      {Array.from({ length: cadir }, (_, i) => (
        <g key={i} transform={`translate(${790 + i * 80} ${300 - (i % 2) * 14})`}>
          {ev ? (
            <><path d="M-32 24v-34q32-30 64 0v34z" fill="#c98a5a" /><path d="M-36-10q36-40 72 0-36-12-72 0z" fill="#d9b44a" /><rect x="-8" y="0" width="16" height="24" rx="6" fill="#ffb347" opacity=".85" /></>
          ) : (
            <><path d="M-34 24L0-42l34 66z" fill={i % 2 ? "#9c5b3c" : "#b3704a"} /><path d="M0-42l34 66H10z" fill="#6f3d2b" />
              <path d="M-10 24L0 0l10 24z" fill="#ffb347" opacity=".85" /><path d="M-6-52L0-42l6-10" stroke="#e8dcc0" strokeWidth="3" fill="none" /></>
          )}
        </g>
      ))}
      {tarla && [0, 1, 2, 3].map((i) => (
        <g key={i} transform={`translate(${150 + i * 66} 332)`}><path d="M0 0h58l-8 28H-10z" fill="#6b4a2a" /><path d="M4 6h46M1 15h46M-3 23h46" stroke="#e3c04a" strokeWidth="4" strokeDasharray="4 4" /></g>
      ))}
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
