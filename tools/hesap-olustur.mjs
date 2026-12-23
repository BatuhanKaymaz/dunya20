// Test hesapları açar. Kullanım:  node tools/hesap-olustur.mjs <adres> [toplam=20] [sef=3]
// İlk <sef> hesap bir oda kurar (odayı kuran şef olur); kalanlar oyuncudur, mesleğini oyunda kendisi seçer.
// Hesap adı, şifre, kurtarma kodu ve oda kodları tools/hesaplar.txt dosyasına yazılır (git'e girmez).
import { randomBytes } from "node:crypto";
import { writeFileSync } from "node:fs";
const [adres, toplamArg = "20", sefArg = "3"] = process.argv.slice(2);
if (!adres) { console.error("Kullanım: node tools/hesap-olustur.mjs https://adres [toplam] [sef]"); process.exit(1); }
const toplam = Number(toplamArg), sefSayisi = Number(sefArg);
const post = (yol, govde, cerez) => fetch(adres + yol, { method: "POST", headers: { "content-type": "application/json", ...(cerez ? { cookie: cerez } : {}) }, body: JSON.stringify(govde) });
const satirlar = [];
for (let n = 1; n <= toplam; n++) {
  const sef = n <= sefSayisi, no = String(sef ? n : n - sefSayisi).padStart(2, "0");
  const kullanici = (sef ? "sef" : "oyuncu") + no, sifre = randomBytes(9).toString("base64url");
  const r = await post("/api/kayit", { kullanici, eposta: `${kullanici}@dunya20.test`, sifre, yas: true });
  const k = await r.json().catch(() => ({}));
  if (!r.ok) { console.error(`${kullanici}: kayıt başarısız (${r.status}) ${k.hata ?? ""}`); if (r.status === 429) break; continue; }
  let oda = "";
  if (sef) {
    const g = await post("/api/giris", { kullanici, sifre });
    const cerez = (g.headers.getSetCookie?.() ?? []).map((c) => c.split(";")[0]).join("; ");
    const o = await post("/api/oda", { ad: `Deneme odası ${n}` }, cerez);
    oda = " | oda: " + JSON.stringify(await o.json().catch(() => ({})));
  }
  satirlar.push(`${kullanici} | ${sifre} | kurtarma: ${k.kurtarmaKodu}${oda}`);
  console.log("açıldı:", kullanici);
}
writeFileSync(new URL("./hesaplar.txt", import.meta.url), satirlar.join("\n") + "\n");
console.log(`\n${satirlar.length} hesap tools/hesaplar.txt dosyasına yazıldı.`);
