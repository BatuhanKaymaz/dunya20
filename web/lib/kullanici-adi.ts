export function normalizeKullanici(ham: string): string | null {
  const ad = ham.trim().toLowerCase().replace(/^@/, "");
  return /^[a-z0-9_.]{3,20}$/.test(ad) ? ad : null;
}
export function normalizeEposta(ham: string): string | null {
  const e = ham.trim().toLowerCase();
  return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(e) && e.length <= 200 ? e : null;
}
