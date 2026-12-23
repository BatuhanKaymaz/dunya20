// Test hesapları açar; başka hiçbir şey yapmaz (oda kurmaz, meslek/şeflik atamaz).
// Kullanım:  node tools/hesap-olustur.mjs <adres> [toplam=20] [önek=deneme]
// Oda kuran kişi şef olur, meslekleri oyuncular oyunda kendisi seçer.
// Her hesap açılır açılmaz tools/hesaplar.txt dosyasına eklenir (git'e girmez): ad | şifre | kurtarma kodu.
import { randomBytes } from "node:crypto";
import { appendFileSync } from "node:fs";
const [adres, toplamArg = "20", onek = "deneme"] = process.argv.slice(2);
if (!adres) { console.error("Kullanım: node tools/hesap-olustur.mjs https://adres [toplam] [önek]"); process.exit(1); }
const dosya = new URL("./hesaplar.txt", import.meta.url);
let acilan = 0;
for (let n = 1; n <= Number(toplamArg); n++) {
  const kullanici = onek + String(n).padStart(2, "0"), sifre = randomBytes(9).toString("base64url");
  const r = await fetch(adres + "/api/kayit", { method: "POST", headers: { "content-type": "application/json" }, body: JSON.stringify({ kullanici, eposta: `${kullanici}@dunya20.test`, sifre, yas: true }) });
  const k = await r.json().catch(() => ({}));
  if (!r.ok) { console.error(`${kullanici}: kayıt başarısız (${r.status}) ${k.hata ?? ""}`); if (r.status === 429) break; continue; }
  appendFileSync(dosya, `${kullanici} | ${sifre} | kurtarma: ${k.kurtarmaKodu}\n`);
  acilan++; console.log("açıldı:", kullanici);
}
console.log(`\n${acilan} hesap tools/hesaplar.txt dosyasına yazıldı.`);
