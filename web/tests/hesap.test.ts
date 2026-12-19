import { expect, test } from "vitest";
import { sahteEposta } from "@/lib/kullanici-adi";
import { anon, girisli, rastgeleAd, servis, sifre, uyeAc, captchaToken } from "./yardim";

test("sahte adresle hesap açılır, giriş yapılır ve üye onaysız başlar", async () => {
  const { ad } = await uyeAc();
  const { c } = await girisli(ad);
  const { data, error } = await c.rpc("ben").single<{ onayli: boolean; dm_kodu: string }>();
  expect(error).toBeNull();
  expect(data!.onayli).toBe(false);
  expect(data!.dm_kodu).toMatch(/^ATES-\d{4}$/);
});
test("anon istemci kayıt açamaz", async () => {
  const { error } = await anon().auth.signUp({ email: sahteEposta(rastgeleAd()), password: sifre, options: { captchaToken } });
  expect(error?.message).toMatch(/signups? not allowed|disabled/i);
});
test("hız sınırı: aynı anahtarda 6. deneme reddedilir", async () => {
  const s = servis(), p = { p_anahtar: rastgeleAd(), p_limit: 5, p_saniye: 900 };
  for (let i = 0; i < 5; i++) expect((await s.rpc("hiz_siniri", p)).data).toBe(true);
  expect((await s.rpc("hiz_siniri", p)).data).toBe(false);
});
test("üye tabloyu doğrudan okuyamaz ve hız sınırını çağıramaz", async () => {
  const { ad } = await uyeAc();
  const { c } = await girisli(ad);
  expect((await c.from("profiller").select()).data ?? []).toEqual([]);
  expect((await c.rpc("hiz_siniri", { p_anahtar: "x", p_limit: 1, p_saniye: 1 })).error).not.toBeNull();
});
