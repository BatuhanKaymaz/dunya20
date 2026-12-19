export const CAGLAR = { yontma: "Yontma Taş Çağı", cilali: "Cilalı Taş Çağı", tunc: "Tunç Çağı", demir: "Demir Çağı" } as const;
export type Cag = keyof typeof CAGLAR;

/** Odanın çağı keşiflerden çıkar. Tunç ve Demir keşifleri henüz yok; yalnızca önizlenebilir. */
export function cagBul(kesifler: string[] | undefined, onizleme?: string): Cag {
  if (onizleme && Object.hasOwn(CAGLAR, onizleme)) return onizleme as Cag;
  return kesifler?.includes("tarim") && kesifler.includes("evcil") ? "cilali" : "yontma";
}
