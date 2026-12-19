"use server";
// Yetki kontrolü veritabanı fonksiyonlarında yapılır; buradaki eylemler yalnızca iletir.
import { revalidatePath } from "next/cache";
import { redirect } from "next/navigation";
import { sunucuIstemci } from "@/lib/supabase/server";
import { sonuc, type Sonuc } from "@/lib/hata";
import { odaAdi, sesIslemi } from "@/lib/ses";

const m = (f: FormData, k: string) => String(f.get(k) ?? "");
const n = (f: FormData, k: string) => Number(f.get(k));
const v = (f: FormData, k: string) => !!f.get(k);

async function cagir(fn: string, p?: Record<string, unknown>): Promise<Sonuc> {
  const { error } = await (await sunucuIstemci()).rpc(fn, p);
  revalidatePath("/", "layout");
  return sonuc(error);
}
async function odayaGit(fn: string, p: Record<string, unknown>): Promise<Sonuc> {
  const { data, error } = await (await sunucuIstemci()).rpc(fn, p);
  if (error) return sonuc(error);
  redirect(`/oda/${data}`);
}
async function cikipDon(fn: string, p: Record<string, unknown>): Promise<Sonuc> {
  const { error } = await (await sunucuIstemci()).rpc(fn, p);
  if (error) return sonuc(error);
  redirect("/");
}

export async function odaKur(f: FormData) { return odayaGit("oda_kur", { p_ad: m(f, "ad"), p_davetli: v(f, "davetli"), p_onayli: v(f, "onayli") }); }
export async function odaKatil(f: FormData) { return odayaGit("oda_katil", { p_oda: n(f, "oda") }); }
export async function davetleKatil(f: FormData) { return odayaGit("davetle_katil", { p_kod: m(f, "kod") }); }
export async function odaAyril(f: FormData) {
  const { data } = await (await sunucuIstemci()).auth.getUser();
  if (data.user) await sesIslemi((s) => s.removeParticipant(odaAdi(n(f, "oda")), data.user.id));
  return cikipDon("oda_ayril", { p_oda: n(f, "oda") });
}
export async function odaSil(f: FormData) {
  if (!v(f, "eminim")) return { hata: "Silmek için kutuyu işaretle." };
  const s = await cagir("oda_sil", { p_oda: n(f, "oda") });
  if (s.hata) return s;
  await sesIslemi((c) => c.deleteRoom(odaAdi(n(f, "oda"))));
  redirect("/");
}
export async function odaAyarla(f: FormData) { return cagir("oda_ayarla", { p_oda: n(f, "oda"), p_ad: m(f, "ad"), p_davetli: v(f, "davetli"), p_onayli: v(f, "onayli") }); }
export async function sefDevret(f: FormData) {
  if (!v(f, "eminim")) return { hata: "Devretmek için kutuyu işaretle." };
  return cagir("sef_devret", { p_oda: n(f, "oda"), p_uye: m(f, "uye") });
}
export async function isYap(f: FormData) { return cagir("is_yap", { p_oda: n(f, "oda"), p_is: m(f, "is") }); }
export async function kesfet(f: FormData) { return cagir("kesfet", { p_oda: n(f, "oda"), p_kesif: m(f, "kesif") }); }
export async function oyunuBaslat(f: FormData) { return cagir("oyunu_baslat", { p_oda: n(f, "oda") }); }
export async function uyeKabul(f: FormData) { return cagir("uye_kabul", { p_oda: n(f, "oda"), p_uye: m(f, "uye"), p_kabul: m(f, "kabul") === "1" }); }
export async function uyeCikar(f: FormData) {
  const s = await cagir("uye_cikar", { p_oda: n(f, "oda"), p_uye: m(f, "uye") });
  if (!s.hata) await sesIslemi((c) => c.removeParticipant(odaAdi(n(f, "oda")), m(f, "uye")));
  return s;
}
export async function sustur(f: FormData) {
  const sus = m(f, "sustur") === "1";
  const s = await cagir("sustur", { p_oda: n(f, "oda"), p_uye: m(f, "uye"), p_sustur: sus });
  if (!s.hata) await sesIslemi((c) => c.updateParticipant(odaAdi(n(f, "oda")), m(f, "uye"), { permission: { canPublish: !sus, canSubscribe: true, canPublishData: false } }));
  return s;
}
export async function grupKaydet(f: FormData) {
  return cagir("grup_kaydet", {
    p_oda: n(f, "oda"), p_id: f.get("grup") ? n(f, "grup") : null, p_ad: m(f, "ad"),
    p_anket_ac: v(f, "anket_ac"), p_anket_kapat: v(f, "anket_kapat"), p_uye_kabul: v(f, "uye_kabul"),
    p_mesaj_sil: v(f, "mesaj_sil"), p_sustur: v(f, "sustur"), p_cikar: v(f, "cikar"),
  });
}
export async function grupSil(f: FormData) { return cagir("grup_sil", { p_oda: n(f, "oda"), p_id: n(f, "grup") }); }
export async function grupUyeligi(f: FormData) {
  return cagir("grup_uyeligi", { p_oda: n(f, "oda"), p_grup: n(f, "grup"), p_uye: m(f, "uye"), p_uyede: m(f, "uyede") === "1" });
}
export async function anketAc(f: FormData) { return cagir("anket_ac", { p_oda: n(f, "oda"), p_soru: m(f, "soru"), p_secenekler: m(f, "secenekler").split("\n") }); }
export async function anketKapat(f: FormData) { return cagir("anket_kapat", { p_oda: n(f, "oda"), p_id: n(f, "anket") }); }
export async function oyVer(f: FormData) { return cagir("oy_ver", { p_anket: n(f, "anket"), p_secim: n(f, "secim") }); }
export async function mesajYaz(f: FormData) { return cagir("mesaj_yaz", { p_oda: n(f, "oda"), p_metin: m(f, "metin") }); }
export async function mesajSil(f: FormData) { return cagir("mesaj_sil", { p_mesaj: n(f, "mesaj") }); }
export async function sikayetEt(f: FormData): Promise<Sonuc> {
  const s = await cagir("sikayet_et", { p_oda: n(f, "oda"), p_mesaj: f.get("mesaj") ? n(f, "mesaj") : null, p_neden: m(f, "neden") });
  return s.hata ? s : { bilgi: "Şikâyetin site yöneticisine iletildi." };
}
// site admini
export async function siteKaydet(f: FormData): Promise<Sonuc> {
  const s = await cagir("site_kaydet", { p_karsilama: m(f, "karsilama"), p_duyuru: m(f, "duyuru"), p_kurallar: m(f, "kurallar") });
  return s.hata ? s : { bilgi: "Kaydedildi." };
}
export async function sikayetCoz(f: FormData) { return cagir("sikayet_coz", { p_id: n(f, "sikayet") }); }
export async function odaKapat(f: FormData) {
  const s = await cagir("oda_kapat", { p_oda: n(f, "oda") });
  if (!s.hata) await sesIslemi((c) => c.deleteRoom(odaAdi(n(f, "oda"))));
  return s;
}
export async function engelle(f: FormData) {
  const s = await cagir("engelle", { p_uye: m(f, "uye"), p_engelli: m(f, "engelli") === "1" });
  if (!s.hata && m(f, "engelli") === "1") {
    // engellenen kişi açık olan bütün sesli odalardan düşürülür
    await sesIslemi(async (c) => {
      for (const oda of await c.listRooms()) await c.removeParticipant(oda.name, m(f, "uye")).catch(() => {});
    });
  }
  return s;
}
