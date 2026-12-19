import { expect, test } from "vitest";
import { TOTP, Secret } from "otpauth";
import { anon, girisli, rastgeleAd, servis, uyeAc } from "./yardim";

const grup = () => ({ p_id: null, p_ad: rastgeleAd(), p_anket_ac: true, p_anket_kapat: false, p_uye_onayla: false });

test("admin iki adımdan önce yetkisiz, TOTP sonrası yetkili", async () => {
  const { ad } = await uyeAc(true);
  const { c } = await girisli(ad);
  expect((await c.rpc("grup_kaydet", grup())).error?.message).toBe("Bu işlem için yetkin yok.");
  const f = await c.auth.mfa.enroll({ factorType: "totp" });
  expect(f.error).toBeNull();
  const code = new TOTP({ secret: Secret.fromBase32(f.data!.totp!.secret) }).generate();
  expect((await c.auth.mfa.challengeAndVerify({ factorId: f.data!.id, code })).error).toBeNull();
  expect((await c.rpc("grup_kaydet", grup())).error).toBeNull();
});
test("oturumlar kapatılınca eski yenileme jetonu çalışmaz", async () => {
  const { ad, id } = await uyeAc();
  const { oturum } = await girisli(ad);
  expect((await servis().rpc("oturumlari_kapat", { p_uye: id })).error).toBeNull();
  expect((await anon().auth.refreshSession({ refresh_token: oturum!.refresh_token })).error).not.toBeNull();
});
