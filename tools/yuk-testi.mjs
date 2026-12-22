// Basit yük testi: giriş yapıp /api/koy'u eşzamanlı çağırır. Kullanım:
//   node tools/yuk-testi.mjs <adres> <kullanıcı> <şifre> [eşzamanlı=20] [saniye=15]
// Şifreyi komut satırı yerine ortam değişkeniyle de verebilirsin: YUK_SIFRE=...
const [adres = "http://localhost:5080", kullanici = "sef.deneme", sifreArg, esz = "20", sn = "15"] = process.argv.slice(2);
const sifre = sifreArg || process.env.YUK_SIFRE;
if (!sifre) { console.error("Şifre gerekli (3. argüman ya da YUK_SIFRE)."); process.exit(1); }
const r = await fetch(adres + "/api/giris", { method: "POST", headers: { "content-type": "application/json" }, body: JSON.stringify({ kullanici, sifre }) });
if (!r.ok) { console.error("Giriş başarısız:", r.status); process.exit(1); }
const cerez = (r.headers.getSetCookie?.() ?? []).map((c) => c.split(";")[0]).join("; ");
const sureler = [], kodlar = {}; const bitis = Date.now() + Number(sn) * 1000;
async function iscı() {
  while (Date.now() < bitis) {
    const t = performance.now();
    const x = await fetch(adres + "/api/koy", { headers: { cookie: cerez } }).catch(() => null);
    sureler.push(performance.now() - t); const k = x?.status ?? "hata"; kodlar[k] = (kodlar[k] ?? 0) + 1; await x?.arrayBuffer();
  }
}
await Promise.all(Array.from({ length: Number(esz) }, iscı));
sureler.sort((a, b) => a - b); const yuzde = (p) => sureler[Math.min(sureler.length - 1, Math.floor(sureler.length * p))]?.toFixed(1);
console.log(`istek: ${sureler.length}  (${(sureler.length / Number(sn)).toFixed(0)}/sn)  eşzamanlı: ${esz}`);
console.log(`gecikme ms → ort ${(sureler.reduce((a, b) => a + b, 0) / sureler.length).toFixed(1)}  p50 ${yuzde(0.5)}  p95 ${yuzde(0.95)}  p99 ${yuzde(0.99)}`);
console.log("durum kodları:", JSON.stringify(kodlar));
