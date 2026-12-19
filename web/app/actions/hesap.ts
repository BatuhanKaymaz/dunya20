"use server";
import { headers } from "next/headers";
import { redirect } from "next/navigation";
import { normalizeEposta, normalizeKullanici } from "@/lib/kullanici-adi";
import { sunucuIstemci } from "@/lib/supabase/server";
import { servisIstemci } from "@/lib/supabase/service";
import { turnstileGecerli } from "@/lib/turnstile";
import type { Sonuc } from "@/lib/hata";

const AYRILMIS = ["admin", "dunya20official"];
const SITE = process.env.NEXT_PUBLIC_SITE_URL ?? "http://localhost:3210";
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
  const eposta = normalizeEposta(metin(f, "eposta"));
  const ad = normalizeKullanici(metin(f, "kullanici"));
  const parola = metin(f, "sifre");
  if (!eposta) return { hata: "Geçerli bir e-posta adresi yaz." };
  if (!ad) return { hata: "Kullanıcı adı 3–20 karakter olmalı: harf (Türkçe harfsiz), rakam, nokta, alt çizgi." };
  if (AYRILMIS.includes(ad)) return { hata: "Bu ad ayrılmıştır." };
  if (parola.length < 10) return { hata: "Şifre en az 10 karakter olmalı." };
  if (!f.get("yas")) return { hata: "13 yaşından büyük olduğunu onaylamalısın." };
  const ip = await ipAl();
  if (await sinirda(`kayit:${ip}`, 5, 3600)) return { hata: "Çok fazla deneme. Bir saat sonra yeniden dene." };
  if (!(await turnstileGecerli(metin(f, "cf-turnstile-response"), ip))) return { hata: "Bot kontrolü başarısız. Sayfayı yenile." };

  const servis = servisIstemci();
  const { data, error } = await servis.auth.admin.createUser({ email: eposta, password: parola, email_confirm: true });
  if (error) return { hata: error.code === "email_exists" ? "Bu e-posta ile kayıtlı bir hesap var." : "Kayıt yapılamadı." };
  const profil = await servis.from("profiller").insert({ id: data.user.id, kullanici: ad });
  if (profil.error) {
    await servis.auth.admin.deleteUser(data.user.id);
    return { hata: profil.error.code === "23505" ? "Bu kullanıcı adı alınmış." : "Kayıt yapılamadı." };
  }
  redirect("/giris?kayit=tamam");
}

export async function girisYap(f: FormData): Promise<Sonuc> {
  const eposta = normalizeEposta(metin(f, "eposta"));
  if (!eposta) return { hata: "E-posta ya da şifre yanlış." };
  if (await sinirda(`giris:${eposta}:${await ipAl()}`, 5, 900)) return { hata: "Çok fazla deneme. 15 dakika sonra yeniden dene." };
  const sb = await sunucuIstemci();
  const { error } = await sb.auth.signInWithPassword({
    email: eposta,
    password: metin(f, "sifre"),
    options: { captchaToken: metin(f, "cf-turnstile-response") },
  });
  if (error) return { hata: "E-posta ya da şifre yanlış." };
  redirect(metin(f, "donus") === "/admin" ? "/admin" : "/");
}

export async function sifremiUnuttum(f: FormData): Promise<Sonuc> {
  const eposta = normalizeEposta(metin(f, "eposta"));
  if (!eposta) return { hata: "Geçerli bir e-posta adresi yaz." };
  if (await sinirda(`sifre:${await ipAl()}`, 5, 3600)) return { hata: "Çok fazla deneme. Bir saat sonra yeniden dene." };
  const sb = await sunucuIstemci();
  await sb.auth.resetPasswordForEmail(eposta, {
    redirectTo: `${SITE}/auth/donus`,
    captchaToken: metin(f, "cf-turnstile-response"),
  });
  // Hesabın var olup olmadığı belli edilmez.
  return { bilgi: "Bu adresle bir hesap varsa şifre yenileme bağlantısı gönderildi." };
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
