import type { Cag } from "@/lib/cag";

/** Çağa göre gökyüzü ve arazi. Ateş ve insanlar Sahne'de ortaktır. */
export const GOK: Record<Cag, [string, string, string]> = {
  yontma: ["#090b25", "#2b2259", "#c5603f"],
  cilali: ["#3d8fc4", "#9fd3d8", "#ffd99a"],
  tunc: ["#2a1038", "#a8452f", "#f2b14a"],
  demir: ["#0e141c", "#37475a", "#8a4a42"],
};

function Koyun({ x, y }: { x: number; y: number }) {
  return (
    <g transform={`translate(${x} ${y})`}>
      <g className="nefes"><ellipse rx="24" ry="16" fill="#f4ecdc" /><circle cx="22" cy="-8" r="9" fill="#3b2a20" /><path d="M-12 12v12M10 12v12" stroke="#3b2a20" strokeWidth="5" /></g>
    </g>
  );
}

export function Manzara({ cag, yapi, tarla }: { cag: Cag; yapi: number; tarla?: boolean }) {
  const sira = Array.from({ length: yapi }, (_, i) => i);
  if (cag === "cilali")
    return (
      <>
        <circle className="hale" cx="980" cy="110" r="44" fill="#fff3c4" />
        <path d="M0 250q180-110 380-30t420-40q220-50 400 40v140H0z" fill="#6f9a52" />
        <path d="M0 290q260-50 540-10t660-20v100H0z" fill="#8fae4c" />
        <path d="M0 322q300-20 620 0t580-10v48H0z" fill="#a9793f" />
        {[0, 1, 2, 3, 4].map((i) => (
          <g key={i} transform={`translate(${40 + i * 70} 326)`}><path d="M0 0h58l-8 30H-10z" fill="#7a5530" /><path d="M4 7h46M1 17h46M-3 26h46" stroke="#f2cc4d" strokeWidth="4" strokeDasharray="4 4" /></g>
        ))}
        {sira.map((i) => (
          <g key={i} transform={`translate(${780 + i * 82} ${300 - (i % 2) * 16})`}>
            <path d="M-34 24v-36q34-30 68 0v36z" fill="#c98a5a" /><path d="M-40-10Q0-56 40-10Q0-24-40-10z" fill="#e0bc56" /><rect x="-8" y="0" width="16" height="24" rx="7" fill="#4a2a1a" />
          </g>
        ))}
        <Koyun x={320} y={292} /><Koyun x={390} y={304} />
      </>
    );
  if (cag === "tunc")
    return (
      <>
        <circle className="hale" cx="240" cy="190" r="70" fill="#ffd27a" />
        <path d="M0 260q300-50 600-10t600-20v130H0z" fill="#7a3b28" />
        <g transform="translate(940 110)" fill="#b96b3a">
          <rect x="-150" y="120" width="300" height="50" /><rect x="-110" y="76" width="220" height="46" fill="#c97c44" /><rect x="-72" y="38" width="144" height="40" /><rect x="-36" y="6" width="72" height="34" fill="#d89050" />
          <path d="M-20 170L-8 6h16l12 164z" fill="#8a4a2a" />
        </g>
        <path d="M0 312q300-14 600 0t600-8v56H0z" fill="#9a5a34" />
        <path d="M0 332q200-18 420 0v28H0z" fill="#2f7f8a" /><path className="suAkis" d="M20 344h360" stroke="#bfe8e4" strokeWidth="3" strokeDasharray="24 30" />
        {sira.map((i) => (
          <g key={i} transform={`translate(${760 + i * 84} ${306 - (i % 2) * 12})`}><rect x="-34" y="-30" width="68" height="54" fill="#d8a06a" /><rect x="-38" y="-38" width="76" height="10" fill="#8a4a2a" /><rect x="-8" width="16" height="24" fill="#3a1c10" /><rect x="14" y="-18" width="12" height="12" fill="#3a1c10" /></g>
        ))}
      </>
    );
  if (cag === "demir")
    return (
      <>
        <circle cx="200" cy="90" r="30" fill="#d5dbe4" />
        <path d="M0 240l160-90 130 80 150-110 180 130 170-90 160 90 250-110v220H0z" fill="#232e3b" />
        <g transform="translate(930 90)" fill="#59636f">
          <rect x="-160" y="90" width="320" height="140" />
          {[-170, -40, 120].map((x, i) => (
            <g key={x} transform={`translate(${x} ${i === 1 ? -10 : 30})`}>
              <rect width="60" height="190" fill="#6b7582" /><path d="M-6 0h72v-22h-14v12h-14v-12h-16v12h-14v-12H-6z" fill="#6b7582" />
              <rect x="23" y="40" width="14" height="30" rx="7" fill="#ffb347" /><path d="M30-22v-44" stroke="#c9ced6" strokeWidth="4" /><path className="bayrak" d="M32-66h38l-10 12 10 12H32z" fill="#c0362c" />
            </g>
          ))}
          <path d="M-34 230v-50a34 34 0 0 1 68 0v50z" fill="#1a1f27" />
        </g>
        <path d="M0 312q300-20 600 0t600-10v58H0z" fill="#2c2a2a" />
        {sira.slice(0, 3).map((i) => (
          <g key={i} transform={`translate(${90 + i * 100} ${308 - (i % 2) * 10})`}><rect x="-34" y="-22" width="68" height="46" fill="#7b5a44" /><path d="M-44-20L0-60l44 40z" fill="#4a2f28" /><rect x="-8" width="16" height="24" fill="#ffb347" opacity=".9" /></g>
        ))}
      </>
    );
  return (
    <>
      <circle cx="960" cy="128" r="34" fill="#ffe9c2" /><circle cx="972" cy="120" r="30" fill="#2b2259" opacity=".55" />
      <path d="M0 250L130 130l80 70 120-120 150 150 110-90 130 110 140-140 130 130 100-70 110 90v100H0z" fill="#241c4a" />
      <path d="M0 270q200-60 400-20t420-10q200-40 380 10v110H0z" fill="#1a1536" />
      <g className="suru">
        {[0, 90, 170].map((x, i) => (
          <g key={x} transform={`translate(${x} ${252 + (i % 2) * 8}) scale(${i ? 0.62 : 0.85})`} fill="#0f0c24">
            <ellipse rx="34" ry="24" /><circle cx="30" cy="-10" r="17" />
            <path d="M42 -6q16 16 4 34" stroke="#0f0c24" strokeWidth="8" fill="none" strokeLinecap="round" />
            <path d="M36 6q14 16 28 2" stroke="#e8dcc0" strokeWidth="3.5" fill="none" />
            <rect x="-24" y="14" width="10" height="22" /><rect x="12" y="14" width="10" height="22" />
          </g>
        ))}
      </g>
      <path d="M0 300q300-30 600-8t600-6v74H0z" fill="#3a2430" />
      <path d="M0 160q90-6 140 60t40 140H0z" fill="#2a1a2c" /><path d="M24 360q-4-90 62-90t62 90z" fill="#0b0716" />
      {tarla && [0, 1, 2].map((i) => (
        <g key={i} transform={`translate(${200 + i * 66} 332)`}><path d="M0 0h58l-8 28H-10z" fill="#6b4a2a" /><path d="M4 6h46M1 15h46M-3 23h46" stroke="#e3c04a" strokeWidth="4" strokeDasharray="4 4" /></g>
      ))}
      {sira.map((i) => (
        <g key={i} transform={`translate(${790 + i * 80} ${300 - (i % 2) * 14})`}>
          <path d="M-34 24L0-42l34 66z" fill={i % 2 ? "#9c5b3c" : "#b3704a"} /><path d="M0-42l34 66H10z" fill="#6f3d2b" />
          <path d="M-10 24L0 0l10 24z" fill="#ffb347" opacity=".85" /><path d="M-6-52L0-42l6-10" stroke="#e8dcc0" strokeWidth="3" fill="none" />
        </g>
      ))}
    </>
  );
}
