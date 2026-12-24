import * as THREE from "three";
import { GLTFLoader } from "three/addons/loaders/GLTFLoader.js";
import { OrbitControls } from "three/addons/controls/OrbitControls.js";
import { CSS2DObject, CSS2DRenderer } from "three/addons/renderers/CSS2DRenderer.js";
import { RGBELoader } from "three/addons/loaders/RGBELoader.js";
import { EffectComposer } from "three/addons/postprocessing/EffectComposer.js";
import { RenderPass } from "three/addons/postprocessing/RenderPass.js";
import { UnrealBloomPass } from "three/addons/postprocessing/UnrealBloomPass.js";
import { ShaderPass } from "three/addons/postprocessing/ShaderPass.js";
import { OutputPass } from "three/addons/postprocessing/OutputPass.js";
import { clone as iskeletKopyala } from "three/addons/utils/SkeletonUtils.js";
export { iskeletKopyala };
import { mergeGeometries } from "three/addons/utils/BufferGeometryUtils.js";
import { Halk, type Uye } from "./halk";
import { gercekInsanHazirla } from "./gercekinsan";

export type BinaD = { tur: string; ad: string; seviye: number; maks: number };
export type Isci = { ad: string; gorev: string; meslek: string };
export type KoyDurum = { olaylar?: string[]; mevsim?: string; cag: string; barinak: number; halk: number; binalar: BinaD[]; calisanlar: Isci[]; uyeler: Uye[]; yukseltHedefi: string | null; moral: number; gelisim: number };

/** Her binanın kendi arsası (x, z). Köyün merkezinde kamp ateşi vardır. */
const ARSA_TEMEL: Record<string, [number, number]> = {
  ambar: [-6, 15.5], av_kulubesi: [-11.5, -5], odunluk: [11.5, -5], sifaci_cadiri: [-10, 7.5], tas_atolyesi: [10.5, 8], gozcu_kulesi: [2.5, 14], kisla: [14.5, 3.5], elcilik: [-15, 2],
};
const BUYUME = 2.4;   // köy yarıçapı çarpanı
const ARSA: Record<string, [number, number]> = Object.fromEntries(Object.entries(ARSA_TEMEL).map(([t, [x, z]]) => [t, [x * BUYUME, z * BUYUME]]));
/** Telefon/tablet (dokunmatik ya da dar ekran): daha az doğa, gölge yalnız binalarda ve insanlarda, daha düşük çözünürlük. */
const MOBIL = matchMedia("(pointer: coarse)").matches || innerWidth < 900;
const YOG = MOBIL ? 0.45 : 1;                         // ağaç, kaya, ot sayısı çarpanı

/** Hareket etmeyen parçaları (ağaç, kaya, ev, sur...) malzemeye ve bölgeye göre tek geometride birleştirir: çizim çağrısı binlerden birkaç yüze iner, telefonda kasma azalır.
 *  İnsanlar, hayvanlar, işaretler ve tıklanabilir arsalar birleştirilmez. */
function statikBirlestir(kok: THREE.Object3D) {
  kok.updateMatrixWorld(true);
  type Grup = { mat: THREE.Material; geo: THREE.BufferGeometry[]; kaynak: THREE.Mesh[]; golge: boolean };
  const gruplar = new Map<string, Grup>();
  const f32 = (a: THREE.BufferAttribute | THREE.InterleavedBufferAttribute) => {
    const n = new Float32Array(a.count * a.itemSize), fn = ["getX", "getY", "getZ", "getW"] as const;
    for (let i = 0; i < a.count; i++) for (let k = 0; k < a.itemSize; k++) n[i * a.itemSize + k] = a[fn[k]!](i);
    return new THREE.BufferAttribute(n, a.itemSize);
  };
  const gez = (o: THREE.Object3D) => {
    if (o.userData.dinamik) return;
    for (const c of o.children) gez(c);
    const m = o as THREE.Mesh;
    if (!m.isMesh || (m as THREE.SkinnedMesh).isSkinnedMesh || m.userData.tur || Array.isArray(m.material) || !m.geometry.getAttribute("position")) return;
    const mat = m.material as THREE.Material & { vertexColors?: boolean };
    const p = new THREE.Vector3().setFromMatrixPosition(m.matrixWorld);
    const anahtar = `${mat.uuid}|${Math.floor(p.x / 80)}|${Math.floor(p.z / 80)}|${m.castShadow ? 1 : 0}`;
    const g = m.geometry.clone();
    for (const ad of Object.keys(g.attributes)) if (ad !== "position" && ad !== "normal" && ad !== "uv" && !(ad === "color" && mat.vertexColors)) g.deleteAttribute(ad);
    g.morphAttributes = {};
    for (const ad of Object.keys(g.attributes)) g.setAttribute(ad, f32(g.getAttribute(ad)));        // önce ondalıklı sayıya çevir (sıkıştırılmış modellerde dönüşüm tam sayıya yuvarlanıp parçaları bozmasın)
    g.applyMatrix4(m.matrixWorld);
    if (!g.getAttribute("normal")) g.computeVertexNormals();
    if (!g.getAttribute("uv")) g.setAttribute("uv", new THREE.BufferAttribute(new Float32Array(g.getAttribute("position")!.count * 2), 2));
    if (!g.index) { const n = g.getAttribute("position")!.count, idx = new Uint32Array(n); for (let i = 0; i < n; i++) idx[i] = i; g.setIndex(new THREE.BufferAttribute(idx, 1)); }
    let gr = gruplar.get(anahtar); if (!gr) { gr = { mat, geo: [], kaynak: [], golge: m.castShadow }; gruplar.set(anahtar, gr); }
    gr.geo.push(g); gr.kaynak.push(m);
  };
  gez(kok);
  for (const gr of gruplar.values()) {
    if (gr.geo.length < 2) continue;
    const b = mergeGeometries(gr.geo, false);
    if (!b) continue;                                                                        // birleşmediyse parçalar olduğu gibi kalır
    for (const m of gr.kaynak) m.removeFromParent();
    const mesh = new THREE.Mesh(b, gr.mat); mesh.castShadow = gr.golge; mesh.receiveShadow = true; kok.add(mesh);
  }
  for (const gr of gruplar.values()) for (const g of gr.geo) g.dispose();
}

/** Köyün büyüme çarpanı: halk, çağ ve bina seviyeleri arttıkça zemin, sur, doğa halkası, evler ve arsalar genişler (küçük köy 1.0'dır, en çok 2.0). */
export function genislik(d: KoyDurum): number {
  const era = Number(d.cag.replace("cag", "")) || 1, bina = d.binalar.reduce((t, b) => t + b.seviye, 0);
  return Math.round((1.8 + Math.min(1, Math.max(0, d.halk - 6) * 0.03 + (era - 1) * 0.04 + bina * 0.008)) * 100) / 100;
}
const MESLEK_RENK: Record<string, number> = { avci: 0xb5542e, toplayici: 0x6fae4a, oduncu: 0x8a5a33, insaatci: 0xd6a23a, sifaci: 0x58b0a0, tasusta: 0x8a90a3, izci: 0x9a63c9 };

// ---------- model yükleme (Kenney, CC0): her dosya bir kez indirilir, sonra kopyalanır ----------
const yukleyici = new GLTFLoader();
const onbellek = new Map<string, Promise<THREE.Group>>();
export function modelYukle(yol: string): Promise<THREE.Group> {
  let p = onbellek.get(yol);
  if (!p) {
    p = yukleyici.loadAsync(`/modeller/${yol}.glb`).then((g) => {
      g.scene.traverse((o) => { if ((o as THREE.Mesh).isMesh) { o.castShadow = true; o.receiveShadow = true; } });
      return g.scene;
    });
    onbellek.set(yol, p);
  }
  return p;
}

function tohum(n: number) { return () => { n |= 0; n = (n + 0x6d2b79f5) | 0; let t = Math.imul(n ^ (n >>> 15), 1 | n); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; }; }

type Yer = { m: string; o?: () => THREE.Object3D; x?: number; y?: number; z?: number; r?: number; s?: number; boy?: number };   // boy: modelin yerdeki genişliği (model ölçüsü ne olursa olsun bu boyuta getirilir)
async function koy(ust: THREE.Object3D, y: Yer) {
  const m = y.o ? y.o() : y.m === "ev" ? ev() : (await modelYukle(y.m)).clone(true);
  m.position.set(y.x ?? 0, y.y ?? 0, y.z ?? 0);
  if (MOBIL && /^(cag\/ortak_|nature\/)/.test(y.m)) m.traverse((o) => { o.castShadow = false; });        // telefonda ağaç/kaya/otlar gölge düşürmez
  m.rotation.y = y.r ?? 0;
  m.scale.setScalar((y.s ?? 1) * (y.m === "ev" ? 0.55 : 1));
  if (y.boy) { const kt = new THREE.Box3().setFromObject(m), en = Math.max(kt.max.x - kt.min.x, kt.max.z - kt.min.z, 1e-6); m.scale.multiplyScalar(y.boy / en); const k2 = new THREE.Box3().setFromObject(m); m.position.y += -k2.min.y; }
  ust.add(m);
}
const S = (ad: string) => `survival/${ad}`, N = (ad: string) => `nature/${ad}`;

// ---------- çağ modelleri (cag_modelleri.zip): her çağın ana yapısı, evi ve surları; doğa için ortak modeller ----------
const C = (ad: string) => `cag/${ad}`;
const CAG_ANA = ["01_yontma_tas_magara", "02_cilali_tas_kulube", "03_tunc_kerpic_ev", "04_demir_uzun_ev", "05_antik_tapinak", "06_orta_cag_ev", "07_sanayi_fabrika", "08_gunumuz_bina"];
const CAG_EV = ["01_yontma_tas_av_kulubesi", "02_cilali_tas_kulube", "03_tunc_kerpic_ev", "04_demir_uzun_ev", "03_tunc_kerpic_ev", "06_orta_cag_ev", "06_orta_cag_ev", "08_gunumuz_bina"];
const CAG_SUR = ["01_yontma_tas", "02_cilali_tas", "03_tunc", "04_demir", "05_antik", "06_orta_cag", "07_sanayi", "08_gunumuz"];
const ANA_OLCEK = [3.5, 3.8, 4.3, 3.6, 4.2, 4.5, 3.5, 2.8];   // şefin ana yapısı
const EV_OLCEK = [2.5, 2.2, 2.5, 2.0, 2.5, 2.3, 2.3, 1.4];   // halkın evleri

/** Sur: çağa özel duvar, kapı ve kule parçaları daire şeklinde dizilir (kapı kameraya bakar); sur seviyesi büyüdükçe duvar yükselir ve kule sıklaşır. */
async function surDoldur(g: THREE.Group, era: number, seviye: number, f: number) {
  const ad = CAG_SUR[Math.min(8, Math.max(1, era)) - 1]!;
  const [duvar, kapi, kule] = (await Promise.all(["duvar", "kapi", "kule"].map((p) => modelYukle(`cag/surlar/sur_${ad}_${p}`)))) as [THREE.Group, THREE.Group, THREE.Group];
  const K = 1.6 * (seviye >= 3 ? 1.2 : seviye === 2 ? 1.1 : 1), DW = 4 * K, KW = 6 * K, R0 = 48 * f;
  const n = Math.max(12, Math.round((2 * Math.PI * R0 - KW) / DW));
  const dizi = [KW, ...Array<number>(n).fill(DW)];
  const aci = (w: number, R: number) => 2 * Math.asin(Math.min(1, w / 2 / R));
  let alt = DW * 0.76, ust = 2000;
  for (let i = 0; i < 60; i++) { const R = (alt + ust) / 2; if (dizi.reduce((t, w) => t + aci(w, R), 0) > Math.PI * 2) alt = R; else ust = R; }
  const R = alt, aralik = seviye >= 3 ? 3 : seviye === 2 ? 6 : 0;
  const koyM = (model: THREE.Object3D, teta: number, r: number, golge: boolean) => {
    const m = model.clone(true); m.scale.setScalar(K); m.position.set(r * Math.cos(teta), 0, r * Math.sin(teta)); m.rotation.y = Math.PI / 2 - teta;
    m.traverse((o) => { if ((o as THREE.Mesh).isMesh) { o.castShadow = golge; o.receiveShadow = true; } });
    g.add(m);
  };
  let teta = Math.PI / 2 - aci(dizi[0]!, R) / 2;
  dizi.forEach((w, i) => {
    const a = aci(w, R);
    koyM(i === 0 ? kapi : duvar, teta + a / 2, R * Math.cos(a / 2), i === 0);
    if (i > 0 && aralik > 0 && i % aralik === 0) koyM(kule, teta, R, true);
    teta += a;
  });
  if (seviye >= 2) for (const yon of [-1, 1]) koyM(kule, Math.PI / 2 - yon * (aci(KW, R) / 2 + aci(DW, R) * 0.5), R, true);   // kapının iki yanında kule
  g.rotation.y = Math.PI / 2 - Math.atan2(70, 64);                                 // kapı kameraya baksın
}

// ---------- kodla üretilmiş mağara: kaya yığını, koyu giriş, taş çerçeve, içeriden ateş ışığı ----------
function kayaMagara(buyuk: boolean, k: boolean): THREE.Object3D {
  const g = new THREE.Group(), rnd = tohum(buyuk ? 5 : 11 + Math.floor(Math.random() * 90));
  const kaya = new THREE.MeshStandardMaterial({ color: k ? 0x9a927f : 0x7d7260, roughness: 1 });
  const koyu = new THREE.MeshStandardMaterial({ color: k ? 0x867e6c : 0x6a6050, roughness: 1 });
  // yumuşak kaya tepe
  const yigin = new THREE.IcosahedronGeometry(1, 3), p = yigin.attributes.position!;
  for (let i = 0; i < p.count; i++) { const x = p.getX(i), y = p.getY(i), z = p.getZ(i), n = 1 + (Math.sin(x * 3.1 + z * 2.3) + Math.sin(y * 4.2 + x * 1.7)) * 0.045; p.setXYZ(i, x * n * 5.6, Math.max(y, -0.1) * n * 3.7, z * n * 4.6); }
  yigin.computeVertexNormals();
  const m = new THREE.Mesh(yigin, kaya); m.position.set(0, 0, -1.7); m.castShadow = true; m.receiveShadow = true; g.add(m);
  // kaya kümeleri: tepenin yanlarında ve arkasında
  for (const [x, z, r] of [[-4.6, -1.2, 1.5], [4.7, -0.8, 1.3], [-3.2, -5.4, 1.6], [3.4, -5.6, 1.4], [0, -6.4, 1.8]] as const) {
    const t = new THREE.Mesh(new THREE.DodecahedronGeometry(r, 1), koyu); t.position.set(x, r * 0.35, z); t.scale.set(1, 0.7, 1); t.rotation.y = rnd() * 6; t.castShadow = true; t.receiveShadow = true; g.add(t);
  }
  // giriş: karanlık oyuk ve çevresinde kemer biçiminde taşlar
  const oyuk = new THREE.Mesh(new THREE.SphereGeometry(1.7, 20, 14), new THREE.MeshBasicMaterial({ color: 0x0e0a07 })); oyuk.scale.set(1, 1.15, 0.7); oyuk.position.set(0, 0, 2.5); g.add(oyuk);
  const KEMER = 9;
  for (let i = 0; i < KEMER; i++) {
    const a = (i / (KEMER - 1)) * Math.PI, r = 0.62 + (i % 2) * 0.1;
    const t = new THREE.Mesh(new THREE.DodecahedronGeometry(r, 0), i % 2 ? koyu : kaya); t.position.set(Math.cos(a) * 2.15, Math.sin(a) * 2.35 + 0.25, 2.75); t.rotation.set(rnd() * 3, rnd() * 3, rnd() * 3); t.scale.set(1, 1, 0.9); t.castShadow = true; g.add(t);
  }
  const esik = new THREE.Mesh(new THREE.CylinderGeometry(1.5, 1.6, 0.08, 18), new THREE.MeshStandardMaterial({ color: 0x3a2e22, roughness: 1 })); esik.position.set(0, 0.04, 3.4); g.add(esik);
  if (buyuk) g.scale.setScalar(1.4);
  return g;
}

// ---------- çağlara göre şefin ana yapısı (3. çağdan itibaren mağaranın yerini alır) ----------
const kutuM = (w: number, h: number, d: number, renk: number, x: number, y: number, z: number, r = 0.9): THREE.Mesh => {
  const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), new THREE.MeshStandardMaterial({ color: renk, roughness: r })); m.position.set(x, y + h / 2, z); m.castShadow = true; m.receiveShadow = true; return m;
};
const silM = (r1: number, r2: number, h: number, renk: number, x: number, y: number, z: number, seg = 14): THREE.Mesh => {
  const m = new THREE.Mesh(new THREE.CylinderGeometry(r1, r2, h, seg), new THREE.MeshStandardMaterial({ color: renk, roughness: 0.9 })); m.position.set(x, y + h / 2, z); m.castShadow = true; m.receiveShadow = true; return m;
};
function ucgenCati(w: number, h: number, d: number, renk: number): THREE.Mesh {
  const sh = new THREE.Shape(); sh.moveTo(-w / 2, 0); sh.lineTo(w / 2, 0); sh.lineTo(0, h); sh.closePath();
  const m = new THREE.Mesh(new THREE.ExtrudeGeometry(sh, { depth: d, bevelEnabled: false }), new THREE.MeshStandardMaterial({ color: renk, roughness: 0.9 })); m.position.z = -d / 2; m.castShadow = true; return m;
}
function anaYapi(era: number): THREE.Object3D {
  const g = new THREE.Group(), kapi = (w: number, h: number, z: number) => g.add(kutuM(w, h, 0.3, 0x15100c, 0, 0, z));
  switch (era) {
    case 3: { // Tunç: kerpiç-taş salon, kırmızı kiremit çatı
      g.add(kutuM(11, 4, 7, 0xc9a577, 0, 0, -3)); const c = ucgenCati(12, 3, 8, 0xb5542e); c.position.set(0, 4, -3); g.add(c); kapi(2.2, 3, 0.65);
      for (const x of [-4.2, 4.2]) g.add(silM(0.4, 0.4, 4, 0xd9c9a8, x, 0, 0.9)); break;
    }
    case 4: { // Demir: surlu taş salon, köşe kuleleri
      g.add(kutuM(12, 4.6, 7.5, 0x8d8d8a, 0, 0, -3)); for (let i = -5; i <= 5; i += 2) g.add(kutuM(0.9, 0.7, 0.9, 0x7a7a78, i, 4.6, 0.5));
      for (const x of [-6.2, 6.2]) { g.add(silM(1.3, 1.5, 6.5, 0x7a7a78, x, 0, -0.5)); g.add(silM(0, 1.7, 1.6, 0x6a4a3a, x, 6.5, -0.5)); } kapi(2.4, 3.2, 0.8); break;
    }
    case 5: { // Antik: mermer tapınak, sütunlar, alınlık
      g.add(kutuM(13, 0.5, 9, 0xe8e2d4, 0, 0, -2.5)); g.add(kutuM(12, 0.4, 8, 0xf0eadc, 0, 0.5, -2.5)); g.add(kutuM(9, 5, 5, 0xf3eee2, 0, 0.9, -3.5));
      for (let i = 0; i < 6; i++) g.add(silM(0.45, 0.5, 5, 0xfaf6ea, -5 + i * 2, 0.9, 0.8)); g.add(kutuM(12, 0.6, 1.4, 0xe8e2d4, 0, 5.9, 0.8));
      const al = ucgenCati(12, 2.2, 1.4, 0xe0d8c6); al.position.set(0, 6.5, 0.8); g.add(al); break;
    }
    case 6: { // Orta Çağ: kale, yuvarlak kuleler, kapı
      g.add(kutuM(8, 8, 6, 0x9a9488, 0, 0, -3)); for (let i = -3.5; i <= 3.5; i += 1.4) g.add(kutuM(0.9, 0.9, 0.9, 0x8a8478, i, 8, -0.2));
      for (const [x, z] of [[-5.5, 1], [5.5, 1], [-5.5, -6], [5.5, -6]] as const) { g.add(silM(1.6, 1.8, 10, 0xa59f92, x, 0, z, 16)); g.add(silM(0, 2.1, 2.4, 0x8a2c25, x, 10, z, 16)); } kapi(2.4, 3.6, 0.1); break;
    }
    case 7: { // Sanayi: tuğla fabrika, testere çatı, bacalar
      g.add(kutuM(14, 5, 8, 0x8a4a3a, 0, 0, -3)); for (let i = -4; i <= 4; i += 4) { const c = ucgenCati(4, 1.6, 8, 0x4a4a52); c.position.set(i, 5, -3); g.add(c); }
      for (const x of [-5, 5]) g.add(silM(0.55, 0.8, 12, 0x7a3f32, x, 0, -5.2, 12)); kapi(3, 3.4, 0.95); break;
    }
    default: { // Günümüz: cam-beton gökdelen
      g.add(kutuM(7, 17, 7, 0xcfd6de, 0, 0, -3.5, 0.5));
      for (let i = 0; i < 8; i++) g.add(kutuM(7.1, 0.5, 7.1, 0x4a90b8, 0, 1.6 + i * 2, -3.5, 0.2));
      g.add(kutuM(11, 2.6, 8, 0xb9c1cc, 0, 0, -3, 0.5)); g.add(silM(0.08, 0.08, 4, 0xd04040, 0, 17, -3.5, 6)); break;
    }
  }
  return g;
}

// ---------- sur: köyü çevreleyen duvar; her çağın kendi tarzı var, 3 seviyede büyür; kapı kameraya bakar ----------
type SurStil = {
  ad: string; govde: number; ust: number; yuk: [number, number, number]; der: [number, number, number];
  kule: "yok" | "ahsap" | "kare" | "yuvarlak"; kuleDan: 1 | 2 | 3; kuleRenk: number; cati: number | null;
  sivri?: boolean; siper?: boolean; duzensiz?: boolean; korkuluk?: number; lamba?: boolean; kemer?: boolean; tel?: boolean;
};
const SUR_STILLERI: Record<number, SurStil> = {
  1: { ad: "taş set", govde: 0x8a8578, ust: 0x77726a, yuk: [0.9, 1.6, 2.4], der: [1.5, 1.5, 1.7], kule: "ahsap", kuleDan: 3, kuleRenk: 0x7a5530, cati: null, sivri: true, duzensiz: true },       // yontma taş: hafif taş yığma yükselti
  2: { ad: "kerpiç sur", govde: 0xc89c68, ust: 0xb0885a, yuk: [1.6, 2.6, 3.4], der: [0.5, 0.9, 1.1], kule: "ahsap", kuleDan: 2, kuleRenk: 0x7a5530, cati: 0xd9b24c, sivri: true },                    // cilalı taş: ahşap çit, kerpiç duvar
  3: { ad: "tuğla sur", govde: 0xd2a074, ust: 0xb5542e, yuk: [2.0, 3.0, 4.0], der: [0.8, 1.0, 1.2], kule: "kare", kuleDan: 2, kuleRenk: 0xc89c68, cati: 0xb5542e, siper: true },                  // tunç: kerpiç-tuğla, kare kuleler
  4: { ad: "taş sur", govde: 0x9a9488, ust: 0x7e786c, yuk: [2.0, 3.6, 5.0], der: [0.4, 1.0, 1.3], kule: "yuvarlak", kuleDan: 2, kuleRenk: 0xa59f92, cati: 0x55606e, siper: true },             // demir: taş duvar, yuvarlak kuleler
  5: { ad: "mermer sur", govde: 0xeae2d0, ust: 0xd9cfb8, yuk: [2.2, 3.6, 4.8], der: [0.6, 0.9, 1.1], kule: "kare", kuleDan: 2, kuleRenk: 0xf3eee2, cati: 0xc0562f, kemer: true },                // antik: mermer, kemerli kapı
  6: { ad: "kale surları", govde: 0x9a9488, ust: 0x8a8478, yuk: [3.0, 4.6, 6.4], der: [1.0, 1.3, 1.6], kule: "yuvarlak", kuleDan: 1, kuleRenk: 0xa59f92, cati: 0x8a2c25, siper: true },         // orta çağ: yüksek kale duvarı, kırmızı çatılı kuleler
  7: { ad: "tuğla duvar ve demir korkuluk", govde: 0x8a4a3a, ust: 0x6a3a2e, yuk: [1.6, 2.2, 2.8], der: [0.6, 0.8, 0.9], kule: "yok", kuleDan: 3, kuleRenk: 0x7a3f32, cati: null, korkuluk: 0x24242a, lamba: true },  // sanayi: tuğla taban, demir parmaklık, gaz lambaları
  8: { ad: "beton güvenlik duvarı", govde: 0xcfd6de, ust: 0x9aa3ad, yuk: [1.4, 2.4, 3.4], der: [0.5, 0.6, 0.7], kule: "kare", kuleDan: 3, kuleRenk: 0xb9c1cc, cati: 0x4a90b8, lamba: true, tel: true },        // günümüz: beton plakalar, gözetleme kuleleri, aydınlatma
};
function surKur(seviye: number, era: number, f = 1): THREE.Group {
  const g = new THREE.Group(), st = SUR_STILLERI[Math.min(8, Math.max(1, era))]!, rnd = tohum(31 + era);
  const R = 39.5 * f, N = Math.round(56 * f), kapiA = Math.atan2(70, 64), i0 = Math.min(3, Math.max(1, seviye)) - 1;
  const mat = (c: number, r = 1) => new THREE.MeshStandardMaterial({ color: c, roughness: r, flatShading: true });
  const govdeM = mat(st.govde), ustM = mat(st.ust), kuleM = mat(st.kuleRenk), catiM = st.cati ? mat(st.cati, 0.9) : null, koyuM = mat(st.korkuluk ?? 0x2a2a30, 0.5);
  const yuk = st.yuk[i0]!, der = st.der[i0]!, gen = ((2 * Math.PI * R) / N) * 1.05;
  const kutu = (w: number, h: number, d: number, m: THREE.Material, x: number, y: number, z: number, ry: number) => {
    const o = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), m); o.position.set(x, y + h / 2, z); o.rotation.y = ry; o.castShadow = true; o.receiveShadow = true; g.add(o); return o;
  };
  const kule = (a: number, boy: number, buyuk = 1) => {
    const x = Math.cos(a) * R, z = Math.sin(a) * R, r = 1.5 * buyuk;
    if (st.kule === "ahsap") {                                                          // gözetleme direkleri ve sahanlık
      for (const [dx, dz] of [[-0.7, -0.7], [0.7, -0.7], [-0.7, 0.7], [0.7, 0.7]] as const) { const d = new THREE.Mesh(new THREE.CylinderGeometry(0.12, 0.15, boy, 6), kuleM); d.position.set(x + dx, boy / 2, z + dz); d.castShadow = true; g.add(d); }
      kutu(2.1, 0.25, 2.1, kuleM, x, boy, z, 0);
      if (catiM) { const c = new THREE.Mesh(new THREE.ConeGeometry(1.7, 1.2, 4), catiM); c.position.set(x, boy + 1.1, z); c.rotation.y = Math.PI / 4; g.add(c); }
    } else if (st.kule === "kare") {
      kutu(2.6 * buyuk, boy, 2.6 * buyuk, kuleM, x, 0, z, -a - Math.PI / 2);
      if (catiM) { const c = new THREE.Mesh(new THREE.ConeGeometry(2.1 * buyuk, 1.6, 4), catiM); c.position.set(x, boy + 0.8, z); c.rotation.y = Math.PI / 4 - a; c.castShadow = true; g.add(c); }
    } else if (st.kule === "yuvarlak") {
      const c = new THREE.Mesh(new THREE.CylinderGeometry(r * 0.9, r, boy, 14), kuleM); c.position.set(x, boy / 2, z); c.castShadow = true; c.receiveShadow = true; g.add(c);
      if (catiM) { const t = new THREE.Mesh(new THREE.ConeGeometry(r * 1.2, r * 1.6, 14), catiM); t.position.set(x, boy + r * 0.8, z); t.castShadow = true; g.add(t); }
    }
  };
  for (let i = 0; i < N; i++) {
    const a = (i / N) * Math.PI * 2, x = Math.cos(a) * R, z = Math.sin(a) * R, ry = -a - Math.PI / 2;
    let fark = Math.abs(a - kapiA); fark = Math.min(fark, Math.PI * 2 - fark);
    if (fark < 0.11) continue;                                                          // kapı boşluğu
    const h = st.duzensiz ? yuk * (0.7 + rnd() * 0.6) : yuk;
    kutu(gen, h, der, i % 2 ? govdeM : ustM, x + (st.duzensiz ? (rnd() - 0.5) * 0.8 : 0), 0, z + (st.duzensiz ? (rnd() - 0.5) * 0.8 : 0), ry + (st.duzensiz ? (rnd() - 0.5) * 0.3 : 0));
    if (st.sivri) { const u = new THREE.Mesh(new THREE.ConeGeometry(0.28, 0.8, 6), mat(0x7a5530)); u.position.set(x, h + 0.4, z); u.castShadow = true; g.add(u); }
    else if (st.siper && i % 2 === 0) kutu(gen * 0.45, 0.8, der * 1.1, ustM, x, h, z, ry);
    if (st.korkuluk) {                                                                  // demir parmaklık: ince dikmeler
      const dm = new THREE.Mesh(new THREE.BoxGeometry(gen * 0.95, 1.0, 0.08), koyuM); dm.position.set(x, h + 0.5, z); dm.rotation.y = ry; g.add(dm);
    }
    if (st.tel && seviye >= 2) kutu(gen, 0.12, 0.35, koyuM, x, h + 0.2, z, ry);          // üst tel/şerit
    if (st.lamba && i % 7 === 3) { const d = new THREE.Mesh(new THREE.CylinderGeometry(0.07, 0.09, h + 1.6, 6), koyuM); d.position.set(x, (h + 1.6) / 2, z); g.add(d); const l = new THREE.Mesh(new THREE.SphereGeometry(0.22, 8, 6), new THREE.MeshBasicMaterial({ color: 0xfff0b0 })); l.position.set(x, h + 1.7, z); g.add(l); }
    if (st.kule !== "yok" && seviye >= st.kuleDan && i % 7 === 0) kule(a, yuk + (st.kule === "yuvarlak" ? 2.6 : 2.2));
  }
  if (seviye >= 2 && st.kule !== "yok") for (const d of [-0.13, 0.13]) kule(kapiA + d, yuk + 3.4, 1.25);   // kapı kuleleri
  if (st.kemer && seviye >= 2) {                                                        // antik kemerli kapı: kapı üstünde alınlık
    const x = Math.cos(kapiA) * R, z = Math.sin(kapiA) * R;
    kutu(10, 0.9, 1.2, ustM, x, yuk + 4.2, z, -kapiA - Math.PI / 2);
  }
  return g;
}

// ---------- mağara evleri: ilk çağın asıl barınağı; gelişim arttıkça donanır ----------
function magaraOnu(sev: number, k: boolean, sef = false): Yer[] {
  return [
    ...(sef ? [{ m: "", o: () => bayrak(0xc0362c, 6.4), x: -5.2, z: 3.4, s: 1.3 }, { m: "", o: () => bayrak(0xd9a82f, 6.4), x: 5.2, z: 3.4, s: 1.3 }, { m: S("chest"), x: -3, z: 4, s: 1.6 }, { m: S("barrel"), x: 3.4, z: 4.2, s: 1.6 }] : []),
    { m: S("campfire-pit"), x: 0, z: 2.2, s: 1.6 }, { m: S("tree-log-small"), x: 1.6, z: 3, r: 1, s: 1.4 },
    ...(sev >= 2 ? [{ m: S("fence-fortified"), x: -3.2, z: 3.4, r: 0.3, s: 1.7 }, { m: S("fence-fortified"), x: 3.2, z: 3.4, r: -0.3, s: 1.7 }, { m: S("bedroll"), x: -1.8, z: 3.4, r: 0.8, s: 1.4 }, { m: S("barrel"), x: 2.6, z: 1.4, s: 1.4 }] : []),
    ...(sev >= 3 ? [{ m: S("structure"), x: -2.2, z: 0.8, s: 1.5 }, { m: S("structure"), x: 2.2, z: 0.8, s: 1.5 }, { m: S("structure-roof"), x: 0, y: 2.9, z: 0.8, s: 2.6 }, { m: "", o: () => bayrak(k ? 0xc0362c : 0x8a5a33, 4.5), x: 4.4, z: 1.6, s: 1 }, { m: S("chest"), x: -2.8, z: 2.4, s: 1.4 }] : []),
    ...(k ? [{ m: "ev", x: -6.2, z: 2.4, r: 0.5, s: 3 }, { m: "ev", x: 6.2, z: 2.4, r: -0.5, s: 3 }] : []),
  ];
}

// ---------- kodla üretilen eşyalar: kerpiç ev, talim mankeni, bayrak ----------
/** Çağa göre ev görünümü: duvar, çatı rengi ve kat sayısı. */
const EV_CAG: Record<number, [number, number]> = { 2: [0xc89c68, 0xd9b24c], 3: [0xd2a074, 0xb5542e], 4: [0x9a9a98, 0x6a4a3a], 5: [0xeae2d0, 0xc0562f], 6: [0xb8a98c, 0x5a4a3a], 7: [0x8a4a3a, 0x3a3a40], 8: [0xd8dce2, 0x4a5568] };
let evCag = 2;
const ev = (): THREE.Object3D => {
  const [duvarR, catiR] = EV_CAG[evCag] ?? EV_CAG[2]!, kat = (evCag >= 5 ? 1 : 0) + (evCag >= 7 ? 1 : 0);
  const g = new THREE.Group(), duvarM = new THREE.MeshStandardMaterial({ color: duvarR, roughness: 1 }), catiM = new THREE.MeshStandardMaterial({ color: catiR, roughness: 1 });
  const duvar = new THREE.Mesh(new THREE.BoxGeometry(1.7, 1.05, 1.4), duvarM); duvar.position.y = 0.52;
  for (let i = 1; i <= kat; i++) { const ust = new THREE.Mesh(new THREE.BoxGeometry(1.7, 1.05, 1.4), duvarM); ust.position.y = 0.52 + 1.05 * i; g.add(ust); }
  const sh = new THREE.Shape(); sh.moveTo(-1.05, 0); sh.lineTo(1.05, 0); sh.lineTo(0, 0.85); sh.closePath();
  const cati = new THREE.Mesh(new THREE.ExtrudeGeometry(sh, { depth: 1.75, bevelEnabled: false }), catiM); cati.position.set(0, 1.0 + 1.05 * kat, -0.87);
  const kapi = new THREE.Mesh(new THREE.BoxGeometry(0.36, 0.7, 0.05), new THREE.MeshStandardMaterial({ color: 0x4a2a14, roughness: 1 })); kapi.position.set(0, 0.36, 0.71);
  const pencere = new THREE.Mesh(new THREE.BoxGeometry(0.3, 0.26, 0.05), new THREE.MeshStandardMaterial({ color: 0x2a3640, roughness: 0.6 })); pencere.position.set(0.55, 0.62, 0.71);
  const baca = new THREE.Mesh(new THREE.BoxGeometry(0.22, 0.5, 0.22), new THREE.MeshStandardMaterial({ color: 0x8a8f99, roughness: 1 })); baca.position.set(-0.55, 1.55 + 1.05 * kat, -0.2);
  g.add(duvar, cati, kapi, pencere, baca); g.traverse((o) => { if ((o as THREE.Mesh).isMesh) { o.castShadow = true; o.receiveShadow = true; } });
  return g;
};
const manken = (): THREE.Object3D => {
  const g = new THREE.Group(), a = new THREE.MeshStandardMaterial({ color: 0x6b4a2a, roughness: 1 }), c = new THREE.MeshStandardMaterial({ color: 0xc9b58a, roughness: 1 });
  const dikme = new THREE.Mesh(new THREE.CylinderGeometry(0.07, 0.09, 1.7, 8), a); dikme.position.y = 0.85;
  const kol = new THREE.Mesh(new THREE.CylinderGeometry(0.05, 0.05, 1.1, 8), a); kol.rotation.z = Math.PI / 2; kol.position.y = 1.25;
  const govde = new THREE.Mesh(new THREE.CapsuleGeometry(0.22, 0.5, 4, 10), c); govde.position.y = 1.1;
  const bas = new THREE.Mesh(new THREE.SphereGeometry(0.17, 12, 10), c); bas.position.y = 1.75;
  g.add(dikme, kol, govde, bas); g.traverse((o) => { if ((o as THREE.Mesh).isMesh) o.castShadow = true; });
  return g;
};
const bayrak = (renk: number, boy = 5): THREE.Object3D => {
  const g = new THREE.Group();
  const direk = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.08, boy, 8), new THREE.MeshStandardMaterial({ color: 0x5a3d26, roughness: 1 })); direk.position.y = boy / 2;
  const bez = new THREE.Mesh(new THREE.PlaneGeometry(1.8, 1.1), new THREE.MeshStandardMaterial({ color: renk, roughness: 0.9, side: THREE.DoubleSide })); bez.position.set(0.95, boy - 0.7, 0);
  g.add(direk, bez); g.traverse((o) => { if ((o as THREE.Mesh).isMesh) o.castShadow = true; });
  return g;
};

// ---------- bina kompozisyonları: seviye büyüdükçe daha çok parça, daha büyük yapı ----------
const TEMEL_RENK = [0, 0, 0x8a7d68, 0x9a8f7e, 0x8d8f94, 0x77797e, 0x6d6a66, 0x5d6168, 0x4c5560];
const FENER_RENK = [0, 0, 0xffb347, 0xffb347, 0xffc65a, 0xffd27a, 0xffe29a, 0xfff0c2, 0xcfeaff];

/** Çağa göre bina süsü: taş temel (2. çağdan), fener direkleri (4.), sütunlu giriş (6.), cam-çelik yan panel (8.). Seviye 2'den sonra görünür; her bina kendi türüne göre ölçeklenir. */
function cagSusu(tur: string, s: number, cag: string): Yer[] {
  const e = Number(cag.replace("cag", "")) || 1;
  if (e < 2 || tur === "gozcu_kulesi" && e < 3) return [];
  const boy = tur === "gozcu_kulesi" ? 3.6 : tur === "kisla" ? 9 : 6, out: Yer[] = [];
  out.push({ m: "", o: () => { const g = new THREE.Group(); g.add(kutuM(boy, 0.25, boy * 0.85, TEMEL_RENK[e] ?? 0x888888, 0, 0, 0, 1)); return g; }, x: 0, z: 0.6, s: 1 });
  if (e >= 4 && s >= 2) for (const sx of [-1, 1]) out.push({ m: "", o: () => { const g = new THREE.Group(); g.add(silM(0.08, 0.1, 2.4, 0x3b3a38, 0, 0, 0, 8)); const l = new THREE.Mesh(new THREE.SphereGeometry(0.22, 10, 8), new THREE.MeshStandardMaterial({ color: FENER_RENK[e] ?? 0xffe9b0, emissive: FENER_RENK[e] ?? 0xffe9b0, emissiveIntensity: 0.9 })); l.position.y = 2.55; g.add(l); return g; }, x: sx * (boy / 2 + 0.6), z: boy * 0.42 + 0.6, s: 1 });
  if (e >= 6 && s >= 2) for (const sx of [-1, 1]) out.push({ m: "", o: () => { const g = new THREE.Group(); g.add(silM(0.28, 0.32, 3.2, 0xd9d2c3, 0, 0.25, 0, 12)); return g; }, x: sx * 1.6, z: boy * 0.42 + 0.4, s: 1 });
  if (e >= 8 && s >= 3) out.push({ m: "", o: () => { const g = new THREE.Group(); const c = kutuM(boy * 0.7, 2.6, 0.12, 0x9fd3f0, 0, 0.3, 0, 0.1); (c.material as THREE.MeshStandardMaterial).transparent = true; (c.material as THREE.MeshStandardMaterial).opacity = 0.55; g.add(c); return g; }, x: 0, z: -boy * 0.45, s: 1 });
  return out;
}

/** Bina tipine göre çağa uygun hazır yapı (Quaternius RTS paketi, CC0): 1-3. çağ birinci devir, sonrası ikinci devir; seviye arttıkça yapı büyür. */
function rtsBina(tur: string, s: number, cag: string): Yer | null {
  const devir = (Number(cag.replace("cag", "")) || 1) >= 4 ? "SecondAge" : "FirstAge", L = Math.min(3, Math.max(1, s));
  const tablo: Record<string, [string, number]> = {
    kisla: [`Barracks_${devir}_Level${L}`, 5.4], av_kulubesi: [`Archery_${devir}_Level${L}`, 5], elcilik: [`Market_${devir}_Level${L}`, 5.6],
    ambar: [`Houses_${devir}_2_Level${L}`, 4.6], sifaci_cadiri: [`Houses_${devir}_3_Level${L}`, 4.4], tas_atolyesi: ["Mine", 4.8], odunluk: [`Houses_${devir}_1_Level${L}`, 4.4],
  };
  const t = tablo[tur]; return t ? { m: `rts/${t[0]}`, boy: t[1] * 1.12 + (L - 1) * 0.9 } : null;
}

const BAYRAK_RENK = [0xb04a2a, 0xb04a2a, 0xc0642a, 0xb87333, 0x8a8a92, 0x7a2f45, 0x8a2c25, 0xd89c3c, 0x3a6fe0];
const yildizDoku = (() => { let t: THREE.CanvasTexture | null = null; return () => t ??= (() => { const c = document.createElement("canvas"); c.width = c.height = 128; const x = c.getContext("2d")!; x.font = "104px 'Segoe UI Symbol','Noto Sans Symbols2',sans-serif"; x.textAlign = "center"; x.textBaseline = "middle"; x.fillStyle = "#ffcf40"; x.strokeStyle = "#7a4a10"; x.lineWidth = 6; x.strokeText("★", 64, 70); x.fillText("★", 64, 70); return new THREE.CanvasTexture(c); })(); })();

/** Seviye süsleri: seviye arttıkça bina güzelleşir. 1: yıldız · 2: meşaleler, bayrak, varil · 3: taş kenar, iki bayrak, altın tepelik, kapı önü çiçekleri. */
function seviyeSusu(tur: string, s: number, cag: string, boy: number): Yer[] {
  const L = Math.min(3, Math.max(1, s)), e = Number(cag.replace("cag", "")) || 1, out: Yer[] = [];
  const bayrak = (x: number, z: number) => out.push({ m: "", o: () => { const g = new THREE.Group(); g.add(silM(0.07, 0.09, 4.2, 0x5a4630, 0, 2.1, 0, 8)); const bez = new THREE.Mesh(new THREE.PlaneGeometry(1.6, 1.0), new THREE.MeshStandardMaterial({ color: BAYRAK_RENK[e] ?? 0xb04a2a, side: THREE.DoubleSide, roughness: 0.9 })); bez.position.set(0.85, 3.6, 0); bez.castShadow = true; g.add(bez); return g; }, x, z });
  const mesale = (x: number, z: number) => out.push({ m: "", o: () => { const g = new THREE.Group(); g.add(silM(0.06, 0.08, 1.8, 0x4a3a2a, 0, 0.9, 0, 8)); const alev = new THREE.Mesh(new THREE.SphereGeometry(0.28, 10, 8), new THREE.MeshBasicMaterial({ color: 0xffa040 })); alev.position.y = 2; g.add(alev); return g; }, x, z });
  if (L >= 2) { bayrak(-boy * 0.62, boy * 0.35); mesale(-boy * 0.34, boy * 0.62); mesale(boy * 0.34, boy * 0.62); out.push({ m: S("barrel"), x: boy * 0.62, z: boy * 0.4, s: 1.5 }, { m: S("box"), x: boy * 0.62, z: boy * 0.4 - 1.4, s: 1.4 }); }
  if (L >= 3) {
    bayrak(boy * 0.62, boy * 0.35);
    for (let i = 0; i < 12; i++) { const a = (i / 12) * Math.PI * 2; if (Math.sin(a) > 0.75) continue; out.push({ m: N(i % 2 ? "rock_smallA" : "rock_smallB"), x: Math.cos(a) * boy * 0.95, z: Math.sin(a) * boy * 0.95, r: i, s: 1.7 }); }
    out.push({ m: N("flower_yellowA"), x: -1.4, z: boy * 0.75, s: 2.6 }, { m: N("flower_redA"), x: 1.4, z: boy * 0.75, s: 2.6 }, { m: N("plant_bush"), x: 3, z: boy * 0.7, s: 2 });
    out.push({ m: "", o: () => { const m = new THREE.Mesh(new THREE.SphereGeometry(0.5, 14, 10), new THREE.MeshStandardMaterial({ color: 0xe8b84a, metalness: 0.85, roughness: 0.25, emissive: 0x4a3000 })); m.position.y = boy * 0.95 + 0.6; m.castShadow = true; return m; }, x: 0, z: 0 });
  }
  out.push({ m: "", o: () => { const g = new THREE.Group(); for (let i = 0; i < L; i++) { const sp = new THREE.Sprite(new THREE.SpriteMaterial({ map: yildizDoku(), depthTest: false, transparent: true })); sp.scale.set(1.9, 1.9, 1); sp.position.set((i - (L - 1) / 2) * 1.8, boy * 0.95 + 3.4, 0); sp.renderOrder = 8; g.add(sp); } return g; }, x: 0, z: 0 });
  return out;
}

function binaParcalari(tur: string, s: number, cag: string): Yer[] {
  const rts = rtsBina(tur, s, cag), boy = rts?.boy ?? 5;
  const ana = rts ? [...cagSusu(tur, s, cag), rts, ...binaIc(tur, 1, cag).slice(1, 3)] : [...cagSusu(tur, s, cag), ...binaIc(tur, s, cag)];
  return tur === "sur" ? ana : [...ana, ...seviyeSusu(tur, s, cag, boy)];
}

function binaIc(tur: string, s: number, cag: string): Yer[] {
  const k = cag !== "cag1";
  const kulube = k ? "ev" : S("tent-canvas");
  switch (tur) {
    case "ambar":
      return [
        { m: S("box-large"), x: 0, z: 0, s: 1.5 }, { m: S("barrel"), x: -2, z: 1, s: 1.4 }, { m: S("barrel"), x: 2.2, z: 0.6, s: 1.4 },
        ...(s >= 2 ? [{ m: S("chest"), x: 1.2, z: -2.2, r: 0.4, s: 1.4 }, { m: S("box"), x: -2.2, z: -1.6, s: 1.4 }, { m: S("barrel-open"), x: 3.2, z: -1.4, s: 1.4 }] : []),
        ...(s >= 3 ? [{ m: S("structure-floor"), x: 0, z: -0.2, s: 2.2 }, { m: S("structure-roof"), x: 0, y: 2.6, z: -0.2, s: 2.2 }] : []),
      ];
    case "av_kulubesi":
      return [
        { m: kulube, x: 0, z: 0, r: 0.5, s: 2 }, { m: S("bedroll"), x: -2.4, z: 1.4, r: 1.2, s: 1.4 }, { m: S("tool-axe"), x: 2.2, z: 1.2, s: 1.6 },
        ...(s >= 2 ? [{ m: S("campfire-fishing-stand"), x: 3.4, z: -1.6, s: 1.5 }, { m: S("fish-large"), x: 3.4, y: 1.2, z: -1.6, s: 1.2 }] : []),
        ...(s >= 3 ? [{ m: kulube, x: -3.6, z: -1.4, r: -0.4, s: 1.7 }, { m: S("fence"), x: 0, z: 3.4, s: 1.6 }, { m: S("fence"), x: 2.6, z: 3.4, s: 1.6 }] : []),
      ];
    case "odunluk":
      return [
        { m: S("resource-wood"), x: 0, z: 0, s: 2 }, { m: S("tree-log"), x: -2.4, z: 1.6, r: 0.8, s: 1.6 }, { m: S("tool-axe"), x: 2.4, z: 1.2, s: 1.6 },
        ...(s >= 2 ? [{ m: S("resource-planks"), x: 3, z: -1.4, s: 2 }, { m: N("log_stack"), x: -3, z: -1.8, s: 2 }] : []),
        ...(s >= 3 ? [{ m: S("structure-roof"), x: 0, y: 2.2, z: 0, s: 2.4 }, { m: N("log_stackLarge"), x: 3.6, z: 2, s: 2 }] : []),
      ];
    case "sifaci_cadiri":
      return [
        { m: N("tent_detailedOpen"), x: 0, z: 0, r: 0.2, s: 2.2 }, { m: S("bucket"), x: 2.4, z: 1.2, s: 1.6 }, { m: N("mushroom_redGroup"), x: -2.2, z: 1.8, s: 2 },
        ...(s >= 2 ? [{ m: N("tent_smallOpen"), x: 3.6, z: -1.6, r: -0.6, s: 1.8 }, { m: N("plant_bush"), x: -3, z: -1.4, s: 1.6 }] : []),
        ...(s >= 3 ? [{ m: N("flower_redA"), x: 1, z: 2.8, s: 2.4 }, { m: N("flower_yellowA"), x: -1.4, z: 3, s: 2.4 }, { m: S("signpost"), x: -3.8, z: 0.6, s: 1.8 }] : []),
      ];
    case "tas_atolyesi":
      return [
        { m: S("workbench"), x: 0, z: 0, r: 0.3, s: 2 }, { m: S("rock-b"), x: -2.6, z: 1.2, s: 1.8 }, { m: S("resource-stone"), x: 2.6, z: 1.2, s: 2 },
        ...(s >= 2 ? [{ m: S("workbench-anvil"), x: 3.4, z: -1.8, s: 2 }, { m: S("resource-stone-large"), x: -3, z: -1.8, s: 2 }] : []),
        ...(s >= 3 ? [{ m: S("workbench-grind"), x: -3.4, z: 3, s: 2 }, { m: S("structure-roof"), x: 0, y: 2.4, z: 0, s: 2.6 }, { m: S("tool-pickaxe"), x: 1.4, z: 2.6, s: 1.8 }] : []),
      ];
    case "gozcu_kulesi": {
      const kat = Array.from({ length: s }, (_, i) => ({ m: S("structure"), x: 0, y: i * 2.5, z: 0, s: 1.6 }));
      return [...kat, { m: S("structure-roof"), x: 0, y: s * 2.5, z: 0, s: 1.6 }, ...(s >= 3 ? [{ m: S("campfire-stand"), x: 0, y: s * 2.5 + 2, z: 0, s: 1.2 }] : []), { m: S("rock-a"), x: 2.4, z: 1.4, s: 2 }];
    }
    case "elcilik":
      return [
        { m: kulube, x: 0, z: 0, r: 0.2, s: 2.6 }, { m: "", o: () => bayrak(0x2f5f9a, 4.6), x: -3.6, z: 2, s: 1.1 }, { m: "", o: () => bayrak(0xd9a82f, 4.6), x: 3.6, z: 2, s: 1.1 },
        { m: S("workbench"), x: 0, z: 3.2, r: 0.1, s: 1.8 },
        ...(s >= 2 ? [{ m: S("chest"), x: -2.6, z: 3, s: 1.5 }, { m: S("fence-fortified"), x: -4.4, z: 4.6, r: 0.4, s: 1.8 }, { m: S("fence-fortified"), x: 4.4, z: 4.6, r: -0.4, s: 1.8 }, { m: S("bedroll"), x: 2.6, z: 3, r: 0.6, s: 1.4 }] : []),
        ...(s >= 3 ? [{ m: S("structure"), x: -2.6, z: -2.8, s: 1.7 }, { m: S("structure"), x: 2.6, z: -2.8, s: 1.7 }, { m: S("structure-roof"), x: 0, y: 3.2, z: -2.8, s: 2.7 }, { m: "", o: () => bayrak(0x2f5f9a, 6.4), x: 0, z: 5.6, s: 1.2 }] : []),
      ];
    case "kisla":
      return [
        { m: kulube, x: -3.4, z: -2.6, r: 0.4, s: 2.2 }, { m: kulube, x: 3.2, z: -3, r: -0.4, s: 2.2 }, { m: S("signpost"), x: 0, z: -0.5, s: 2 },
        { m: "", o: manken, x: -2, z: 4.2, s: 1.6 }, { m: "", o: () => bayrak(k ? 0xc0362c : 0x8a5a33), x: 5.6, z: 0.6, s: 1.2 },
        ...(s >= 2 ? [{ m: S("fence-fortified"), x: -4, z: 7.4, s: 2 }, { m: S("fence-fortified"), x: 0, z: 7.4, s: 2 }, { m: S("fence-fortified"), x: 4, z: 7.4, s: 2 }, { m: "", o: manken, x: 2, z: 4.2, s: 1.6 }, { m: S("barrel"), x: -6, z: -1, s: 1.6 }] : []),
        ...(s >= 3 ? [{ m: S("structure"), x: 0, z: -4.6, s: 2.4 }, { m: S("structure-roof"), x: 0, y: 2.9, z: -4.6, s: 2.4 }, { m: "", o: () => bayrak(0xc0362c, 7), x: -5.8, z: 0.6, s: 1.5 }, { m: "", o: manken, x: 0, z: 4.2, s: 1.6 }] : []),
      ];
    default: return [];
  }
}

function sprite(renk: string): THREE.Texture {
  const c = document.createElement("canvas"); c.width = c.height = 64;
  const g = c.getContext("2d")!, r = g.createRadialGradient(32, 32, 1, 32, 32, 30);
  r.addColorStop(0, renk); r.addColorStop(.45, renk.replace(/[\d.]+\)$/, ".5)")); r.addColorStop(1, "rgba(255,120,0,0)");
  g.fillStyle = r; g.fillRect(0, 0, 64, 64);
  return new THREE.CanvasTexture(c);
}

/** Seçili arsa: sarı düz halka yerine yere çakılmış kazıklar ve gergin ip (çağa göre ahşap, taş ya da metal), altında hafif ezilmiş toprak. */
function arsaCiti(m: { post: THREE.MeshStandardMaterial; ip: THREE.MeshStandardMaterial }): THREE.Group {
  const g = new THREE.Group(), R = 3.4;
  const iz = new THREE.Mesh(new THREE.CircleGeometry(R, 40), new THREE.MeshBasicMaterial({ color: 0x2a1c10, transparent: true, opacity: 0.22, depthWrite: false })); iz.rotation.x = -Math.PI / 2; iz.position.y = 0.05; g.add(iz);
  const ip = new THREE.Mesh(new THREE.TorusGeometry(R, 0.045, 6, 64), m.ip); ip.rotation.x = Math.PI / 2; ip.position.y = 0.72; ip.castShadow = true; g.add(ip);
  const alt = new THREE.Mesh(new THREE.TorusGeometry(R, 0.03, 6, 64), m.ip); alt.rotation.x = Math.PI / 2; alt.position.y = 0.38; g.add(alt);
  for (let i = 0; i < 14; i++) {
    const a = (i / 14) * Math.PI * 2, k = new THREE.Mesh(new THREE.CylinderGeometry(0.075, 0.11, 0.95 + (i % 3) * 0.06, 7), m.post);
    k.position.set(Math.cos(a) * R, 0.46, Math.sin(a) * R); k.rotation.z = (i % 2 ? 1 : -1) * 0.04; k.castShadow = true; g.add(k);
  }
  return g;
}
const ARSA_TEMA: Record<number, [number, number]> = { 1: [0x6b4a2a, 0xcdb98a], 2: [0x6b4a2a, 0xcdb98a], 3: [0x8c5a2e, 0xd8c08a], 4: [0x77736a, 0xb9ab8c], 5: [0x8a867c, 0xc9b080], 6: [0x5a4a3a, 0x9a9a9a], 7: [0x555a60, 0xd9a82f], 8: [0x4a5058, 0xe0e4ea] };

/** Zemin dokuları (Poly Haven, CC0): bir kez yüklenir, tekrar eden döşemeyle kullanılır. */
const dokuOnbellek = new Map<string, THREE.Texture>();
function dokuAl(ad: string, renk: boolean, tekrar: number): THREE.Texture {
  const anahtar = ad + (renk ? "_renk" : "_normal") + tekrar;
  let t = dokuOnbellek.get(anahtar);
  if (!t) {
    t = new THREE.TextureLoader().load("/dunya/" + ad + (renk ? "_renk" : "_normal") + ".jpg");
    t.wrapS = t.wrapT = THREE.RepeatWrapping; t.repeat.set(tekrar, tekrar); t.anisotropy = 4;
    if (renk) t.colorSpace = THREE.SRGBColorSpace;
    dokuOnbellek.set(anahtar, t);
  }
  return t;
}
/** Kenarı yumuşakça sönen daire: toprak meydan çime keskin çizgiyle değil, karışarak geçer. */
let daireDoku: THREE.CanvasTexture | null = null;
function yumusakDaire(): THREE.CanvasTexture {
  if (daireDoku) return daireDoku;
  const c = document.createElement("canvas"); c.width = c.height = 128; const x = c.getContext("2d")!;
  const gr = x.createRadialGradient(64, 64, 0, 64, 64, 64); gr.addColorStop(0, "#fff"); gr.addColorStop(0.68, "#fff"); gr.addColorStop(1, "#000");
  x.fillStyle = gr; x.fillRect(0, 0, 128, 128);
  return (daireDoku = new THREE.CanvasTexture(c));
}
function dokuUygula(m: THREE.MeshStandardMaterial, ad: string, tekrar: number, renkli: boolean) {
  if (renkli) m.map = dokuAl(ad, true, tekrar);
  m.normalMap = dokuAl(ad, false, tekrar); m.normalScale.set(0.8, 0.8);
}

/** Otlayan hayvanlar (Fox: CC0 model, CC-BY animasyon; Horse: three.js örneği): köyün dışındaki çayırda dolaşırlar. */
type Hayvan = { obj: THREE.Object3D; mixer: THREE.AnimationMixer; hedef: THREE.Vector2; hiz: number; bekle: number; yaricap: number };
const hayvanOnbellek = new Map<string, Promise<{ scene: THREE.Group; animations: THREE.AnimationClip[] }>>();
export function hayvanYukle(ad: string) {
  let p = hayvanOnbellek.get(ad);
  if (!p) { p = yukleyici.loadAsync(`/modeller/hayvan/${ad}.glb`); hayvanOnbellek.set(ad, p); }
  return p;
}

export class Koy3D {
  private hayvanlar: Hayvan[] = [];
  /** Saha görevi bağlantıları: zemin tıklaması, her kare çağrılan dinleyici, kameranın izlediği nokta. */
  zeminTikla: ((p: THREE.Vector3) => void) | null = null;
  sagTik: ((p: THREE.Vector3) => void) | null = null;                       // görevde sağ tık (av görevinde ok atar)
  kareDinleyici: ((dt: number, t: number) => void) | null = null;
  takip: THREE.Vector3 | null = null;
  get olcekF() { return this.f; }
  get sahneNesnesi() { return this.sahne; }
  /** Kameranın baktığı yönün yataydaki izdüşümü (ileri tuşu bu yöne yürütür). */
  kameraIleri(): THREE.Vector3 { const v = new THREE.Vector3(); this.kamera.getWorldDirection(v); v.y = 0; return v.lengthSq() ? v.normalize() : v.set(0, 0, -1); }
  /** Görev sırasında kamera yaklaşır, sürükleyerek gezme kapanır; bitince eski haline döner. */
  private kameraEski: { min: number; mesafe: THREE.Vector3; hedef: THREE.Vector3 } | null = null;
  kameraGorev(ac: boolean, nokta: THREE.Vector3 | null) {
    if (ac) {
      this.kameraEski = { min: this.kontrol.minDistance, mesafe: this.kamera.position.clone().sub(this.kontrol.target), hedef: this.kontrol.target.clone() };
      this.kontrol.enablePan = false; this.kontrol.minDistance = 26; this.halka.visible = false; this.hedefHalka.visible = false;   // görev sırasında arsa işaretleri gizlenir
      const yon = this.kameraEski.mesafe.clone().normalize(); if (nokta) this.kontrol.target.set(nokta.x, 0, nokta.z);
      this.kamera.position.copy(this.kontrol.target).addScaledVector(yon, 62);
    } else {
      this.takip = null; this.kontrol.enablePan = true; this.hedefHalka.visible = !!this.sonDurum?.yukseltHedefi && !!this.arsa[this.sonDurum.yukseltHedefi];
      if (this.kameraEski) { this.kontrol.minDistance = this.kameraEski.min; this.kontrol.target.copy(this.kameraEski.hedef); this.kamera.position.copy(this.kameraEski.hedef).add(this.kameraEski.mesafe); this.kontrol.update(); this.kameraEski = null; }   // görev bitince kamera köye döner (orman uzağında kalmaz)
    }
  }
  /** Oyuncunun kendi figürünü köy kalabalığından gizler ya da geri getirir; konumunu döndürür. */
  figurGizle(ad: string, gizle: boolean) { return this.halk.gizle(ad, gizle); }
  private async hayvanEkle(g: THREE.Group, ad: string, uzunluk: number, adet: number, rnd: () => number, f: number, klip: string, hizli: number) {
    const kaynak = await hayvanYukle(ad);
    for (let i = 0; i < adet; i++) {
      const obj = iskeletKopyala(kaynak.scene);
      obj.traverse((o) => { if ((o as THREE.Mesh).isMesh) { o.castShadow = true; o.frustumCulled = false; } });
      const kutu = (obj.updateMatrixWorld(true), new THREE.Box3().setFromObject(obj, true)), boy = Math.max(kutu.max.x - kutu.min.x, kutu.max.z - kutu.min.z, 0.001);
      const sar = new THREE.Group(); sar.userData.dinamik = true; obj.scale.setScalar(uzunluk / boy); sar.add(obj);
      const a = rnd() * Math.PI * 2, r = (58 + rnd() * 50) * f; sar.position.set(Math.cos(a) * r, 0, Math.sin(a) * r); g.add(sar);
      const mixer = new THREE.AnimationMixer(obj), klipler = kaynak.animations, c = klipler.find((k) => k.name === klip) ?? klipler[0];
      if (c) { const e = mixer.clipAction(c); e.timeScale = hizli; e.time = rnd() * c.duration; e.play(); }
      this.hayvanlar.push({ obj: sar, mixer, hedef: new THREE.Vector2(sar.position.x, sar.position.z), hiz: 1.4 + rnd(), bekle: rnd() * 4, yaricap: r });
    }
  }
  private hayvanGuncelle(dt: number) {
    for (const h of this.hayvanlar) {
      h.mixer.update(dt);
      const p = h.obj.position, dx = h.hedef.x - p.x, dz = h.hedef.y - p.z, d = Math.hypot(dx, dz);
      if (d < 0.6) {
        h.bekle -= dt;
        if (h.bekle <= 0) { const a = Math.atan2(p.z, p.x) + (Math.random() - 0.5) * 0.9, r = h.yaricap + (Math.random() - 0.5) * 14; h.hedef.set(Math.cos(a) * r, Math.sin(a) * r); h.bekle = 2 + Math.random() * 6; }
      } else {
        p.x += (dx / d) * h.hiz * dt; p.z += (dz / d) * h.hiz * dt;
        let fark = Math.atan2(dx, dz) - h.obj.rotation.y; fark = Math.atan2(Math.sin(fark), Math.cos(fark)); h.obj.rotation.y += fark * Math.min(1, dt * 4);
      }
    }
  }

  readonly kok = document.createElement("div");
  private sahne = new THREE.Scene();
  private kamera = new THREE.PerspectiveCamera(30, 1, 0.5, 400);
  private cizici = new THREE.WebGLRenderer({ antialias: !MOBIL && devicePixelRatio < 1.5, powerPreference: "high-performance" });
  private etiketler = new CSS2DRenderer();
  private kontrol: OrbitControls;
  private dunya = new THREE.Group();
  private hitler: THREE.Object3D[] = [];
  private halkaMat = { post: new THREE.MeshStandardMaterial({ color: 0x6b4a2a, roughness: 1 }), ip: new THREE.MeshStandardMaterial({ color: 0xcdb98a, roughness: 1 }) };
  private halka = arsaCiti(this.halkaMat);
  private hedefHalka = new THREE.Mesh(new THREE.RingGeometry(3.7, 4.1, 48), new THREE.MeshBasicMaterial({ color: 0x6ee7a0, transparent: true, opacity: 0.85, side: THREE.DoubleSide }));
  private ates = new THREE.PointLight(0xff8a3c, 160, 46, 2);
  private alevler: THREE.Sprite[] = [];
  private arsa: Record<string, [number, number]> = { ...ARSA };   // köy büyüdükçe genişler (halk bu nesneyi paylaşır)
  private halk = new Halk(this.arsa);
  private f = 1; private kameraF = 1;
  private hemi: THREE.HemisphereLight | null = null; private gunes: THREE.DirectionalLight | null = null;
  private gokGunduz = new THREE.Color(0x8cc8ee); private sonGun = -10; private geceK = 1;
  private kar = new THREE.Points(new THREE.BufferGeometry(), new THREE.PointsMaterial({ color: 0xffffff, size: 0.55, transparent: true, opacity: 0.85, depthWrite: false }));   // kış kar yağışı
  private sonT = 0; private kare = 0;
  private kalite = MOBIL ? 1 : 2; private kareSay = 0; private kareTop = 0;
  private frustum = new THREE.Frustum(); private pm = new THREE.Matrix4();
  /** Çerçeve süresi sürekli uzunsa kalite basamak basamak düşer: önce gölge ve parlama kapanır, sonra çözünürlük azalır. */
  private kaliteDusur() {
    if (this.kalite >= 2) { this.kalite = 1; this.efekt = null; this.cizici.shadowMap.enabled = false; if (this.gunes) this.gunes.castShadow = false; }
    else if (this.kalite === 1) { this.kalite = 0; this.cizici.shadowMap.enabled = false; if (this.gunes) this.gunes.castShadow = false; this.cizici.setPixelRatio(1); this.boyutla(); }
    else return;
    this.sahne.traverse((o) => { const m = (o as THREE.Mesh).material as THREE.Material | undefined; if (m && !Array.isArray(m)) m.needsUpdate = true; });
  }
  private efekt: EffectComposer | null = null;                                     // yalnız bilgisayarda: hafif parlama, vinyet, renk ayarı
  private imza = ""; private nesil = 0;
  private sonDurum: KoyDurum | null = null;
  private iskelet = new THREE.Group();
  private tikla: (tur: string) => void;
  private ray = new THREE.Raycaster(); private fare = new THREE.Vector2();
  private basma: { x: number; y: number } | null = null;
  private ilkYuk = true;
  hazir = false;

  constructor(tikla: (tur: string) => void) {
    this.tikla = tikla;
    this.kok.className = "koy3d";
    this.cizici.setPixelRatio(Math.min(devicePixelRatio, MOBIL ? 1.1 : 1.5));
    this.cizici.shadowMap.enabled = true; this.cizici.shadowMap.type = THREE.PCFSoftShadowMap;
    this.cizici.toneMapping = THREE.ACESFilmicToneMapping; this.cizici.toneMappingExposure = 1.05;
    // gerçekçi ışık: gökyüzü HDRI'sı ortam ışığı olur (Poly Haven, CC0)
    new RGBELoader().load("/dunya/gok.hdr", (hdr) => {
      const pm = new THREE.PMREMGenerator(this.cizici); this.sahne.environment = pm.fromEquirectangular(hdr).texture; hdr.dispose(); pm.dispose(); this.gunGuncelle();
    });
    if (!matchMedia("(pointer: coarse)").matches && innerWidth > 900) {
      const c = new EffectComposer(this.cizici); c.addPass(new RenderPass(this.sahne, this.kamera));
      c.addPass(new UnrealBloomPass(new THREE.Vector2(512, 512), 0.12, 0.5, 1.2));
      c.addPass(new ShaderPass({
        uniforms: { tDiffuse: { value: null } },
        vertexShader: "varying vec2 v;void main(){v=uv;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}",
        fragmentShader: "uniform sampler2D tDiffuse;varying vec2 v;void main(){vec4 c=texture2D(tDiffuse,v);float l=dot(c.rgb,vec3(.299,.587,.114));c.rgb=mix(vec3(l),c.rgb,.88);c.rgb=(c.rgb-.5)*1.08+.5;float d=distance(v,vec2(.5));c.rgb*=smoothstep(.95,.35,d)*.4+.6;gl_FragColor=c;}",
      }));
      c.addPass(new OutputPass()); this.efekt = c;
    }
    if (location.search.includes("perf")) (window as unknown as { __koy: Koy3D }).__koy = this;                 // yalnız ölçüm: adrese ?perf eklenince çizim istatistikleri okunur
    this.cizici.domElement.setAttribute("aria-label", "Köyün 3 boyutlu görünümü"); this.cizici.domElement.tabIndex = 0;
    this.etiketler.domElement.className = "etiket-katman";
    this.kok.append(this.cizici.domElement, this.etiketler.domElement);
    this.sahne.add(this.dunya, this.ates, this.halka, this.hedefHalka, this.halk.grup);
    { const n = 700, p = new Float32Array(n * 3); for (let i = 0; i < n; i++) { p[i * 3] = (Math.random() - 0.5) * 170; p[i * 3 + 1] = Math.random() * 60; p[i * 3 + 2] = (Math.random() - 0.5) * 170; }
      this.kar.geometry.setAttribute("position", new THREE.BufferAttribute(p, 3)); this.kar.visible = false; this.kar.frustumCulled = false; this.sahne.add(this.kar); }
    this.halka.scale.setScalar(1.4); this.hedefHalka.scale.setScalar(1.4); this.hedefHalka.rotation.x = -Math.PI / 2; this.hedefHalka.position.y = 0.08; this.hedefHalka.visible = false; this.halka.visible = false;
    this.kamera.position.set(82, 100, 90);
    this.kontrol = new OrbitControls(this.kamera, this.cizici.domElement);
    this.kontrol.target.set(3, 0, -4);
    this.kontrol.enableRotate = false; this.kontrol.screenSpacePanning = false; this.kontrol.enableDamping = true; this.kontrol.dampingFactor = 0.12;
    this.kontrol.minDistance = 46; this.kontrol.maxDistance = 210; this.kontrol.zoomSpeed = 0.9;
    this.kontrol.mouseButtons = { LEFT: THREE.MOUSE.PAN, MIDDLE: THREE.MOUSE.DOLLY, RIGHT: THREE.MOUSE.PAN };
    this.kontrol.touches = { ONE: THREE.TOUCH.PAN, TWO: THREE.TOUCH.DOLLY_PAN };
    this.kontrol.addEventListener("change", () => { if (this.takip) return; const t = this.kontrol.target, r = Math.hypot(t.x, t.z), sinir = 50 * this.f; if (r > sinir) { t.x *= sinir / r; t.z *= sinir / r; } });

    for (let i = 0; i < 4; i++) { const sp = new THREE.Sprite(new THREE.SpriteMaterial({ map: sprite(i % 2 ? "rgba(255,170,60,.55)" : "rgba(255,80,20,.5)"), blending: THREE.AdditiveBlending, depthWrite: false, transparent: true })); sp.position.set(0, 1.5 + i * 0.55, 0); this.alevler.push(sp); this.sahne.add(sp); }

    const dom = this.cizici.domElement;
    dom.addEventListener("pointerdown", (e) => { this.basma = { x: e.clientX, y: e.clientY }; });
    dom.addEventListener("pointerup", (e) => { const b = this.basma; this.basma = null; if (b && Math.hypot(e.clientX - b.x, e.clientY - b.y) < (e.pointerType === "touch" ? 16 : 6)) { if (this.zeminTikla) { const p = this.zeminNoktasi(e); if (p) this.zeminTikla(p); } else { const t = this.sec(e); if (t) this.tikla(t); } } });
    dom.addEventListener("contextmenu", (e) => { if (!this.zeminTikla) return; e.preventDefault(); const p = this.zeminNoktasi(e); if (p) this.sagTik?.(p); });
    dom.addEventListener("pointermove", (e) => { if (this.zeminTikla) { this.vurgula(null); dom.style.cursor = "crosshair"; return; }   // görev sırasında inşaat arsası işaretleri çıkmaz
      const t = this.basma ? null : this.sec(e); dom.style.cursor = t ? "pointer" : "grab"; this.vurgula(t); });
    dom.addEventListener("pointerleave", () => this.vurgula(null));
    new ResizeObserver(() => this.boyutla()).observe(this.kok);
    this.cizici.setAnimationLoop((t) => this.dongu(t / 1000));
  }

  private boyutla() {
    const w = this.kok.clientWidth, h = this.kok.clientHeight;
    if (!w || !h) return;
    this.cizici.setSize(w, h); this.etiketler.setSize(w, h); this.efekt?.setSize(w, h);
    this.kamera.aspect = w / h;
    // dar ekranlarda daha uzaktan bak ki köy sığsın
    this.kamera.fov = w / h < 0.9 ? 44 : 30;
    this.kamera.updateProjectionMatrix();
  }

  /** Dünya noktasını ekran konumuna çevirir (görev oku için). */
  ekranaCevir(p: THREE.Vector3): { x: number; y: number; icinde: boolean; w: number; h: number } {
    const v = p.clone().project(this.kamera), k = this.cizici.domElement.getBoundingClientRect(), arkada = v.z > 1;   // kameranın arkasındaki noktanın izdüşümü ters yansır
    const vx = arkada ? -v.x : v.x, vy = arkada ? -v.y : v.y;
    return { x: ((vx + 1) / 2) * k.width, y: ((1 - vy) / 2) * k.height, icinde: !arkada && Math.abs(v.x) < 0.9 && Math.abs(v.y) < 0.88, w: k.width, h: k.height };
  }
  private zeminNoktasi(e: MouseEvent): THREE.Vector3 | null {
    const r = this.cizici.domElement.getBoundingClientRect();
    this.fare.set(((e.clientX - r.left) / r.width) * 2 - 1, -((e.clientY - r.top) / r.height) * 2 + 1);
    this.ray.setFromCamera(this.fare, this.kamera);
    return this.ray.ray.intersectPlane(new THREE.Plane(new THREE.Vector3(0, 1, 0), 0), new THREE.Vector3());
  }

  private sec(e: PointerEvent): string | null {
    const r = this.cizici.domElement.getBoundingClientRect();
    this.fare.set(((e.clientX - r.left) / r.width) * 2 - 1, -((e.clientY - r.top) / r.height) * 2 + 1);
    this.ray.setFromCamera(this.fare, this.kamera);
    const v = this.ray.intersectObjects(this.hitler, false)[0];
    return v ? (v.object.userData.tur as string) : null;
  }

  private vurgula(tur: string | null) {
    this.halka.visible = !!tur;
    if (tur) { const [x, z] = this.arsa[tur]!; this.halka.position.set(x, 0, z); }
  }

  /** Gece ve gündüz gerçek saate göre: güneşin gücü ve rengi, gökyüzü ve sis, gün doğumu ve batımında turuncu ışık; geceleri kamp ateşi daha parlak. */
  private gunGuncelle() {
    if (!this.gunes || !this.hemi) return;
    const zaman = new Date(), sa = zaman.getHours() + zaman.getMinutes() / 60;
    const yumusat = (x: number) => { x = Math.min(1, Math.max(0, x)); return x * x * (3 - 2 * x); };
    const gun = yumusat((sa - 5.5) / 2.5) * (1 - yumusat((sa - 18) / 2.5));                         // 5.30'dan 8'e doğru gündüz, 18'den 20.30'a doğru gece
    const alaca = Math.min(1, Math.max(0, 1 - Math.abs(sa - 6.5) / 1.2) + Math.max(0, 1 - Math.abs(sa - 19) / 1.2));
    this.gunes.intensity = 0.2 + 2.4 * gun;
    this.gunes.color.set(0x9db4e8).lerp(new THREE.Color(0xfff0cc), gun).lerp(new THREE.Color(0xffa060), alaca * 0.6);
    this.hemi.intensity = 0.45 + 0.75 * gun;
    const gok = new THREE.Color(0x070b20).lerp(this.gokGunduz, gun).lerp(new THREE.Color(0xe89a68), alaca * 0.35);
    if (this.sahne.background instanceof THREE.Color) this.sahne.background.copy(gok);
    if (this.sahne.fog) this.sahne.fog.color.copy(gok);
    this.geceK = 1 + (1 - gun) * 0.9;
    this.sahne.environmentIntensity = 0.1 + 0.5 * gun;
  }

  private dongu(t: number) {
    if (document.hidden || !this.kok.clientWidth) return;
    const dt = Math.min(0.1, t - this.sonT || 0.016); this.sonT = t;
    this.kontrol.update();
    if (this.takip) { const d = new THREE.Vector3(this.takip.x - this.kontrol.target.x, 0, this.takip.z - this.kontrol.target.z).multiplyScalar(Math.min(1, dt * 4)); this.kontrol.target.add(d); this.kamera.position.add(d); }
    this.kareDinleyici?.(dt, t);
    this.kamera.updateMatrixWorld(); this.kamera.matrixWorldInverse.copy(this.kamera.matrixWorld).invert();
    this.pm.multiplyMatrices(this.kamera.projectionMatrix, this.kamera.matrixWorldInverse); this.frustum.setFromProjectionMatrix(this.pm);
    this.halk.yakinMesafe = MOBIL ? 90 : 150; this.halk.adim(dt, t, this.frustum, this.kamera.position); this.hayvanGuncelle(dt);
    if (this.hazir && this.kalite > 0 && !this.zeminTikla) { this.kareSay++; this.kareTop += dt; if (this.kareSay >= 150) { if (this.kareTop / this.kareSay > 0.05) this.kaliteDusur(); this.kareSay = 0; this.kareTop = 0; } }
    if (this.kar.visible) {                                                           // kar taneleri yavaşça düşer
      const a = this.kar.geometry.getAttribute("position") as THREE.BufferAttribute;
      for (let i = 0; i < a.count; i++) { let y = a.getY(i) - dt * (4 + (i % 5)); if (y < 0) y += 60; a.setY(i, y); a.setX(i, a.getX(i) + Math.sin(t + i) * dt * 0.8); }
      a.needsUpdate = true;
    }
    const titrek = 1 + Math.sin(t * 17) * 0.08 + Math.sin(t * 9.3) * 0.06;
    if (t - this.sonGun > 2) { this.sonGun = t; this.gunGuncelle(); }
    this.ates.intensity = (this.sonDurum?.cag !== "cag1" ? 60 : 160) * titrek * this.geceK;
    this.alevler.forEach((s, i) => { const w = 1.9 - i * 0.4 + Math.sin(t * (7 + i * 2)) * 0.22; s.scale.set(w, w * 1.35, 1); s.position.x = Math.sin(t * (3 + i)) * 0.12; });
    if (this.efekt) this.efekt.render(dt); else this.cizici.render(this.sahne, this.kamera);
    if ((this.kare++ & 1) === 0) this.etiketler.render(this.sahne, this.kamera);   // etiketler (DOM) iki karede bir
  }

  /** Köy durumu değişince sahne yeniden kurulur; hazır olana kadar eski sahne görünür kalır. */
  async guncelle(d: KoyDurum) {
    this.sonDurum = d;
    this.boyutla();
    await gercekInsanHazirla().catch((e) => console.warn("Gerçek insan modeli yüklenemedi, kodla üretilen kullanılacak", e));
    this.halk.esitle(d.uyeler, d.calisanlar, d.cag);
    const f = genislik(d);
    const imza = JSON.stringify([d.cag, d.barinak, d.binalar.map((b) => b.seviye), d.calisanlar.map((c) => c.ad + c.gorev), d.yukseltHedefi, f, d.mevsim ?? "yaz", (d.olaylar ?? []).join()]);
    if (imza === this.imza) return;
    this.imza = imza;
    this.f = f; this.halk.olcek = f;
    for (const [tur, [x, z]] of Object.entries(ARSA)) this.arsa[tur] = [x * f, z * f];            // binaların arsaları köyle birlikte genişler
    const benim = ++this.nesil;
    const yeni = new THREE.Group();
    const etiketler: CSS2DObject[] = [], hitler: THREE.Object3D[] = [];
    this.kur(yeni, d, etiketler, hitler);
    try { await Promise.all(this.bekleyenler.splice(0)); } catch (e) { console.error("Model yüklenemedi", e); }
    if (benim !== this.nesil) return;                    // daha yeni bir istek geldi
    try { if (!location.search.includes("birlesme=0")) statikBirlestir(yeni); } catch (e) { console.warn("Birleştirme atlandı", e); }
    this.sahne.remove(this.dunya);
    this.dunya.traverse((o) => { if (o instanceof CSS2DObject) o.element.remove(); });
    this.dunya = yeni; this.sahne.add(yeni); this.hitler = hitler;
    this.kar.visible = d.mevsim === "kis" || (d.olaylar ?? []).includes("sertkis");     // kışın ve sert kış olayında kar yağar
    this.hedefHalka.visible = !!d.yukseltHedefi && !!this.arsa[d.yukseltHedefi];
    if (d.yukseltHedefi && this.arsa[d.yukseltHedefi]) { const [x, z] = this.arsa[d.yukseltHedefi]!; this.hedefHalka.position.set(x, 0.08, z); }
    if (Math.abs(f - this.kameraF) > 0.001) {                                                       // köy büyüdü: kamera ve görüş mesafesi de açılır
      const oran = f / this.kameraF; this.kameraF = f;
      this.kamera.position.sub(this.kontrol.target).multiplyScalar(oran).add(this.kontrol.target);
      this.kontrol.maxDistance = 210 * f; this.kamera.far = 400 * f; this.kamera.updateProjectionMatrix();
    }
    this.hazir = true;
  }

  /** Henüz kurulmamış arsa: yerde soluk bir halka ve dört kazık. Üzerinde yazı yoktur. */
  private bosArsa(): THREE.Object3D {
    const g = new THREE.Group();
    const halka = new THREE.Mesh(new THREE.RingGeometry(3.1, 3.35, 40), new THREE.MeshBasicMaterial({ color: 0xffd27a, transparent: true, opacity: 0.4, side: THREE.DoubleSide, depthWrite: false }));
    halka.rotation.x = -Math.PI / 2; halka.position.y = 0.06; g.add(halka);
    const kazik = new THREE.MeshStandardMaterial({ color: 0x6b4a2a, roughness: 1 });
    for (let i = 0; i < 4; i++) { const a = (i / 4) * Math.PI * 2 + Math.PI / 4; const k = new THREE.Mesh(new THREE.CylinderGeometry(0.1, 0.13, 0.9, 7), kazik); k.position.set(Math.cos(a) * 3.2, 0.45, Math.sin(a) * 3.2); k.castShadow = true; g.add(k); }
    return g;
  }

  private bekleyenler: Promise<void>[] = [];
  private ekle(ust: THREE.Object3D, y: Yer) { this.bekleyenler.push(koy(ust, y)); }

  private kur(g: THREE.Group, d: KoyDurum, etiketler: CSS2DObject[], hitler: THREE.Object3D[]) {
    const era = Number(d.cag.replace("cag", "")) || 1, k = era >= 2, rnd = tohum(7), f = this.f;
    this.hayvanlar = [];
    { const [p, i] = ARSA_TEMA[era] ?? ARSA_TEMA[1]!; this.halkaMat.post.color.set(p); this.halkaMat.ip.color.set(i); }
    evCag = era;
    const GOKYUZU = [0x141a3c, 0x8cc8ee, 0xf0c890, 0xa9bcd0, 0x9fd4f0, 0xb4c6d6, 0xa8a49a, 0x8fd0f5], ZEMIN = [0x6a7448, 0x6c9a40, 0x8a9a45, 0x667a48, 0x6fa046, 0x5f8a42, 0x5a6a50, 0x5aa04a];
    const gok0 = era === 1 ? 0x86b6de : GOKYUZU[era - 1] ?? GOKYUZU[1]!, yer0 = ZEMIN[era - 1] ?? ZEMIN[1]!;   // ilk çağ da gündüz gökyüzüyle kurulur; gece/gündüz gerçek saatle ayarlanır
    // mevsim: zemin ve gökyüzü rengi kayar (ilkbahar taze yeşil, sonbahar kahverengi, kış karlı)
    const MEV: Record<string, [number, number, number, number]> = { ilkbahar: [0x86c45f, 0.35, 0xb8dcf0, 0.2], yaz: [0, 0, 0, 0], sonbahar: [0xb07a30, 0.5, 0xe2b888, 0.28], kis: [0xf1f5f9, 0.88, 0xcdd8e2, 0.55] };
    const olay = d.olaylar ?? [];
    const mv = MEV[olay.includes("sertkis") ? "kis" : d.mevsim ?? "yaz"] ?? MEV.yaz!;     // sert kış olayında mevsim ne olursa olsun kış görünümü
    const karis = (taban: number, hedef: number, oran: number) => new THREE.Color(taban).lerp(new THREE.Color(hedef), oran).getHex();
    const gok = karis(gok0, mv[2], mv[3]), yer1 = karis(yer0, mv[0], mv[1]), yer = olay.includes("kuraklik") ? karis(yer1, 0xc9b25a, 0.6) : yer1;   // kuraklıkta zemin sararır
    // ışık ve gökyüzü
    this.sahne.background = new THREE.Color(gok);
    this.sahne.fog = new THREE.Fog(gok, 150 * f, 330 * f);
    for (const o of [...this.iskelet.children]) this.iskelet.remove(o);
    this.sahne.remove(this.iskelet);
    this.iskelet = new THREE.Group();
    const hemi = new THREE.HemisphereLight(0xdff0ff, 0x7a8f4a, 1.2); this.iskelet.add(hemi);
    const gunes = new THREE.DirectionalLight(0xfff0cc, 2.6);
    gunes.position.set(26, 40, 18); gunes.castShadow = true;
    this.hemi = hemi; this.gunes = gunes; this.gokGunduz = new THREE.Color(gok); this.sonGun = -10;
    gunes.shadow.mapSize.set(f > 1.3 ? 2048 : 1024, f > 1.3 ? 2048 : 1024); const sc = gunes.shadow.camera; sc.left = -64 * f; sc.right = 64 * f; sc.top = 64 * f; sc.bottom = -64 * f; sc.near = 5; sc.far = 150; gunes.shadow.bias = -0.0004;
    this.iskelet.add(gunes);
    this.sahne.add(this.iskelet);
    this.ates.color.set(k ? 0xffa850 : 0xff8a3c); this.ates.position.set(0, 2, 9.5);
    this.gunGuncelle();

    // zemin
    const kisZemin = mv[1] > 0.7;                                                   // karlı zeminde çim dokusu görünmez, yalnız kabartma kalır
    const zeminMat = new THREE.MeshStandardMaterial({ color: new THREE.Color(yer).lerp(new THREE.Color(0xffffff), kisZemin ? 0 : 0.5), roughness: 1 });
    dokuUygula(zeminMat, "cim", 260 * f / 14, !kisZemin);
    const zemin = new THREE.Mesh(new THREE.CircleGeometry(300 * f, 96), zeminMat);   // zemin sisle birlikte ufka kadar uzanır; keskin kenar görünmez
    zemin.rotation.x = -Math.PI / 2; zemin.receiveShadow = true; g.add(zemin);
    const meydanMat = new THREE.MeshStandardMaterial({ color: new THREE.Color(k ? 0x9a9684 : 0x8c8878).lerp(new THREE.Color(0xffffff), 0.3), roughness: 1, transparent: true, opacity: 0.62, alphaMap: yumusakDaire(), depthWrite: false });   // kenarı çimle karışan, ezilmiş toprak
    dokuUygula(meydanMat, "toprak", 80 * f / 12, true);
    const meydan = new THREE.Mesh(new THREE.CircleGeometry(49 * f, 72), meydanMat);
    meydan.rotation.x = -Math.PI / 2; meydan.position.y = 0.25; meydan.receiveShadow = true; g.add(meydan);   // zemine yapışık katmanlar yeterince yukarıda: telefonda derinlik hassasiyeti düşük, z-çakışması (titreyen çizgiler) olmasın
    const ic = new THREE.Mesh(new THREE.CircleGeometry(8, 48), new THREE.MeshStandardMaterial({ color: k ? 0xa38c5e : 0x75604a, roughness: 1 }));
    ic.rotation.x = -Math.PI / 2; ic.position.y = 0.4; ic.receiveShadow = true; g.add(ic);

    // doğa: ağaçlar, kayalar, çalılar (köyün dışı)
    const agac = [C("ortak_mese"), C("ortak_cam"), C("ortak_cam")];
    for (let i = 0; i < Math.round(170 * f * YOG); i++) { const a = rnd() * Math.PI * 2, r = (53 + rnd() * 70) * f; this.ekle(g, { m: agac[Math.floor(rnd() * agac.length)]!, x: Math.cos(a) * r, z: Math.sin(a) * r, r: rnd() * 6, s: 0.9 + rnd() * 0.9 }); }
    for (let i = 0; i < Math.round(50 * f * YOG); i++) { const a = rnd() * Math.PI * 2, r = (46 + rnd() * 60) * f; this.ekle(g, { m: C("ortak_kaya"), x: Math.cos(a) * r, z: Math.sin(a) * r, r: rnd() * 6, s: 0.5 + rnd() * 0.8 }); }
    for (let i = 0; i < Math.round(130 * f * YOG); i++) { const a = rnd() * Math.PI * 2, r = (40 + rnd() * 70) * f, cali = rnd() < 0.4; this.ekle(g, { m: C(cali ? "ortak_cali" : "ortak_cimen"), x: Math.cos(a) * r, z: Math.sin(a) * r, r: rnd() * 6, s: cali ? 0.8 + rnd() * 0.6 : 1.8 + rnd() }); }

    // çiçekler ve yabani otlar: köyün içi ve dışı daha canlı
    for (let i = 0; i < Math.round(60 * f * YOG); i++) { const a = rnd() * Math.PI * 2, r = (50 + rnd() * 80) * f; this.ekle(g, { m: N(rnd() < 0.5 ? "flower_yellowA" : "flower_redA"), x: Math.cos(a) * r, z: Math.sin(a) * r, r: rnd() * 6, s: 2 + rnd() }); }
    this.bekleyenler.push(this.hayvanEkle(g, "tilki", 1.7, 3, rnd, f, "Survey", 0.6).catch(() => {}));
    this.bekleyenler.push(this.hayvanEkle(g, "at", 3.2, 2, rnd, f, "", 0.25).catch(() => {}));

    // köyün sınırı: ilk çağda taş çember, Cilalı Taş'ta ahşap çit; sur kurulunca yerini sur alır
    const sur = d.binalar.find((b) => b.tur === "sur")?.seviye ?? 0;
    if (sur > 0) { const surG = new THREE.Group(); g.add(surG); this.bekleyenler.push(surDoldur(surG, era, sur, f)); }
    const cit = Math.round((k ? 52 : 64) * f);
    for (let i = 0; i < (sur > 0 ? 0 : cit); i++) {
      const a = (i / cit) * Math.PI * 2, x = Math.cos(a) * 47.5 * f, z = Math.sin(a) * 47.5 * f;
      if (a > Math.PI * 1.18 && a < Math.PI * 1.82) continue;          // mağaraların önü açık
      this.ekle(g, k ? { m: S("fence"), x, z, r: -a + Math.PI / 2, s: 1.7 } : { m: C("ortak_kaya"), x, z, r: i, s: 0.35 + (i % 4) * 0.08 });
    }
    // ilk çağda mağara, Cilalı Taş'ta tarlalar
    if (k) for (let i = 0; i < 3; i++) for (let j = 0; j < 4; j++) this.ekle(g, { m: j % 2 ? N("crops_wheatStageB") : N("crops_wheatStageA"), x: -27 * f + i * 3.6, z: 6 * f + j * 2.6, s: 2.6 });
    if (k) for (let i = 0; i < 3; i++) for (let j = 0; j < 4; j++) this.ekle(g, { m: N("crops_dirtRow"), x: -27 * f + i * 3.6, z: 6 * f + j * 2.6, s: 2.6 });

    // meydan: kamp ateşi, oturaklar, kulübeler/evler (barınak sayısı kadar)
    this.ekle(g, { m: C("ortak_ates"), x: 0, z: 9.5, s: 1.9 });
    this.ekle(g, { m: S("tree-log-small"), x: 2.8, z: 11.1, r: 1.2, s: 1.8 }); this.ekle(g, { m: S("tree-log-small"), x: -2.6, z: 11.7, r: -0.6, s: 1.8 }); this.ekle(g, { m: S("tree-log-small"), x: -2.9, z: 7.5, r: 0.3, s: 1.8 });
    // mağara evleri: halk büyüdükçe mağara sayısı artar, gelişim arttıkça mağaralar donanır; Cilalı Taş'ta yanlarına evler eklenir
    // ortada şefin mağarası (büyük, bayraklı); iki yanında halkın mağaraları
    const halkMagarasi = 0, mSev = k || d.gelisim >= 200 ? 3 : d.gelisim >= 100 ? 2 : 1;
    const magaralar: { fi: number; sef: boolean }[] = [{ fi: Math.PI * 1.5, sef: true }];
    for (let j = 0; j < halkMagarasi; j++) magaralar.push({ fi: Math.PI * 1.5 + (j % 2 ? 1 : -1) * Math.PI * 0.19 * (Math.floor(j / 2) + 1), sef: false });
    for (const mg of magaralar) {
      const R = 42 * f, x = mg.sef ? 0 : Math.cos(mg.fi) * R, z = mg.sef ? -1 : Math.sin(mg.fi) * R, yon = mg.sef ? 0 : Math.atan2(-x, -z);
      this.ekle(g, { m: C(CAG_ANA[era - 1]!), x, z, r: yon, s: ANA_OLCEK[era - 1]! * (mg.sef ? 1 : 0.7) });
      const on = new THREE.Group(), oturma = mg.sef ? 8.5 : 9.5; on.position.set(mg.sef ? 0 : x * (1 - oturma / R), 0, mg.sef ? z + oturma : z * (1 - oturma / R)); on.rotation.y = yon; g.add(on);
      for (const y of magaraOnu(mSev, k, mg.sef)) this.ekle(on, y);
    }
    const n = Math.min(Math.round(14 * f), Math.max(1, d.barinak));   // her barınak bir ev: köy büyüdükçe meydan evlerle dolar
    // ilk çağda halk küçük mağaralarda ve av kulübelerinde yaşar; sonraki çağlarda çağın evi
    const evler = era === 1 ? [{ m: C(CAG_ANA[0]!), s: 1.0 }, { m: C(CAG_EV[0]!), s: EV_OLCEK[0]! }] : [{ m: C(CAG_EV[era - 1]!), s: EV_OLCEK[era - 1]! }];
    for (let i = 0; i < n; i++) {
      const a = (i / Math.max(n, 7)) * Math.PI * 2 + 0.4, r = (41 + (i % 2) * 2) * f;
      const ev = evler[i % evler.length]!; this.ekle(g, { m: ev.m, x: Math.cos(a) * r, z: Math.sin(a) * r, r: -a - Math.PI / 2, s: ev.s });
    }

    // binalar ve arsalar
    for (const b of d.binalar) {
      if (!this.arsa[b.tur]) continue;                                             // sur gibi arsası olmayan yapılar ayrıca çizilir
      const [x, z] = this.arsa[b.tur]!;
      const grup = new THREE.Group(); grup.position.set(x, 0, z); grup.rotation.y = Math.atan2(-x, -z) + Math.PI; grup.scale.setScalar(2.4); g.add(grup);
      if (b.seviye > 0) for (const p of binaParcalari(b.tur, b.seviye, d.cag)) this.ekle(grup, p);
      // kurulmamış arsada hiçbir şey çizilmez; üzerine gelince halka görünür, kazanan bina kurulunca yapı belirir
      const hit = new THREE.Mesh(new THREE.CylinderGeometry(7, 7, 11, 16), new THREE.MeshBasicMaterial({ transparent: true, opacity: 0, depthWrite: false }));
      hit.position.set(x, 3, z); hit.userData.tur = b.tur; g.add(hit); hitler.push(hit);
    }

  }
}
