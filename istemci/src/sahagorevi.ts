import * as THREE from "three";
import { h } from "./h";
import type { AnlikGorev } from "./alanoyunu";
import type { Koy3D } from "./koy3d";
import { GercekInsan, gercekInsanVar } from "./gercekinsan";
import { Insan, type Mod } from "./insan";
import { hayvanYukle, iskeletKopyala, modelYukle } from "./koy3d";

/** Saha görevi: anlık görev artık küçük pencerede değil köyün içinde oynanır. Karakter fareyle (dokunarak) ya da WASD/ok tuşlarıyla yürütülür, kamera onu izler. Sonuç eskisi gibi 0–100 skordur. */
const AYAR: Record<AnlikGorev["mod"], { hedef: number; yonerge: string }> = {
  topla: { hedef: 12, yonerge: "Gideceğin yere tıkla; parlayan nesnelerin üstünden geçerek topla." },
  av: { hedef: 5, yonerge: "Hayvanlara yaklaş: kaçarlar. Köşeye sıkıştırıp yakala!" },
  kes: { hedef: 5, yonerge: "Bir hedefin yanına git, yanında dur: işi yapman birkaç saniye sürer; ilerleme çubuğu dolunca devrilir." },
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
type Hedef = { obj: THREE.Group; sprite: THREE.Sprite; x: number; z: number; vx: number; vz: number; ilerleme: number; acildi?: boolean; faz: number; halka: THREE.Mesh; cubuk?: THREE.Sprite; model?: THREE.Object3D; mixer?: THREE.AnimationMixer; bar?: THREE.Sprite; bar2?: THREE.Sprite; dusuyor?: number; sald?: boolean; aks?: THREE.AnimationAction[]; durum?: number };

export function sahaGorevi(koy: Koy3D, g: AnlikGorev, ad: string, meslek: string, cag: string): Promise<number | null> {
  return new Promise((coz) => {
    const ay = AYAR[g.mod], hedefSayi = g.hedef && g.hedef > 0 ? g.hedef : ay.hedef, f = koy.olcekF, sahne = koy.sahneNesnesi;
    const Rw = 48 * f, ZR = 26, havuz = g.simgeler ? g.simgeler.split(",") : [g.simge], hayvanlar = g.mod === "av" && g.simgeler ? havuz : ["🦌", "🐺", "🦬"];
    const secim = () => havuz[Math.floor(rast(0, havuz.length))]!;
    const kok = new THREE.Group(); sahne.add(kok);

    // oyuncu: köyde kullanılan gerçek insan modeli
    const oyuncuAd = ad, gizlenen = koy.figurGizle(oyuncuAd, true);
    const insan = gercekInsanVar() ? new GercekInsan(oyuncuAd, meslek, cag, 1) : new Insan(oyuncuAd, meslek, cag, 1);
    insan.grup.scale.setScalar(2.3); kok.add(insan.grup);
    const kapiYon = new THREE.Vector3(0.673, 0, 0.74);                  // surun kapısı bu yöne bakar
    const baslangic = kapiYon.clone().multiplyScalar(Rw * 0.62), kapi = kapiYon.clone().multiplyScalar(Rw);
    const o = baslangic.clone(), hedef = new THREE.Vector3(); let yol: THREE.Vector3[] = [];
    void gizlenen; let yuruyor = false, bakis = 0;
    insan.grup.position.copy(o);
    const isaret = new THREE.Mesh(new THREE.RingGeometry(1.2, 1.6, 32), new THREE.MeshBasicMaterial({ color: 0x6ee7a0, transparent: true, opacity: 0.9, side: THREE.DoubleSide, depthWrite: false }));
    isaret.rotation.x = -Math.PI / 2; isaret.position.y = 0.12; isaret.visible = false; kok.add(isaret);

    const hedefler: Hedef[] = [];
    let bayrak: Hedef | null = null, puanDeger = 0, vurus = 0, gecen = 0, bitti = false, yaratilan = 0;
    const merkez = kapiYon.clone().multiplyScalar(Rw + 46 + ZR * 0.6);       // görev alanı surun dışındaki ormanda
    if (new URLSearchParams(location.search).has("test-orman")) { o.copy(merkez).add(new THREE.Vector3(-6, 0, -6)); insan.grup.position.copy(o); }   // yalnız deneme: oyuncu doğrudan ormandaki görev alanında başlar
    const yeri = (rmin = 0.25, rmax = 1) => { const a = rast(0, Math.PI * 2), r = rast(rmin, rmax) * ZR; return [merkez.x + Math.cos(a) * r, merkez.z + Math.sin(a) * r] as const; };
    const hedefEkle = (simge: string, x: number, z: number, boy = 5, ek: Partial<Hedef> = {}) => {
      const sp = new THREE.Sprite(new THREE.SpriteMaterial({ map: simgeDokusu(simge), transparent: true, depthWrite: false })); sp.scale.set(boy, boy, 1); sp.position.y = boy * 0.55;
      const halka = new THREE.Mesh(new THREE.RingGeometry(boy * 0.45, boy * 0.55, 28), new THREE.MeshBasicMaterial({ color: 0x6ee7a0, transparent: true, opacity: 0.8, side: THREE.DoubleSide, depthWrite: false })); halka.rotation.x = -Math.PI / 2; halka.position.y = 0.1;
      const isin = new THREE.Mesh(new THREE.CylinderGeometry(0.1, 0.1, 8, 8, 1, true), new THREE.MeshBasicMaterial({ color: 0x6ee7a0, transparent: true, opacity: 0.3, side: THREE.DoubleSide, depthWrite: false })); isin.position.y = 4;   // uzaktan görünen yeşil ışık sütunu
      const grup = new THREE.Group(); grup.position.set(x, 0, z); grup.add(sp, halka, isin); kok.add(grup);
      const n: Hedef = { obj: grup, sprite: sp, x, z, vx: 0, vz: 0, ilerleme: 0, faz: rast(0, 6), halka, ...ek }; hedefler.push(n); return n;
    };
    const sil = (n: Hedef) => { kok.remove(n.obj); hedefler.splice(hedefler.indexOf(n), 1); };
    /** Av hayvanları: tilki ve at gerçek modelle, diğerleri simgeyle gösterilir. */
    type Av = { model?: string; boy: number; yuk?: number; simge: string; sald?: boolean };
    // emoji -> gerçek hayvan modelleri (Quaternius CC0)
    const TABLO: Record<string, Av[]> = {
      "🦌": [{ model: "q_deer", boy: 5.5, simge: "🦌" }, { model: "q_stag", boy: 6.5, simge: "🦌" }],
      "🐺": [{ model: "q_wolf", boy: 3.6, simge: "🐺", sald: true }], "🦊": [{ model: "tilki", boy: 3.6, simge: "🦊" }],
      "🦬": [{ model: "q_bull", boy: 6.5, simge: "🦬" }],
      "🦆": [{ model: "stork", boy: 4, yuk: 2.5, simge: "🦆" }, { model: "flamingo", boy: 4, yuk: 1.8, simge: "🦆" }, { model: "parrot", boy: 2.4, yuk: 3, simge: "🦆" }], "🐐": [{ model: "q_alpaca", boy: 4.5, simge: "🐐" }], "🐦": [{ model: "parrot", boy: 2.4, yuk: 3, simge: "🐦" }],
      "🐄": [{ model: "q_cow", boy: 6, simge: "🐄" }], "🫏": [{ model: "q_donkey", boy: 5.5, simge: "🫏" }], "🐟": [{ simge: "🐟", boy: 2.4 }],
    };
    const korunma = /koru/i.test(g.ad), amac = /post/i.test(g.ad) ? "🧥 Post için" : korunma ? "🛡 Köyü korumak için" : "🍖 Yemek için";
    const HEPSI: Record<string, string[]> = { yemek: ["🦌", "🦬", "🐐", "🦆", "🐄"], post: ["🐺", "🦊", "🦬", "🦌"], koru: ["🐺"] };
    const amacKodu = /post/i.test(g.ad) ? "post" : korunma ? "koru" : "yemek";
    // yemek için geyik, boğa, dağ keçisi, kuşlar; post için kurt, tilki, boğa, geyik; korunmada kurtlar. Yalnız gerçek modeli olan hayvanlar çıkar.
    const avHavuzu: Av[] = HEPSI[amacKodu]!.flatMap((e2) => TABLO[e2] ?? []).filter((a) => !!a.model);
    if (!avHavuzu.length) avHavuzu.push(...TABLO["🦌"]!);
    const hayvan3d = async (n: Hedef, a: Av) => {
      try {
        const k = await hayvanYukle(a.model!), obj = iskeletKopyala(k.scene);
        obj.traverse((o2) => { if ((o2 as THREE.Mesh).isMesh) { o2.castShadow = true; o2.frustumCulled = false; } });
        const kt = (obj.updateMatrixWorld(true), new THREE.Box3().setFromObject(obj, true)), boy = Math.max(kt.max.x - kt.min.x, kt.max.z - kt.min.z, 0.001); obj.scale.setScalar(a.boy / boy);
        if (!isFinite(boy) || boy < 1e-6) return;                                             // ölçü okunamadıysa simge görünür kalır
        const sar = new THREE.Group(); obj.position.y = a.yuk ?? 0; sar.add(obj); n.obj.add(sar); n.model = sar; n.sprite.visible = false;
        n.mixer = new THREE.AnimationMixer(obj);
        const bul = (ad: string) => k.animations.find((x) => x.name.endsWith(ad));
        const clipler = [bul("Idle") ?? k.animations[0], bul("Walk") ?? k.animations[0], bul("Gallop") ?? bul("Walk") ?? k.animations[0]];
        n.aks = clipler.map((c) => { const e2 = n.mixer!.clipAction(c!); e2.play(); e2.setEffectiveWeight(0); return e2; });
        n.aks[0]!.setEffectiveWeight(1); n.durum = 0;
      } catch { /* model yüklenemezse simge görünür */ }
    };
    /** Toplanacak eşya: bilinen simgeler gerçek 3B modelle (odun, taş, bitki, mantar, ürün) gösterilir. */
    const ESYA: [RegExp, string, number][] = [[/🪵|🪓|🪚|🏗/, "survival/resource-wood", 2.6], [/🪨|⛰|🗿|🧱/, "survival/resource-stone", 2.6], [/🍄/, "nature/mushroom_redGroup", 3], [/🌿|🍃|🌱|🪴|🧵|🌾/, "nature/grass_large", 3], [/🌼|🌸|🌺/, "nature/flower_yellowA", 3.2], [/📦|🧺/, "survival/box", 2.6], [/🍎|🍐|🍏|🫐|🍓|🍇|🥔|🌰|🥜|🍯|🥕|🌽|🎃|🫒|🥚/, "nature/plant_bush", 2.6]];
    const esyaModel = async (n: Hedef, simge: string) => {
      const e2 = ESYA.find(([re]) => re.test(simge)); if (!e2) return;
      try { const m = (await modelYukle(e2[1])).clone(true); m.scale.setScalar(e2[2]); n.model = m; n.obj.add(m); n.sprite.scale.setScalar(2.4); n.sprite.position.y = 4.2; } catch { /* simge kalır */ }
    };
    const yeniTopla = () => { const [x, z] = yeri(); const sm = secim(); const n = hedefEkle(sm, x, z); void esyaModel(n, sm); return n; };
    /** Kesilecek ağaç ya da taş: köydeki gerçek modellerle, ilerleme çubuğuyla. */
    const kesilecek = async (n: Hedef, simge: string) => {
      try {
        const kaya = /🪨|⛏|💎|⛰|🗿/.test(simge), hedefTahta = /🎯|🪖|🗡/.test(simge), m = (await modelYukle(hedefTahta ? "nature/stump_old" : kaya ? "cag/ortak_kaya" : Math.random() < 0.5 ? "cag/ortak_cam" : "cag/ortak_mese")).clone(true);
        m.scale.setScalar(hedefTahta ? 3.2 : kaya ? 1.6 : 1.5); n.model = m; n.obj.add(m); n.sprite.visible = false;
        const cubuk = (renk: number) => { const x = new THREE.Sprite(new THREE.SpriteMaterial({ color: renk, depthTest: false, transparent: true })); x.center.set(0, 0.5); x.renderOrder = 10; return x; };
        n.bar2 = cubuk(0x1a1208); n.bar2.scale.set(4.4, 0.55, 1); n.bar2.position.set(-2.2, 9.5, 0); n.bar = cubuk(0x6ee7a0); n.bar.scale.set(0.001, 0.4, 1); n.bar.position.set(-2.2, 9.5, 0);
        n.bar.visible = n.bar2.visible = false; n.obj.add(n.bar2, n.bar);
      } catch { /* model yüklenemezse simge görünür */ }
    };
    // başlangıç düzeni
    if (g.mod === "topla") for (let i = 0; i < 7; i++) { yeniTopla(); yaratilan++; }
    const yeniHayvan = (i: number) => { const a = avHavuzu[i % avHavuzu.length]!, [x, z] = yeri(0.3); const n = hedefEkle(a.simge, x, z, a.model ? 4.5 : a.boy * 1.4); n.sald = !!a.sald && korunma; if (a.model) void hayvan3d(n, a); return n; };
    if (g.mod === "av") for (let i = 0; i < 14; i++) yeniHayvan(i);   // ormanda bol hayvan var; vurulan/yakalanan yerine yenisi çıkar, sınır yok
    const yeniKes = (i: number) => { const [x, z] = yeri(0.3); const n = hedefEkle(havuz[i % havuz.length]!, x, z, 6.5); void kesilecek(n, havuz[i % havuz.length]!); return n; };
    if (g.mod === "kes") for (let i = 0; i < Math.max(5, hedefSayi); i++) yeniKes(i);
    if (g.mod === "kesif") for (let i = 0; i < hedefSayi; i++) { const [x, z] = yeri(0.35); hedefEkle("❓", x, z, 5.5); }
    if (g.mod === "ulastir") {
      bayrak = hedefEkle("🚩", merkez.x + 20, merkez.z - 14, 6);
      for (let i = 0; i < 3; i++) { const [x, z] = yeri(0.3, 0.8); const kurt = hedefEkle("🐺", x, z, 4.5, { vx: rast(-6, 6), vz: rast(-6, 6) }); void hayvan3d(kurt, TABLO["🐺"]![0]!); }
    }

    // arayüz
    const hedefIsaret = h("small", { sinif: "not" }, ""), sayac = h("b", null, "0:00"), puan = h("b", null, "0");
    const kartDugme = h("button", { sinif: "ikincil kucuk saha-kucult", "aria-label": "Görev kartını küçült ya da aç", onclick: () => { kart.classList.toggle("kapali"); kartDugme.textContent = kart.classList.contains("kapali") ? "▴" : "▾"; } }, "▾");
    const kart = h("div", { sinif: "saha-hud" }, kartDugme, h("div", { sinif: "saha-baslik" }, h("b", null, `${g.simge} ${g.ad}`), h("span", { sinif: "not" }, (g.mod === "av" ? amac + ". Sağ tık: ok at. " : "") + "🌲 Karakter ormana kendisi yürür. Gitmek istediğin yere dokun ya da 📍 Hedefe git düğmesine bas. " + ay.yonerge)),
      h("div", { sinif: "saha-sayac" }, h("span", null, "⏱ ", sayac), h("span", null, `${g.simge} `, puan, ` / ${hedefSayi}`, hedefIsaret)));
    const vazgec = h("button", { sinif: "ikincil kucuk saha-vazgec", onclick: () => { if (!bitti) kapat(null); } }, "Vazgeç");
    const ok = h("div", { sinif: "saha-ok" }, h("span", { sinif: "saha-ok-isaret" }, "➤"), h("small", null, "")); ok.hidden = true;
    const bitirDugme = h("button", { sinif: "kucuk saha-bitir", onclick: () => bitir() }, "✅ Şimdi bitir (ödülü al)"); bitirDugme.hidden = true;
    let okModu = false;
    const okDugme = h("button", { sinif: "kucuk ikincil saha-okmod", onclick: () => { okModu = !okModu; okDugme.classList.toggle("acik", okModu); okDugme.textContent = okModu ? "🏹 Ok modu açık (kapat)" : "🏹 Ok modu"; } }, "🏹 Ok modu"); okDugme.hidden = g.mod !== "av";
    const gitDugme = h("button", { sinif: "kucuk saha-git", onclick: () => hedefeGit() }, "📍 Hedefe git");
    const alt = h("div", { sinif: "saha-alt" }, vazgec, gitDugme, okDugme, bitirDugme);
    const arayuz = h("div", { sinif: "saha-katman" }, kart, alt, ok); koy.kok.append(arayuz);

    // kontrol: fareyle/dokunarak yürü; WASD/ok tuşları kameraya göre yürütür
    /** Ok atışı: sağ tık (telefonda ok modu) ile tıklanan noktaya ok gider; yoluna çıkan hayvan vurulur. */
    const MENZIL = 42, OK_HIZ = 60;                                              // oklar sonsuza gitmez: en çok ~42 birim
    const menzilHalka = new THREE.Mesh(new THREE.RingGeometry(MENZIL - 0.35, MENZIL, 64), new THREE.MeshBasicMaterial({ color: 0xffb547, transparent: true, opacity: 0.35, side: THREE.DoubleSide, depthWrite: false }));
    menzilHalka.rotation.x = -Math.PI / 2; menzilHalka.position.y = 0.15; menzilHalka.visible = false; kok.add(menzilHalka);
    const oklar: { m: THREE.Group; yon: THREE.Vector3; omur: number }[] = [];
    let atisBekle = 0, atisAnim = 0;
    const okAt = (p: THREE.Vector3) => {
      if (bitti || g.mod !== "av" || !okModu || atisBekle > 0) return;   // ok yalnız ok modu açıkken atılır
      const yon = new THREE.Vector3(p.x - o.x, 0, p.z - o.z); if (yon.lengthSq() < 1) return; yon.normalize();
      const m = new THREE.Group();
      const saft = new THREE.Mesh(new THREE.CylinderGeometry(0.07, 0.07, 2.2, 6), new THREE.MeshStandardMaterial({ color: 0x8a6a3a })); saft.rotation.x = Math.PI / 2;
      const uc = new THREE.Mesh(new THREE.ConeGeometry(0.2, 0.5, 8), new THREE.MeshStandardMaterial({ color: 0xc8ccd6, metalness: 0.6, roughness: 0.4 })); uc.rotation.x = Math.PI / 2; uc.position.z = 1.35;
      const tuy = new THREE.Mesh(new THREE.BoxGeometry(0.5, 0.03, 0.5), new THREE.MeshStandardMaterial({ color: 0xc0362c })); tuy.position.z = -1; m.add(saft, uc, tuy);
      m.position.set(o.x + yon.x * 1.5, 3.4, o.z + yon.z * 1.5); m.rotation.y = Math.atan2(yon.x, yon.z); kok.add(m);
      oklar.push({ m, yon, omur: MENZIL / OK_HIZ }); atisBekle = 0.55; atisAnim = 0.5; bakis = Math.atan2(yon.x, yon.z); yuruyor = false; yol = []; isaret.visible = false;
    };
    koy.sagTik = okAt;
    /** En yakın hedefe (gerekirse sur kapısından geçerek) otomatik yürür: ne yapacağını bilmeyen oyuncu tek düğmeyle görevin başına gider. */
    const hedefeGit = () => {
      let en: Hedef | null = null, enM = 1e9;
      for (const n of hedefler) { if (g.mod === "kesif" && n.acildi) continue; if (g.mod === "ulastir" && n !== bayrak) continue; const m = Math.hypot(n.x - o.x, n.z - o.z); if (m < enM) { enM = m; en = n; } }
      const p = en ? new THREE.Vector3(en.x, 0, en.z) : merkez.clone();
      yol = []; if ((Math.hypot(o.x, o.z) < Rw * 0.97) !== (Math.hypot(p.x, p.z) < Rw * 0.97)) yol.push(kapi.clone());
      hedef.copy(p); yol.push(p.clone()); yuruyor = true; isaret.position.set(p.x, 0.12, p.z); isaret.visible = true; isaret.scale.setScalar(1.6);
    };
    koy.zeminTikla = (p) => {
      if (okModu && g.mod === "av") { okAt(p); return; }
      yol = []; const icerde = Math.hypot(o.x, o.z) < Rw * 0.97, hedefIcerde = Math.hypot(p.x, p.z) < Rw * 0.97;
      if (icerde !== hedefIcerde) yol.push(kapi.clone());                                       // sur içinden dışına ya da tersine kapıdan geçer
      hedef.set(p.x, 0, p.z); yol.push(hedef.clone()); yuruyor = true; isaret.position.set(p.x, 0.12, p.z); isaret.visible = true; isaret.scale.setScalar(1.6); };
    const tus = new Set<string>();
    const asagi = (e: KeyboardEvent) => { const k = e.key.toLowerCase(); if (["arrowleft", "arrowright", "arrowup", "arrowdown", "a", "d", "w", "s"].includes(k)) { tus.add(k); yuruyor = false; e.preventDefault(); } else if (e.key === "Escape" && !bitti) kapat(null); };
    const yukari = (e: KeyboardEvent) => tus.delete(e.key.toLowerCase());
    document.addEventListener("keydown", asagi); document.addEventListener("keyup", yukari);
    koy.kameraGorev(true, o); document.body.classList.add("saha-aktif");
    if (!new URLSearchParams(location.search).has("test-orman")) setTimeout(() => { if (!bitti && !yuruyor && !tus.size) hedefeGit(); }, 700);   // görev başlayınca karakter kendiliğinden görev alanına yürümeye başlar   // görev sırasında ekranı kalabalıklaştıran kartlar gizlenir

    function kapat(skor: number | null) {
      koy.kareDinleyici = null; koy.zeminTikla = null; koy.sagTik = null; koy.kameraGorev(false, null); document.body.classList.remove("saha-aktif");
      document.removeEventListener("keydown", asagi); document.removeEventListener("keyup", yukari);
      sahne.remove(kok); arayuz.remove(); koy.figurGizle(oyuncuAd, false); coz(skor);
    }
    function bitir() {
      if (bitti) return; bitti = true;
      let skor = Math.round(Math.min(1, puanDeger / hedefSayi) * 100);
      if (g.mod === "ulastir") skor = Math.max(0, skor - vurus * 10);
      kart.replaceChildren(h("div", { sinif: "saha-sonuc" }, h("b", null, `Skor: ${skor}`), h("span", { sinif: "not" }, g.mod === "kesif" ? `${puanDeger} yer keşfedildi.` : `${puanDeger} / ${hedefSayi} tamamlandı.`)));
      vazgec.textContent = "Ödülü al"; vazgec.classList.remove("ikincil"); vazgec.onclick = () => kapat(skor);
      yuruyor = false; tus.clear();
    }
    const puanla = () => { puanDeger++; puan.textContent = String(puanDeger); if (puanDeger >= hedefSayi) hedefIsaret.textContent = " ✓ hedef tamam, istersen devam et"; };

    koy.kareDinleyici = (dt, t) => {
      if (!bitti) { gecen += dt; sayac.textContent = `${Math.floor(gecen / 60)}:${String(Math.floor(gecen % 60)).padStart(2, "0")}`; }   // süre sınırı yok: istediğin kadar sürebilir
      for (const n of hedefler) n.mixer?.update(dt);
      // oyuncu hareketi
      let dx = 0, dz = 0;
      if (!bitti && tus.size) {
        const ileri = koy.kameraIleri(); const sag = new THREE.Vector3(-ileri.z, 0, ileri.x);
        if (tus.has("w") || tus.has("arrowup")) { dx += ileri.x; dz += ileri.z; } if (tus.has("s") || tus.has("arrowdown")) { dx -= ileri.x; dz -= ileri.z; }
        if (tus.has("d") || tus.has("arrowright")) { dx += sag.x; dz += sag.z; } if (tus.has("a") || tus.has("arrowleft")) { dx -= sag.x; dz -= sag.z; }
      } else if (yuruyor && !bitti) {
        const ht = yol[0] ?? hedef; dx = ht.x - o.x; dz = ht.z - o.z;
        if (Math.hypot(dx, dz) < 0.8) { if (yol.length > 1) { yol.shift(); dx = yol[0]!.x - o.x; dz = yol[0]!.z - o.z; } else { yuruyor = false; yol = []; isaret.visible = false; dx = dz = 0; } }
      }
      const l = Math.hypot(dx, dz), HIZ = 12;
      const hareketli = l > 0.01 && (tus.size > 0 || yuruyor);
      if (hareketli) { o.x += (dx / l) * Math.min(HIZ * dt, l); o.z += (dz / l) * Math.min(HIZ * dt, l); bakis = Math.atan2(dx, dz); }
      const r = Math.hypot(o.x, o.z), RMAX = Rw * 2.8; if (r > RMAX) { o.x *= RMAX / r; o.z *= RMAX / r; }          // haritanın ucuna kadar gidebilir
      insan.grup.position.copy(o);
      let fark = bakis - insan.grup.rotation.y; fark = Math.atan2(Math.sin(fark), Math.cos(fark)); insan.grup.rotation.y += fark * Math.min(1, dt * 10);
      const kesilen = g.mod === "kes" && !hareketli ? hedefler.find((n) => !n.dusuyor && Math.hypot(n.x - o.x, n.z - o.z) < 6.5) : undefined, yakinKes = !!kesilen;
      if (kesilen) bakis = Math.atan2(kesilen.x - o.x, kesilen.z - o.z);
      atisBekle = Math.max(0, atisBekle - dt); atisAnim = Math.max(0, atisAnim - dt);
      const yayAcik = g.mod === "av" && (okModu || atisAnim > 0); (insan as { yayGoster?: (b: boolean) => void }).yayGoster?.(yayAcik);
      menzilHalka.visible = g.mod === "av" && okModu; menzilHalka.position.set(o.x, 0.15, o.z);
      const mod: Mod = atisAnim > 0 ? "calis" : hareketli ? "yuru" : yakinKes || (g.mod === "topla" && false) ? "calis" : "bekle";
      insan.guncelle(t, mod, 1.4);
      koy.takip = o;
      {                                                                           // görev oku: hedef ekranın dışındaysa yönünü gösterir (MMO görev işareti gibi)
        let en: Hedef | null = null, enM = 1e9;
        for (const n of hedefler) { if (g.mod === "kesif" && n.acildi) continue; if (g.mod === "ulastir" && n !== bayrak) continue; const m = Math.hypot(n.x - o.x, n.z - o.z); if (m < enM) { enM = m; en = n; } }
        if (!en || bitti) ok.hidden = true;
        else {
          const e = koy.ekranaCevir(new THREE.Vector3(en.x, 2, en.z));
          if (e.icinde) ok.hidden = true;
          else {
            ok.hidden = false; const cx = e.w / 2, cy = e.h / 2; let ax = e.x - cx, ay = e.y - cy; if (e.x === cx && e.y === cy) ay = -1;
            const aci = Math.atan2(ay, ax), ust = e.w < 700 ? 215 : 130, alt = e.w < 700 ? 190 : 90, kenarY = Math.sin(aci) > 0 ? cy - alt : cy - ust, k = Math.min((cx - 46) / Math.max(1e-3, Math.abs(Math.cos(aci))), kenarY / Math.max(1e-3, Math.abs(Math.sin(aci))));   // ok, üst kartların ve alt düğmelerin üstüne binmesin
            ok.style.transform = `translate(${cx + Math.cos(aci) * k - 24}px, ${cy + Math.sin(aci) * k - 24}px)`;
            (ok.firstChild as HTMLElement).style.transform = `rotate(${aci}rad)`; (ok.lastChild as HTMLElement).textContent = `${Math.round(enM)} m`;
          }
        }
      }
      if (isaret.visible) { isaret.scale.setScalar(Math.max(0.7, isaret.scale.x - dt * 2)); }
      for (const ok2 of [...oklar]) {
        ok2.m.position.addScaledVector(ok2.yon, OK_HIZ * dt); ok2.omur -= dt;
        const vurulan = bitti ? undefined : hedefler.find((n) => g.mod === "av" && Math.hypot(n.x - ok2.m.position.x, n.z - ok2.m.position.z) < 2.4);
        if (vurulan) { sil(vurulan); puanla(); yeniHayvan(Math.floor(rast(0, 9))); ok2.omur = 0; }
        if (ok2.omur <= 0) { kok.remove(ok2.m); oklar.splice(oklar.indexOf(ok2), 1); }
      }
      if (bitti) return;
      // hedeflerin davranışı
      for (const n of [...hedefler]) {
        n.sprite.position.y = n.sprite.scale.y * 0.55 + Math.sin(t * 2.4 + n.faz) * 0.25;
        (n.halka.material as THREE.MeshBasicMaterial).opacity = 0.35 + 0.25 * Math.sin(t * 3 + n.faz);
        const m = Math.hypot(n.x - o.x, n.z - o.z);
        if (g.mod === "topla") { if (m < 3) { sil(n); puanla(); } }
        else if (g.mod === "av") {
          if (m < 3) { sil(n); puanla(); yeniHayvan(Math.floor(rast(0, 9))); continue; }
          if (n.sald && m < 34) { n.vx = ((o.x - n.x) / m) * 8; n.vz = ((o.z - n.z) / m) * 8; }                 // yırtıcılar köye saldırır: sana doğru koşar
          else if (m < 22) { n.vx = ((n.x - o.x) / m) * 13; n.vz = ((n.z - o.z) / m) * 13; } else if (Math.random() < 0.02) { n.vx = rast(-3, 3); n.vz = rast(-3, 3); }
          if (n.aks) { const hz = Math.hypot(n.vx, n.vz), d2 = hz > 7 ? 2 : hz > 0.8 ? 1 : 0; if (d2 !== n.durum) { n.aks.forEach((a2, i2) => a2.setEffectiveWeight(i2 === d2 ? 1 : 0)); n.durum = d2; } }
          n.x += n.vx * dt; n.z += n.vz * dt; { const bx = n.x - merkez.x, bz = n.z - merkez.z, rr = Math.hypot(bx, bz); if (rr > ZR * 1.5) { n.x = merkez.x + (bx * ZR * 1.5) / rr; n.z = merkez.z + (bz * ZR * 1.5) / rr; } }
          n.obj.position.set(n.x, 0, n.z);
          if (n.model && (n.vx || n.vz)) n.model.rotation.y = Math.atan2(n.vx, n.vz);
        } else if (g.mod === "kes") {
          const SURE = 6;                                                       // bir ağacı kesmek ~6 saniye sürer: sallanır, çubuk dolar, sonra devrilir
          if (n.dusuyor !== undefined) {
            n.dusuyor += dt; if (n.model) { n.model.rotation.z = Math.min(1.45, n.dusuyor * 1.9) * (n.faz > 3 ? 1 : -1); n.model.position.y = -n.dusuyor * 0.4; }
            if (n.dusuyor > 1.1) { sil(n); puanla(); yeniKes(Math.floor(rast(0, 9))); }
          } else if (m < 6.5 && !yuruyor && !tus.size) {
            n.ilerleme += dt; if (n.model) n.model.rotation.z = Math.sin(t * 22) * 0.025 * (1 + n.ilerleme);
            if (n.bar && n.bar2) { n.bar.visible = n.bar2.visible = true; n.bar.scale.x = Math.max(0.001, 4.4 * (n.ilerleme / SURE)); }
            if (n.ilerleme >= SURE) { n.dusuyor = 0; if (n.bar && n.bar2) n.bar.visible = n.bar2.visible = false; }
          }
        } else if (g.mod === "kesif") {
          if (!n.acildi && m < 3.5) { n.acildi = true; n.sprite.material.map = simgeDokusu(Math.random() < 0.6 ? "💎" : "🕳️"); n.sprite.material.needsUpdate = true; puanla(); if (hedefler.filter((x2) => !x2.acildi).length < 3) { const [x2, z2] = yeri(0.5, 1); hedefEkle("❓", x2, z2, 5.5); } }
        } else if (g.mod === "ulastir") {
          if (n === bayrak) { if (m < 3.5) { puanla(); const [x, z] = yeri(0.5, 0.95); n.x = merkez.x + (n.x > merkez.x ? -20 : 20) + rast(-3, 3); n.z = merkez.z + rast(-16, 16); void x; void z; n.obj.position.set(n.x, 0, n.z); } continue; }
          if (n.aks && n.durum !== 1) { n.aks.forEach((a2, i2) => a2.setEffectiveWeight(i2 === 1 ? 1 : 0)); n.durum = 1; }
          if (n.model) n.model.rotation.y = Math.atan2(n.vx, n.vz);
          n.x += n.vx * dt; n.z += n.vz * dt; { const bx = n.x - merkez.x, bz = n.z - merkez.z, rr = Math.hypot(bx, bz); if (rr > ZR) { n.vx = -n.vx; n.vz = -n.vz; n.x = merkez.x + (bx * ZR) / rr; n.z = merkez.z + (bz * ZR) / rr; } }
          n.obj.position.set(n.x, 0, n.z);
          if (m < 2.8) { vurus++; o.copy(kapi).multiplyScalar(1.15); yol = []; yuruyor = false; isaret.visible = false; }
        }
      }
      if (g.mod === "topla" && hedefler.length < 8 && Math.random() < 0.05) { yeniTopla(); yaratilan++; }
      bitirDugme.hidden = bitti || puanDeger < Math.ceil(hedefSayi / 2);
      bitirDugme.textContent = puanDeger >= hedefSayi ? "✅ Görev tamam: ödülü al" : "✅ Şimdi bitir (ödülü al)";
    };
  });
}
