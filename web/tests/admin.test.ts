import { expect, test } from "vitest";
import { anon, girisli, rastgeleAd, servis, uyeAc } from "./yardim";

const grup = () => ({ p_id: null, p_ad: rastgeleAd(), p_anket_ac: true, p_anket_kapat: false, p_uye_onayla: false });

test("admin şifreyle girince yetkilidir, üye değildir", async () => {
  const admin = await girisli((await uyeAc(true)).ad);
  expect((await admin.c.rpc("grup_kaydet", grup())).error).toBeNull();
  const uye = await girisli((await uyeAc()).ad);
  expect((await uye.c.rpc("grup_kaydet", grup())).error?.message).toBe("Bu işlem için yetkin yok.");
});
test("oturumlar kapatılınca eski yenileme jetonu çalışmaz", async () => {
  const { ad, id } = await uyeAc();
  const { oturum } = await girisli(ad);
  expect((await servis().rpc("oturumlari_kapat", { p_uye: id })).error).toBeNull();
  expect((await anon().auth.refreshSession({ refresh_token: oturum!.refresh_token })).error).not.toBeNull();
});
