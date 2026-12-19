"use server";
import { headers } from "next/headers";
import { redirect } from "next/navigation";
import { normalizeKullanici, sahteEposta } from "@/lib/kullanici-adi";
import { sunucuIstemci } from "@/lib/supabase/server";
import { servisIstemci } from "@/lib/supabase/service";
import { turnstileGecerli } from "@/lib/turnstile";
import type { Sonuc } from "@/lib/hata";

const ADMIN_ADI = "dunya20official";
const metin = (f: FormData, k: string) => String(f.get(k) ?? "");
async function ipAl() {
  const h = await headers();
  return h.get("cf-connecting-ip") ?? h.get("x-forwarded-for")?.split(",")[0] ?? "yerel";
}
async function sinirda(anahtar: string, limit: number, saniye: number) {
  const { data } = await servisIstemci().rpc("hiz_siniri", { p_anahtar: anahtar, p_limit: limit, p_saniye: saniye });
  return data !== true;
}

export async function kayitOl(f: FormData): Promise<Sonuc> {
  const ad = normalizeKullanici(metin(f, "kullanici"));
  const parola = metin(f, "sifre");
  if (!ad) return { hata: "Geçerli bir Instagram kullanıcı adı yaz." };
  if (ad === ADMIN_ADI) return { hata: "Bu ad ayrılmıştır." };
  if (parola.length < 10) return { hata: "Şifre en az 10 karakter olmalı." };
  if (!f.get("yas")) return { hata: "13 yaşından büyük olduğunu onaylamalısın." };
  const ip = await ipAl();
  if (await sinirda(`kayit:${ip}`, 5, 3600)) return { hata: "Çok fazla deneme. Bir saat sonra yeniden dene." };
  if (!(await turnstileGecerli(metin(f, "cf-turnstile-response"), ip))) return { hata: "Bot kontrolü başarısız. Sayfayı yenile." };

  const servis = servisIstemci();
  const { data, error } = await servis.auth.admin.createUser({ email: sahteEposta(ad), password: parola, email_confirm: true });
  if (error) return { hata: error.code === "email_exists" ? "Bu adla kayıtlı biri var." : "Kayıt yapılamadı." };
  const profil = await servis.from("profiller").insert({ id: data.user.id, kullanici: ad });
  if (profil.error) {
    await servis.auth.admin.deleteUser(data.user.id);
    return { hata: "Kayıt yapılamadı." };
  }
  redirect("/giris?kayit=tamam");
}

export async function girisYap(f: FormData): Promise<Sonuc> {
  const ad = normalizeKullanici(metin(f, "kullanici"));
  if (!ad) return { hata: "Kullanıcı adı ya da şifre yanlış." };
  if (await sinirda(`giris:${ad}:${await ipAl()}`, 5, 900)) return { hata: "Çok fazla deneme. 15 dakika sonra yeniden dene." };
  const sb = await sunucuIstemci();
  const { error } = await sb.auth.signInWithPassword({
    email: sahteEposta(ad),
    password: metin(f, "sifre"),
    options: { captchaToken: metin(f, "cf-turnstile-response") },
  });
  if (error) return { hata: "Kullanıcı adı ya da şifre yanlış." };
  redirect(ad === ADMIN_ADI ? "/admin" : "/");
}

export async function cikisYap(): Promise<void> {
  await (await sunucuIstemci()).auth.signOut({ scope: "local" });
  redirect("/");
}

export async function sifreDegistir(f: FormData): Promise<Sonuc> {
  const parola = metin(f, "sifre");
  if (parola.length < 10) return { hata: "Şifre en az 10 karakter olmalı." };
  const { error } = await (await sunucuIstemci()).auth.updateUser({ password: parola });
  return error ? { hata: "Şifre değiştirilemedi." } : { bilgi: "Şifren değişti." };
}
