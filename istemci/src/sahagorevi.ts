import * as THREE from "three";
import { h } from "./h";
import type { AnlikGorev } from "./alanoyunu";
import type { Koy3D } from "./koy3d";
import { GercekInsan, gercekInsanVar } from "./gercekinsan";
import { Insan, type Mod } from "./insan";

/** Saha görevi: anlık görev artık küçük pencerede değil köyün içinde oynanır. Karakter fareyle (dokunarak) ya da WASD/ok tuşlarıyla yürütülür, kamera onu izler. Sonuç eskisi gibi 0–100 skordur. */
const AYAR: Record<AnlikGorev["mod"], { hedef: number; yonerge: string }> = {
  topla: { hedef: 12, yonerge: "Gideceğin yere tıkla; parlayan nesnelerin üstünden geçerek topla." },
  av: { hedef: 5, yonerge: "Hayvanlara yaklaş: kaçarlar. Köşeye sıkıştırıp yakala!" },
  kes: { hedef: 5, yonerge: "Bir hedefin yanına git ve kısa süre bekleyerek işi bitir; sonra sıradakine geç." },
  kesif: { hedef: 5, yonerge: "Soru işaretli yerlere yürü: ne saklı, gör!" },
  ulastir: { hedef: 3, yonerge: "Haberi karşı bayrağa ulaştır; kurtlardan uzak dur!" },
};
const rast = (a: number, b: number) => a + Math.random() * (b - a);
const simgeDoku = new Map<string, THREE.Texture>();
function simgeDokusu(s: string): THREE.Texture {
  let t = simgeDoku.get(s);
  if (!t) {
    const c = document.createElement("canvas"); c.width = c.height = 128; const x = c.getContext("2d")!;
    x.font = "96px 'Segoe UI Emoji','Apple Color Emoji','Noto Color Emoji',sans-serif"; x.textAlign = "center"; x.textBaseline = "middle"; x.fillText(s, 64, 70);
    t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; simgeDoku.set(s, t);
  }
  return t;
}
type Hedef = { obj: THREE.Group; sprite: THREE.Sprite; x: number; z: number; vx: number; vz: number; ilerleme: number; acildi?: boolean; faz: number; halka: THREE.Mesh; cubuk?: THREE.Sprite };

export function sahaGorevi(koy: Koy3D, g: AnlikGorev, ad: string, meslek: string, cag: string): Promise<number | null> {
  return new Promise((coz) => {
    const ay = AYAR[g.mod], hedefSayi = g.hedef && g.hedef > 0 ? g.hedef : ay.hedef, f = koy.olcekF, sahne = koy.sahneNesnesi;
    const R = 34 * f, havuz = g.simgeler ? g.simgeler.split(",") : [g.simge], hayvanlar = g.mod === "av" && g.simgeler ? havuz : ["🦌", "🐗", "🐇"];
    const secim = () => havuz[Math.floor(rast(0, havuz.length))]!;
    const kok = new THREE.Group(); sahne.add(kok);

    // oyuncu: köyde kullanılan gerçek insan modeli
    const oyuncuAd = ad, gizlenen = koy.figurGizle(oyuncuAd, true);
    const insan = gercekInsanVar() ? new GercekInsan(oyuncuAd, meslek, cag, 1) : new Insan(oyuncuAd, meslek, cag, 1);
    insan.grup.scale.setScalar(2.3); kok.add(insan.grup);
    const o = new THREE.Vector3(gizlenen?.x ?? 0, 0, gizlenen?.z ?? 12 * f), hedef = new THREE.Vector3(); let yuruyor = false, bakis = 0;
    insan.grup.position.copy(o);
    const isaret = new THREE.Mesh(new THREE.RingGeometry(1.2, 1.6, 32), new THREE.MeshBasicMaterial({ color: 0x6ee7a0, transparent: true, opacity: 0.9, side: THREE.DoubleSide, depthWrite: false }));
    isaret.rotation.x = -Math.PI / 2; isaret.position.y = 0.12; isaret.visible = false; kok.add(isaret);

    const hedefler: Hedef[] = [];
    let bayrak: Hedef | null = null, puanDeger = 0, vurus = 0, kalan = g.sure, bitti = false, yaratilan = 0;
    const merkez = o.clone();                                                  // hedefler oyuncunun çevresinde, kameranın göreceği alanda belirir
    const yeri = (rmin = 0.25, rmax = 1) => { const a = rast(0, Math.PI * 2), r = rast(rmin, rmax) * R * 0.32; let x = merkez.x + Math.cos(a) * r, z = merkez.z + Math.sin(a) * r; const rr = Math.hypot(x, z); if (rr > R) { x *= R / rr; z *= R / rr; } return [x, z] as const; };
    const hedefEkle = (simge: string, x: number, z: number, boy = 5, ek: Partial<Hedef> = {}) => {
      const sp = new THREE.Sprite(new THREE.SpriteMaterial({ map: simgeDokusu(simge), transparent: true, depthWrite: false })); sp.scale.set(boy, boy, 1); sp.position.y = boy * 0.55;
      const halka = new THREE.Mesh(new THREE.RingGeometry(boy * 0.45, boy * 0.55, 28), new THREE.MeshBasicMaterial({ color: 0x6ee7a0, transparent: true, opacity: 0.8, side: THREE.DoubleSide, depthWrite: false })); halka.rotation.x = -Math.PI / 2; halka.position.y = 0.1;
      const isin = new THREE.Mesh(new THREE.CylinderGeometry(boy * 0.12, boy * 0.12, 16, 8, 1, true), new THREE.MeshBasicMaterial({ color: 0x6ee7a0, transparent: true, opacity: 0.22, side: THREE.DoubleSide, depthWrite: false })); isin.position.y = 8;   // uzaktan görünen yeşil ışık sütunu
      const grup = new THREE.Group(); grup.position.set(x, 0, z); grup.add(sp, halka, isin); kok.add(grup);
      const n: Hedef = { obj: grup, sprite: sp, x, z, vx: 0, vz: 0, ilerleme: 0, faz: rast(0, 6), halka, ...ek }; hedefler.push(n); return n;
    };
    const sil = (n: Hedef) => { kok.remove(n.obj); hedefler.splice(hedefler.indexOf(n), 1); };
    // başlangıç düzeni
    if (g.mod === "topla") for (let i = 0; i < 7; i++) { const [x, z] = yeri(); hedefEkle(secim(), x, z); yaratilan++; }
    if (g.mod === "av") for (let i = 0; i < 4; i++) { const [x, z] = yeri(0.4); hedefEkle(hayvanlar[i % hayvanlar.length]!, x, z, 4.5); }
    if (g.mod === "kes") for (let i = 0; i < hedefSayi; i++) { const [x, z] = yeri(0.3); hedefEkle(havuz[i % havuz.length]!, x, z, 6.5); }
    if (g.mod === "kesif") for (let i = 0; i < hedefSayi; i++) { const [x, z] = yeri(0.35); hedefEkle("❓", x, z, 5.5); }
    if (g.mod === "ulastir") {
      bayrak = hedefEkle("🚩", merkez.x + 20, merkez.z - 14, 6);
      for (let i = 0; i < 3; i++) { const [x, z] = yeri(0.3, 0.8); hedefEkle("🐺", x, z, 4.5, { vx: rast(-6, 6), vz: rast(-6, 6) }); }
    }

    // arayüz
    const sayac = h("b", null, String(g.sure)), puan = h("b", null, "0");
    const kart = h("div", { sinif: "saha-hud" }, h("div", { sinif: "saha-baslik" }, h("b", null, `${g.simge} ${g.ad}`), h("span", { sinif: "not" }, ay.yonerge)),
      h("div", { sinif: "saha-sayac" }, h("span", null, "⏱ ", sayac, " sn"), h("span", null, `${g.simge} `, puan, ` / ${hedefSayi}`)));
    const vazgec = h("button", { sinif: "ikincil kucuk saha-vazgec", onclick: () => { if (!bitti) kapat(null); } }, "Vazgeç");
    const arayuz = h("div", { sinif: "saha-katman" }, kart, vazgec); koy.kok.append(arayuz);

    // kontrol: fareyle/dokunarak yürü; WASD/ok tuşları kameraya göre yürütür
    koy.zeminTikla = (p) => { hedef.set(p.x, 0, p.z); yuruyor = true; isaret.position.set(p.x, 0.12, p.z); isaret.visible = true; isaret.scale.setScalar(1.6); };
    const tus = new Set<string>();
    const asagi = (e: KeyboardEvent) => { const k = e.key.toLowerCase(); if (["arrowleft", "arrowright", "arrowup", "arrowdown", "a", "d", "w", "s"].includes(k)) { tus.add(k); yuruyor = false; e.preventDefault(); } else if (e.key === "Escape" && !bitti) kapat(null); };
    const yukari = (e: KeyboardEvent) => tus.delete(e.key.toLowerCase());
    document.addEventListener("keydown", asagi); document.addEventListener("keyup", yukari);
    koy.kameraGorev(true, o);

    function kapat(skor: number | null) {
      koy.kareDinleyici = null; koy.zeminTikla = null; koy.kameraGorev(false, null);
      document.removeEventListener("keydown", asagi); document.removeEventListener("keyup", yukari);
      sahne.remove(kok); arayuz.remove(); koy.figurGizle(oyuncuAd, false); coz(skor);
    }
    function bitir() {
      if (bitti) return; bitti = true;
      let skor = Math.round(Math.min(1, puanDeger / hedefSayi) * 100);
      if (g.mod === "ulastir") skor = Math.max(0, skor - vurus * 10);
      kart.replaceChildren(h("div", { sinif: "saha-sonuc" }, h("b", null, `Skor: ${skor}`), h("span", { sinif: "not" }, g.mod === "kesif" ? `${puanDeger} yer keşfedildi.` : `${Math.min(puanDeger, hedefSayi)} / ${hedefSayi} tamamlandı.`)));
      vazgec.textContent = "Ödülü al"; vazgec.classList.remove("ikincil"); vazgec.onclick = () => kapat(skor);
      yuruyor = false; tus.clear();
    }
    const puanla = () => { puanDeger++; puan.textContent = String(Math.min(puanDeger, hedefSayi)); };

    koy.kareDinleyici = (dt, t) => {
      if (!bitti) { kalan -= dt; sayac.textContent = String(Math.max(0, Math.ceil(kalan))); }
      // oyuncu hareketi
      let dx = 0, dz = 0;
      if (!bitti && tus.size) {
        const ileri = koy.kameraIleri(); const sag = new THREE.Vector3(-ileri.z, 0, ileri.x);
        if (tus.has("w") || tus.has("arrowup")) { dx += ileri.x; dz += ileri.z; } if (tus.has("s") || tus.has("arrowdown")) { dx -= ileri.x; dz -= ileri.z; }
        if (tus.has("d") || tus.has("arrowright")) { dx += sag.x; dz += sag.z; } if (tus.has("a") || tus.has("arrowleft")) { dx -= sag.x; dz -= sag.z; }
      } else if (yuruyor && !bitti) { dx = hedef.x - o.x; dz = hedef.z - o.z; if (Math.hypot(dx, dz) < 0.6) { yuruyor = false; isaret.visible = false; dx = dz = 0; } }
      const l = Math.hypot(dx, dz), HIZ = 12;
      const hareketli = l > 0.01 && (tus.size > 0 || yuruyor);
      if (hareketli) { o.x += (dx / l) * Math.min(HIZ * dt, l); o.z += (dz / l) * Math.min(HIZ * dt, l); bakis = Math.atan2(dx, dz); }
      const r = Math.hypot(o.x, o.z); if (r > R * 1.1) { o.x *= (R * 1.1) / r; o.z *= (R * 1.1) / r; }          // surların dışına çıkamaz
      insan.grup.position.copy(o);
      let fark = bakis - insan.grup.rotation.y; fark = Math.atan2(Math.sin(fark), Math.cos(fark)); insan.grup.rotation.y += fark * Math.min(1, dt * 10);
      const yakinKes = g.mod === "kes" && hedefler.some((n) => Math.hypot(n.x - o.x, n.z - o.z) < 5.5);
      const mod: Mod = hareketli ? "yuru" : yakinKes || (g.mod === "topla" && false) ? "calis" : "bekle";
      insan.guncelle(t, mod, 1.4);
      koy.takip = o;
      if (isaret.visible) { isaret.scale.setScalar(Math.max(0.7, isaret.scale.x - dt * 2)); }
      if (bitti) return;
      // hedeflerin davranışı
      for (const n of [...hedefler]) {
        n.sprite.position.y = n.sprite.scale.y * 0.55 + Math.sin(t * 2.4 + n.faz) * 0.25;
        (n.halka.material as THREE.MeshBasicMaterial).opacity = 0.35 + 0.25 * Math.sin(t * 3 + n.faz);
        const m = Math.hypot(n.x - o.x, n.z - o.z);
        if (g.mod === "topla") { if (m < 3) { sil(n); puanla(); } }
        else if (g.mod === "av") {
          if (m < 3) { sil(n); puanla(); const [x, z] = yeri(0.5); hedefEkle(hayvanlar[Math.floor(rast(0, hayvanlar.length))]!, x, z, 4.5); continue; }
          if (m < 22) { n.vx = ((n.x - o.x) / m) * 13; n.vz = ((n.z - o.z) / m) * 13; } else if (Math.random() < 0.02) { n.vx = rast(-3, 3); n.vz = rast(-3, 3); }
          n.x += n.vx * dt; n.z += n.vz * dt; const rr = Math.hypot(n.x, n.z); if (rr > R * 1.05) { n.x *= (R * 1.05) / rr; n.z *= (R * 1.05) / rr; }
          n.obj.position.set(n.x, 0, n.z);
        } else if (g.mod === "kes") {
          if (m < 5.5) { n.ilerleme += dt; n.sprite.material.opacity = Math.max(0.3, 1 - n.ilerleme / 1.8); n.sprite.scale.setScalar(n.sprite.scale.x * (1 - dt * 0.15)); if (n.ilerleme >= 1.8) { sil(n); puanla(); } }
        } else if (g.mod === "kesif") {
          if (!n.acildi && m < 3.5) { n.acildi = true; n.sprite.material.map = simgeDokusu(Math.random() < 0.6 ? "💎" : "🕳️"); n.sprite.material.needsUpdate = true; puanla(); }
        } else if (g.mod === "ulastir") {
          if (n === bayrak) { if (m < 3.5) { puanla(); const [x, z] = yeri(0.5, 0.95); n.x = merkez.x + (n.x > merkez.x ? -20 : 20) + rast(-3, 3); n.z = merkez.z + rast(-16, 16); void x; void z; n.obj.position.set(n.x, 0, n.z); } continue; }
          n.x += n.vx * dt; n.z += n.vz * dt; const rr = Math.hypot(n.x, n.z); if (rr > R) { n.vx = -n.vx; n.vz = -n.vz; n.x *= R / rr; n.z *= R / rr; }
          n.obj.position.set(n.x, 0, n.z);
          if (m < 2.8) { vurus++; o.set(-n.x * 0.5, 0, -n.z * 0.5); yuruyor = false; isaret.visible = false; }
        }
      }
      if (g.mod === "topla" && yaratilan < hedefSayi + 4 && hedefler.length < 8 && Math.random() < 0.05) { const [x, z] = yeri(); hedefEkle(secim(), x, z); yaratilan++; }
      if (kalan <= 0 || puanDeger >= hedefSayi) bitir();
    };
  });
}
