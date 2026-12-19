"use server";
import { sesJetonu } from "@/lib/ses";
import { sunucuIstemci } from "@/lib/supabase/server";

export async function sesKatil(oda: number): Promise<{ url?: string; jeton?: string; hata?: string }> {
  if (!process.env.LIVEKIT_URL) return { hata: "Sesli sohbet henüz ayarlanmadı." };
  const sb = await sunucuIstemci();
  const { data: kim } = await sb.auth.getUser();
  // oda() yalnızca gerçek üyeye üye listesini döndürür; engelli ve çıkarılan üye burada elenir.
  const { data } = await sb.rpc("oda", { p_oda: oda });
  const ben = (data as { uyeler?: { id: string; ad: string; susturuldu: boolean }[] } | null)?.uyeler?.find((u) => u.id === kim.user?.id);
  if (!ben) return { hata: "Bu odanın üyesi değilsin." };
  return { url: process.env.LIVEKIT_URL, jeton: await sesJetonu(oda, ben) };
}
