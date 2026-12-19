/** Portre kullanıcı adından üretilir; aynı ad hep aynı yüzü verir. */
export const ozet = (s: string) => {
  let h = 2166136261;
  for (const c of s) { h ^= c.charCodeAt(0); h = Math.imul(h, 16777619); }
  return h >>> 0;
};
const TEN = ["#f0c9a0", "#e0b48a", "#d9a477", "#c98b5e", "#b97a4f", "#8a5a3c"];
const SAC = ["#2b1a12", "#3b2a20", "#4a3a2a", "#7a2e1a", "#c2562e", "#d8d2c8", "#111111"];
export const RENK = ["#f2b544", "#ff8a6a", "#8fd16a", "#b9a7ff", "#7fc8d6", "#ffb7a3", "#e3a64a"];
const POSTU = ["#7a5236", "#8a5a3a", "#6b4a30", "#5a4636", "#4a2a1a"];

export function Avatar({ ad, boy = 36 }: { ad: string; boy?: number }) {
  const h = ozet(ad);
  const sec = (l: string[], k: number) => l[(h >>> k) % l.length];
  const sac = sec(SAC, 5), tip = (h >>> 17) % 3;
  return (
    <svg className="avatar" width={boy} height={boy} viewBox="0 0 100 100" aria-hidden="true">
      <circle cx="50" cy="50" r="50" fill={sec(RENK, 9)} />
      <path d="M14 100C16 80 32 72 50 72s34 8 36 28z" fill={sec(POSTU, 13)} />
      {tip === 2 && <path d="M27 76C20 30 40 22 50 22s30 8 23 54z" fill={sac} />}
      <ellipse cx="50" cy="49" rx="19" ry="22" fill={sec(TEN, 1)} />
      {tip === 1 && <circle cx="50" cy="20" r="10" fill={sac} />}
      <path d="M30 45C27 20 73 20 70 45C66 31 34 31 30 45z" fill={sac} />
      <circle cx="43" cy="49" r="2.6" fill="#1c2a2c" /><circle cx="57" cy="49" r="2.6" fill="#1c2a2c" />
      <path d="M43 59q7 5 14 0" stroke="#1c2a2c" strokeWidth="2.4" fill="none" strokeLinecap="round" />
    </svg>
  );
}
