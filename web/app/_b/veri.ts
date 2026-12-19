import { sunucuIstemci } from "@/lib/supabase/server";

export type Ben = { kullanici: string; onayli: boolean; admin: boolean; yetkiler: string[]; dm_kodu: string | null };
export type Anket = { id: number; soru: string; secenekler: string[]; acik: boolean; benim_secim: number | null; sonuclar: number[] | null };
export type Bekleyen = { id: string; kullanici: string; dm_kodu: string };

export async function veriAl() {
  const sb = await sunucuIstemci();
  const [ben, durum, anketler] = await Promise.all([sb.rpc("ben"), sb.rpc("durum"), sb.rpc("anket_listesi")]);
  if (durum.error) throw new Error(durum.error.message);
  return {
    sb,
    ben: ((ben.data as Ben[] | null)?.[0] ?? null) as Ben | null,
    durum: (durum.data as { basladi: boolean; uye_sayisi: number }[])[0],
    anketler: (anketler.data ?? []) as Anket[],
  };
}
