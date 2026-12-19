import { expect, test } from "vitest";
import { normalizeKullanici, sahteEposta } from "@/lib/kullanici-adi";

test("büyük harf, boşluk ve @ temizlenir", () => {
  expect(normalizeKullanici(" @Ayse.Kaya ")).toBe("ayse.kaya");
});
test("geçersiz adlar reddedilir", () => {
  for (const k of ["", ".a", "a.", "a..b", "ayşe", "a b", "x".repeat(31)]) expect(normalizeKullanici(k)).toBeNull();
});
test("sahte e-posta", () => {
  expect(sahteEposta("_ali_")).toBe("_ali_@uye.dunya20.invalid");
});
