export function normalizeKullanici(ham: string): string | null {
  const ad = ham.trim().toLowerCase().replace(/^@/, "");
  return /^(?!\.)(?!.*\.\.)(?!.*\.$)[a-z0-9._]{1,30}$/.test(ad) ? ad : null;
}
export const sahteEposta = (kullanici: string) => `${kullanici}@uye.dunya20.invalid`;
