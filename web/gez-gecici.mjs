import { chromium } from "playwright-core";
import { execSync } from "node:child_process";
const U = "http://localhost:5080", out = process.argv[2], P = "gezinti-sifresi-1";
const sql = (q) => execSync("docker exec -i dunya20-pg psql -U postgres -d dunya20 -tA", { input: q, encoding: "utf8" }).trim();
const ek = Date.now().toString(36).slice(-4), adlar = ["kz" + ek, "ka" + ek, "kb" + ek];
const b = await chromium.launch({ channel: "msedge", args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist"] });
const log = [];
async function sayfa(w, h) {
  const p = await (await b.newContext({ viewport: { width: w, height: h } })).newPage();
  p.setDefaultTimeout(40000);
  p.on("pageerror", (e) => log.push("HATA " + e.message));
  p.on("console", (m) => ["error", "warning"].includes(m.type()) && log.push(m.type() + " " + m.text().slice(0, 200)));
  return p;
}
const api = (p, yol, d) => p.context().request.post(U + yol, { data: d ?? {} });
try {
  const sef = await sayfa(1440, 860);
  for (const [i, ad] of adlar.entries()) {
    const p = i === 0 ? sef : await sayfa(800, 600);
    await api(p, "/api/kayit", { kullanici: ad, sifre: P, yas: true }); await api(p, "/api/giris", { kullanici: ad, sifre: P });
    if (i === 0) { await api(p, "/api/oda", { ad: "Gerçek Köy" }); sef.kod = (await (await p.context().request.get(U + "/api/oda")).json()).davetKodu; }
    else await api(p, "/api/oda/katil", { kod: sef.kod });
  }
  await api(sef, "/api/sef/meslek", { hedef: adlar[0], meslek: "avci" });
  const odaId = sql(`select "OdaId" from "Oyuncular" o join "AspNetUsers" u on u."Id"=o."Id" where u."UserName"='${adlar[0]}'`);
  for (const [t, s] of Object.entries({ ambar: 2, av_kulubesi: 2, odunluk: 1, sifaci_cadiri: 1, tas_atolyesi: 3, gozcu_kulesi: 2 })) sql(`insert into "Binalar"("OdaId","Tur","Seviye") values (${odaId},'${t}',${s})`);
  sql(`update "Odalar" set "Barinak"=9, "Yiyecek"=64, "Odun"=41, "Tas"=22, "Ot"=6, "KesifPuani"=44, "GelisimPuani"=170, "YukseltHedefi"='odunluk' where "Id"=${odaId}`);
  await api(sef, "/api/gorev/basla", { kod: "kucuk_av" });
  const t0 = Date.now();
  await sef.goto(U);
  await sef.locator(".oyun canvas").waitFor();
  await sef.waitForFunction(() => document.querySelectorAll(".etiket3d").length >= 6, null, { timeout: 60000 });
  await sef.waitForTimeout(2500);
  console.log("ilk yükleme (sn):", ((Date.now() - t0) / 1000).toFixed(1));
  await sef.screenshot({ path: out + "/g-cag1.png" });
  sql(`update "Odalar" set "Cag"='cag2', "Kesifler"='{mizrak,comlek,evcil,tarim}', "GelisimPuani"=320 where "Id"=${odaId}`);
  await sef.waitForTimeout(9000);
  await sef.screenshot({ path: out + "/g-cag2.png" });
  await sef.getByRole("button", { name: "Görevler" }).click();
  await sef.waitForTimeout(600);
  await sef.screenshot({ path: out + "/g-panel.png" });
  const tel = await sayfa(390, 800);
  await tel.goto(U); await tel.getByLabel("Kullanıcı adı").fill(adlar[0]); await tel.getByLabel("Şifre").fill(P);
  await tel.getByRole("button", { name: "Giriş yap" }).click(); await tel.locator(".oyun canvas").waitFor();
  await tel.waitForFunction(() => document.querySelectorAll(".etiket3d").length >= 6, null, { timeout: 60000 }); await tel.waitForTimeout(2500);
  await tel.screenshot({ path: out + "/g-telefon.png" });
  console.log("kaydırma yok:", await sef.evaluate(() => document.documentElement.scrollHeight <= innerHeight + 1), "log:", log.slice(0, 5));
} finally {
  for (const ad of adlar) sql(`delete from "AspNetUsers" where "UserName"='${ad}'`);
  sql(`delete from "Odalar" where "Ad"='Gerçek Köy'`);
  await b.close();
}
