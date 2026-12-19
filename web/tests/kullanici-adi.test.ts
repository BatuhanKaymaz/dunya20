import { expect, test } from "vitest";
import { normalizeEposta, normalizeKullanici } from "@/lib/kullanici-adi";

test("kullanıcı adı küçük harfe çevrilir ve temizlenir", () => {
  expect(normalizeKullanici(" @Ayse.Kaya ")).toBe("ayse.kaya");
});
test("geçersiz kullanıcı adları reddedilir", () => {
  for (const k of ["", "ab", "ayşe", "a b c", "x".repeat(21)]) expect(normalizeKullanici(k)).toBeNull();
});
test("e-posta temizlenir, geçersizi reddedilir", () => {
  expect(normalizeEposta(" Ali@Ornek.COM ")).toBe("ali@ornek.com");
  for (const e of ["", "ali", "ali@", "a li@x.com"]) expect(normalizeEposta(e)).toBeNull();
});
