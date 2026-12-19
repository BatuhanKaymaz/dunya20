import { createClient } from "@supabase/supabase-js";
import { sahteEposta } from "@/lib/kullanici-adi";

const url = process.env.NEXT_PUBLIC_SUPABASE_URL!;
const secenek = { auth: { persistSession: false, autoRefreshToken: false } };
export const captchaToken = "XXXX.DUMMY.TOKEN.XXXX";
export const sifre = "deneme-sifresi-1";
export const anon = () => createClient(url, process.env.NEXT_PUBLIC_SUPABASE_ANON_KEY!, secenek);
export const servis = () => createClient(url, process.env.SUPABASE_SERVICE_ROLE_KEY!, secenek);
export const rastgeleAd = () => "t_" + Math.random().toString(36).slice(2, 12);

export async function uyeAc(admin = false) {
  const ad = rastgeleAd();
  const s = servis();
  const { data, error } = await s.auth.admin.createUser({ email: sahteEposta(ad), password: sifre, email_confirm: true });
  if (error) throw error;
  const p = await s.from("profiller").insert({ id: data.user.id, kullanici: ad, admin, onayli: admin });
  if (p.error) throw p.error;
  return { id: data.user.id, ad };
}
export async function girisli(ad: string, parola = sifre) {
  const c = anon();
  const { data, error } = await c.auth.signInWithPassword({ email: sahteEposta(ad), password: parola, options: { captchaToken } });
  if (error) throw error;
  return { c, oturum: data.session };
}
