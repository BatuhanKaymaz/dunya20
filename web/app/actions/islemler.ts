"use server";
// Yetki kontrolü veritabanı fonksiyonlarında yapılır; buradaki eylemler yalnızca iletir.
import { revalidatePath } from "next/cache";
import { sunucuIstemci } from "@/lib/supabase/server";
import { servisIstemci } from "@/lib/supabase/service";
import { sonuc, type Sonuc } from "@/lib/hata";

const metin = (f: FormData, k: string) => String(f.get(k) ?? "");
const sayi = (f: FormData, k: string) => Number(f.get(k));

async function cagir(fn: string, p?: Record<string, unknown>): Promise<Sonuc> {
  const { error } = await (await sunucuIstemci()).rpc(fn, p);
  revalidatePath("/", "layout");
  return sonuc(error);
}

export async function onayla(f: FormData) { return cagir("uye_onayla", { p_uye: metin(f, "uye") }); }
export async function reddet(f: FormData) { return cagir("uye_reddet", { p_uye: metin(f, "uye") }); }
export async function anketAc(f: FormData) {
  return cagir("anket_ac", { p_soru: metin(f, "soru"), p_secenekler: metin(f, "secenekler").split("\n") });
}
export async function anketKapat(f: FormData) { return cagir("anket_kapat", { p_id: sayi(f, "anket") }); }
export async function anketSil(f: FormData) { return cagir("anket_sil", { p_id: sayi(f, "anket") }); }
export async function oyVer(f: FormData) { return cagir("oy_ver", { p_anket: sayi(f, "anket"), p_secim: sayi(f, "secim") }); }
export async function oyunuBaslat(f: FormData) {
  if (!f.get("eminim")) return { hata: "Başlatmak için kutuyu işaretle." };
  return cagir("oyunu_baslat");
}
export async function grupKaydet(f: FormData) {
  return cagir("grup_kaydet", {
    p_id: f.get("grup") ? sayi(f, "grup") : null,
    p_ad: metin(f, "ad").trim(),
    p_anket_ac: !!f.get("anket_ac"),
    p_anket_kapat: !!f.get("anket_kapat"),
    p_uye_onayla: !!f.get("uye_onayla"),
  });
}
export async function grupSil(f: FormData) { return cagir("grup_sil", { p_id: sayi(f, "grup") }); }
export async function grupUyeligi(f: FormData) {
  return cagir("grup_uyeligi", { p_grup: sayi(f, "grup"), p_uye: metin(f, "uye"), p_uyede: f.get("uyede") === "1" });
}

export async function sifreSifirla(f: FormData): Promise<Sonuc> {
  const sb = await sunucuIstemci();
  if ((await sb.rpc("admin_mi")).data !== true) return { hata: "Bu işlem için yetkin yok." };
  const uye = metin(f, "uye");
  const servis = servisIstemci();
  const { data: profil } = await servis.from("profiller").select("admin").eq("id", uye).maybeSingle();
  if (!profil || profil.admin) return { hata: "Bu hesabın şifresi buradan sıfırlanamaz." };
  const gecici = Array.from(crypto.getRandomValues(new Uint8Array(12)), (b) => "abcdefghjkmnpqrstuvwxyz23456789"[b % 31]).join("");
  const { error } = await servis.auth.admin.updateUserById(uye, { password: gecici });
  if (error) return { hata: "Şifre sıfırlanamadı." };
  const kapat = await servis.rpc("oturumlari_kapat", { p_uye: uye });
  if (kapat.error) return { hata: "Şifre değişti ama eski oturumlar kapatılamadı." };
  return { bilgi: `Geçici şifre: ${gecici} (bir kez gösterilir, üyeye ilet)` };
}
