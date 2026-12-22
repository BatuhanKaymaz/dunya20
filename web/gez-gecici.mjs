import { chromium } from "playwright-core";
import { execSync } from "node:child_process";
const U = "http://localhost:5080", out = process.argv[2], P = "gezinti-sifresi-1";
const sql = (q) => execSync("docker exec -i dunya20-pg psql -U postgres -d dunya20 -tA", { input: q, encoding: "utf8" }).trim();
const ek = Date.now().toString(36).slice(-4);
const roller = [null, "avci", "asker", "asker", "oduncu", "sifaci", "elci", "insaatci"], gorev = { avci: "kucuk_av", asker: "talim", oduncu: "odun_topla", sifaci: "ot_topla", elci: "elcilik", insaatci: "cadir_kur" };
const adlar = roller.map((_, i) => "kz" + i + ek);
const b = await chromium.launch({ channel: "msedge", args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist"] });
const log = [];
async function sayfa(w, h) {
  const p = await (await b.newContext({ viewport: { width: w, height: h } })).newPage();
  p.setDefaultTimeout(40000);
  p.on("pageerror", (e) => log.push("HATA " + e.message));
  p.on("console", (m) => ["error"].includes(m.type()) && log.push(m.text().slice(0, 160)));
  return p;
}
const api = (p, yol, d) => p.context().request.post(U + yol, { data: d ?? {} });
try {
  const sayfalar = [];
  for (const [i, ad] of adlar.entries()) {
    const p = await sayfa(i === 0 ? 1440 : 600, i === 0 ? 860 : 400); sayfalar.push(p);
    await api(p, "/api/kayit", { kullanici: ad, sifre: P, yas: true }); await api(p, "/api/giris", { kullanici: ad, sifre: P });
    if (i === 0) { await api(p, "/api/oda", { ad: "Ordu Köyü" }); p.kod = (await (await p.context().request.get(U + "/api/oda")).json()).davetKodu; }
    else await api(p, "/api/oda/katil", { kod: sayfalar[0].kod });
  }
  for (const [i, r] of roller.entries()) if (r) await api(sayfalar[0], "/api/sef/meslek", { hedef: adlar[i], meslek: r });
  const odaId = sql(`select "OdaId" from "Oyuncular" o join "AspNetUsers" u on u."Id"=o."Id" where u."UserName"='${adlar[0]}'`);
  for (const [t, s] of Object.entries({ ambar: 2, av_kulubesi: 2, odunluk: 1, sifaci_cadiri: 1, tas_atolyesi: 3, kisla: 2, elcilik: 2 })) sql(`insert into "Binalar"("OdaId","Tur","Seviye") values (${odaId},'${t}',${s})`);
  sql(`update "Odalar" set "Barinak"=12, "Yiyecek"=120, "Odun"=90, "Tas"=40, "Ot"=6, "KesifPuani"=44, "GelisimPuani"=170 where "Id"=${odaId}`);
  for (const [i, r] of roller.entries()) if (r && (r !== "asker" || i === 2)) await api(sayfalar[i], "/api/gorev/basla", { kod: gorev[r] });
  await api(sayfalar[0], "/api/gorev/basla", { kod: "danisma" });
  const sef = sayfalar[0];
  await sef.goto(U);
  await sef.locator(".oyun canvas").waitFor();
  await sef.waitForFunction(() => document.querySelectorAll(".etiket3d").length >= 7, null, { timeout: 60000 });
  await sef.waitForTimeout(6000);
  await sef.screenshot({ path: out + "/h-genel.png" });
  sql(`update "Odalar" set "Cag"='cag2', "Kesifler"='{mizrak,comlek,evcil,tarim}', "GelisimPuani"=320 where "Id"=${odaId}`);
  await sef.waitForTimeout(9000);
  await sef.screenshot({ path: out + "/h-cag2.png" });
  const c = await sef.locator(".oyun canvas").boundingBox();
  await sef.mouse.move(c.x + c.width * 0.62, c.y + c.height * 0.55);
  for (let i = 0; i < 5; i++) { await sef.mouse.wheel(0, -300); await sef.waitForTimeout(150); }
  await sef.waitForTimeout(3500);
  await sef.screenshot({ path: out + "/h-yakin.png" });
  console.log("log:", log.slice(0, 4));
} finally {
  for (const ad of adlar) sql(`delete from "AspNetUsers" where "UserName"='${ad}'`);
  sql(`delete from "Odalar" where "Ad"='Ordu Köyü'`);
  await b.close();
}
