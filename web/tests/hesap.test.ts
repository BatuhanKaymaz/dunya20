import { afterAll, expect, test } from "vitest";
import { anon, captchaToken, girisli, rastgeleAd, servis, sifre, silinecek, uyeAc } from "./yardim";

afterAll(async () => { for (const id of silinecek) await servis().auth.admin.deleteUser(id); });

test("e-postayla giriş yapan üye oda kurup şefi olur", async () => {
  const { eposta } = await uyeAc();
  const c = await girisli(eposta);
  const kur = await c.rpc("oda_kur", { p_ad: "Deneme odası", p_davetli: false, p_onayli: false });
  expect(kur.error).toBeNull();
  const { data } = await c.rpc("oda", { p_oda: kur.data });
  expect(data.sef_mi).toBe(true);
});
test("anon istemci doğrudan kayıt açamaz ve oda kuramaz", async () => {
  const kayit = await anon().auth.signUp({ email: `${rastgeleAd()}@ornek.test`, password: sifre, options: { captchaToken } });
  expect(kayit.error?.message).toMatch(/signups? not allowed|disabled/i);
  expect((await anon().rpc("oda_kur", { p_ad: "Kaçak", p_davetli: false, p_onayli: false })).error).not.toBeNull();
});
test("hız sınırı: aynı anahtarda 6. deneme reddedilir", async () => {
  const s = servis(), p = { p_anahtar: rastgeleAd(), p_limit: 5, p_saniye: 900 };
  for (let i = 0; i < 5; i++) expect((await s.rpc("hiz_siniri", p)).data).toBe(true);
  expect((await s.rpc("hiz_siniri", p)).data).toBe(false);
});
test("üye tabloları doğrudan okuyamaz", async () => {
  const c = await girisli((await uyeAc()).eposta);
  for (const t of ["profiller", "odalar", "mesajlar"]) expect((await c.from(t).select()).data ?? []).toEqual([]);
});
