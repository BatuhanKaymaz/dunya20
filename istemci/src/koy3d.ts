import * as THREE from "three";
import { GLTFLoader } from "three/addons/loaders/GLTFLoader.js";
import { OrbitControls } from "three/addons/controls/OrbitControls.js";
import { CSS2DObject, CSS2DRenderer } from "three/addons/renderers/CSS2DRenderer.js";

export type BinaD = { tur: string; ad: string; seviye: number; maks: number };
export type Isci = { ad: string; gorev: string; meslek: string };
export type KoyDurum = { cag: string; barinak: number; halk: number; binalar: BinaD[]; calisanlar: Isci[]; yukseltHedefi: string | null; moral: number };

/** Her binanın kendi arsası (x, z). Köyün merkezinde kamp ateşi vardır. */
const ARSA: Record<string, [number, number]> = {
  ambar: [0, -12.5], av_kulubesi: [-11.5, -5], odunluk: [11.5, -5], sifaci_cadiri: [-10, 7.5], tas_atolyesi: [10.5, 8], gozcu_kulesi: [2.5, 14],
};
const MESLEK_RENK: Record<string, number> = { avci: 0xb5542e, toplayici: 0x6fae4a, oduncu: 0x8a5a33, insaatci: 0xd6a23a, sifaci: 0x58b0a0, tasusta: 0x8a90a3, izci: 0x9a63c9 };

// ---------- model yükleme (Kenney, CC0): her dosya bir kez indirilir, sonra kopyalanır ----------
const yukleyici = new GLTFLoader();
const onbellek = new Map<string, Promise<THREE.Group>>();
function modelYukle(yol: string): Promise<THREE.Group> {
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

type Yer = { m: string; x?: number; y?: number; z?: number; r?: number; s?: number };
async function koy(ust: THREE.Object3D, y: Yer) {
  const m = (await modelYukle(y.m)).clone(true);
  m.position.set(y.x ?? 0, y.y ?? 0, y.z ?? 0);
  m.rotation.y = y.r ?? 0;
  m.scale.setScalar(y.s ?? 1);
  ust.add(m);
}
const S = (ad: string) => `survival/${ad}`, N = (ad: string) => `nature/${ad}`;

// ---------- bina kompozisyonları: seviye büyüdükçe daha çok parça, daha büyük yapı ----------
function binaParcalari(tur: string, s: number, cag: string): Yer[] {
  const k = cag === "cag2";
  const kulube = k ? S("structure-canvas") : S("tent-canvas");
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

export class Koy3D {
  readonly kok = document.createElement("div");
  private sahne = new THREE.Scene();
  private kamera = new THREE.PerspectiveCamera(30, 1, 0.5, 400);
  private cizici = new THREE.WebGLRenderer({ antialias: true, powerPreference: "high-performance" });
  private etiketler = new CSS2DRenderer();
  private kontrol: OrbitControls;
  private dunya = new THREE.Group();
  private hitler: THREE.Object3D[] = [];
  private halka = new THREE.Mesh(new THREE.RingGeometry(3.2, 3.7, 48), new THREE.MeshBasicMaterial({ color: 0xffb547, transparent: true, opacity: 0.9, side: THREE.DoubleSide }));
  private hedefHalka = new THREE.Mesh(new THREE.RingGeometry(3.7, 4.1, 48), new THREE.MeshBasicMaterial({ color: 0x6ee7a0, transparent: true, opacity: 0.85, side: THREE.DoubleSide }));
  private ates = new THREE.PointLight(0xff8a3c, 160, 46, 2);
  private alevler: THREE.Sprite[] = [];
  private isciler: THREE.Object3D[] = [];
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
    this.cizici.setPixelRatio(Math.min(devicePixelRatio, 2));
    this.cizici.shadowMap.enabled = true; this.cizici.shadowMap.type = THREE.PCFShadowMap;
    this.cizici.toneMapping = THREE.ACESFilmicToneMapping; this.cizici.toneMappingExposure = 1.05;
    this.cizici.domElement.setAttribute("aria-label", "Köyün 3 boyutlu görünümü"); this.cizici.domElement.tabIndex = 0;
    this.etiketler.domElement.className = "etiket-katman";
    this.kok.append(this.cizici.domElement, this.etiketler.domElement);
    this.sahne.add(this.dunya, this.ates, this.halka, this.hedefHalka);
    for (const r of [this.halka, this.hedefHalka]) { r.rotation.x = -Math.PI / 2; r.position.y = 0.08; r.visible = false; }
    this.kamera.position.set(34, 40, 38);
    this.kontrol = new OrbitControls(this.kamera, this.cizici.domElement);
    this.kontrol.target.set(0, 0, 3);
    this.kontrol.enableRotate = false; this.kontrol.screenSpacePanning = false; this.kontrol.enableDamping = true; this.kontrol.dampingFactor = 0.12;
    this.kontrol.minDistance = 26; this.kontrol.maxDistance = 120; this.kontrol.zoomSpeed = 0.9;
    this.kontrol.mouseButtons = { LEFT: THREE.MOUSE.PAN, MIDDLE: THREE.MOUSE.DOLLY, RIGHT: THREE.MOUSE.PAN };
    this.kontrol.touches = { ONE: THREE.TOUCH.PAN, TWO: THREE.TOUCH.DOLLY_PAN };
    this.kontrol.addEventListener("change", () => { const t = this.kontrol.target, r = Math.hypot(t.x, t.z); if (r > 26) { t.x *= 26 / r; t.z *= 26 / r; } });

    for (let i = 0; i < 4; i++) { const sp = new THREE.Sprite(new THREE.SpriteMaterial({ map: sprite(i % 2 ? "rgba(255,170,60,.55)" : "rgba(255,80,20,.5)"), blending: THREE.AdditiveBlending, depthWrite: false, transparent: true })); sp.position.set(0, 1.5 + i * 0.55, 0); this.alevler.push(sp); this.sahne.add(sp); }

    const dom = this.cizici.domElement;
    dom.addEventListener("pointerdown", (e) => { this.basma = { x: e.clientX, y: e.clientY }; });
    dom.addEventListener("pointerup", (e) => { const b = this.basma; this.basma = null; if (b && Math.hypot(e.clientX - b.x, e.clientY - b.y) < 6) { const t = this.sec(e); if (t) this.tikla(t); } });
    dom.addEventListener("pointermove", (e) => { const t = this.basma ? null : this.sec(e); dom.style.cursor = t ? "pointer" : "grab"; this.vurgula(t); });
    dom.addEventListener("pointerleave", () => this.vurgula(null));
    new ResizeObserver(() => this.boyutla()).observe(this.kok);
    this.cizici.setAnimationLoop((t) => this.dongu(t / 1000));
  }

  private boyutla() {
    const w = this.kok.clientWidth, h = this.kok.clientHeight;
    if (!w || !h) return;
    this.cizici.setSize(w, h); this.etiketler.setSize(w, h);
    this.kamera.aspect = w / h;
    // dar ekranlarda daha uzaktan bak ki köy sığsın
    this.kamera.fov = w / h < 0.9 ? 44 : 30;
    this.kamera.updateProjectionMatrix();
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
    if (tur) { const [x, z] = ARSA[tur]!; this.halka.position.set(x, 0.08, z); }
  }

  private dongu(t: number) {
    if (document.hidden || !this.kok.clientWidth) return;
    this.kontrol.update();
    const titrek = 1 + Math.sin(t * 17) * 0.08 + Math.sin(t * 9.3) * 0.06;
    this.ates.intensity = (this.sonDurum?.cag === "cag2" ? 60 : 160) * titrek;
    this.alevler.forEach((s, i) => { const w = 1.9 - i * 0.4 + Math.sin(t * (7 + i * 2)) * 0.22; s.scale.set(w, w * 1.35, 1); s.position.x = Math.sin(t * (3 + i)) * 0.12; });
    this.isciler.forEach((o, i) => { o.position.y = Math.abs(Math.sin(t * 4 + i)) * 0.18; });
    this.cizici.render(this.sahne, this.kamera);
    this.etiketler.render(this.sahne, this.kamera);
  }

  /** Köy durumu değişince sahne yeniden kurulur; hazır olana kadar eski sahne görünür kalır. */
  async guncelle(d: KoyDurum) {
    this.sonDurum = d;
    this.boyutla();
    const imza = JSON.stringify([d.cag, d.barinak, d.binalar.map((b) => b.seviye), d.calisanlar.map((c) => c.ad + c.gorev), d.yukseltHedefi]);
    if (imza === this.imza) return;
    this.imza = imza;
    const benim = ++this.nesil;
    const yeni = new THREE.Group();
    const etiketler: CSS2DObject[] = [], hitler: THREE.Object3D[] = [], isciler: THREE.Object3D[] = [];
    this.kur(yeni, d, etiketler, hitler, isciler);
    try { await Promise.all(this.bekleyenler.splice(0)); } catch (e) { console.error("Model yüklenemedi", e); }
    if (benim !== this.nesil) return;                    // daha yeni bir istek geldi
    this.sahne.remove(this.dunya);
    this.dunya.traverse((o) => { if (o instanceof CSS2DObject) o.element.remove(); });
    this.dunya = yeni; this.sahne.add(yeni); this.hitler = hitler; this.isciler = isciler;
    this.hedefHalka.visible = !!d.yukseltHedefi && !!ARSA[d.yukseltHedefi];
    if (d.yukseltHedefi && ARSA[d.yukseltHedefi]) { const [x, z] = ARSA[d.yukseltHedefi]!; this.hedefHalka.position.set(x, 0.08, z); }
    this.hazir = true;
  }

  private bekleyenler: Promise<void>[] = [];
  private ekle(ust: THREE.Object3D, y: Yer) { this.bekleyenler.push(koy(ust, y)); }

  private kur(g: THREE.Group, d: KoyDurum, etiketler: CSS2DObject[], hitler: THREE.Object3D[], isciler: THREE.Object3D[]) {
    const k = d.cag === "cag2", rnd = tohum(7);
    // ışık ve gökyüzü
    this.sahne.background = new THREE.Color(k ? 0x8cc8ee : 0x141a3c);
    this.sahne.fog = new THREE.Fog(k ? 0x8cc8ee : 0x141a3c, 90, 190);
    for (const o of [...this.iskelet.children]) this.iskelet.remove(o);
    this.sahne.remove(this.iskelet);
    this.iskelet = new THREE.Group();
    this.iskelet.add(new THREE.HemisphereLight(k ? 0xdff0ff : 0xc4c8dc, k ? 0x7a8f4a : 0x6a5a58, k ? 1.15 : 1.25));
    const gunes = new THREE.DirectionalLight(k ? 0xfff0cc : 0xd0d8f4, k ? 2.6 : 2.0);
    gunes.position.set(k ? 26 : -22, 40, k ? 18 : 14); gunes.castShadow = true;
    gunes.shadow.mapSize.set(2048, 2048); const sc = gunes.shadow.camera; sc.left = -42; sc.right = 42; sc.top = 42; sc.bottom = -42; sc.near = 5; sc.far = 120; gunes.shadow.bias = -0.0004;
    this.iskelet.add(gunes);
    this.sahne.add(this.iskelet);
    this.ates.color.set(k ? 0xffa850 : 0xff8a3c);

    // zemin
    const zemin = new THREE.Mesh(new THREE.CircleGeometry(80, 72), new THREE.MeshStandardMaterial({ color: k ? 0x6c9a40 : 0x6a7448, roughness: 1 }));
    zemin.rotation.x = -Math.PI / 2; zemin.receiveShadow = true; g.add(zemin);
    const meydan = new THREE.Mesh(new THREE.CircleGeometry(17.5, 64), new THREE.MeshStandardMaterial({ color: k ? 0xb9a173 : 0x8f7552, roughness: 1 }));
    meydan.rotation.x = -Math.PI / 2; meydan.position.y = 0.02; meydan.receiveShadow = true; g.add(meydan);
    const ic = new THREE.Mesh(new THREE.CircleGeometry(6.5, 48), new THREE.MeshStandardMaterial({ color: k ? 0xa38c5e : 0x75604a, roughness: 1 }));
    ic.rotation.x = -Math.PI / 2; ic.position.y = 0.03; ic.receiveShadow = true; g.add(ic);

    // doğa: ağaçlar, kayalar, çalılar (köyün dışı)
    const agac = [S("tree"), S("tree-tall"), N("tree_default"), N("tree_detailed"), N("tree_fat"), N("tree_cone")];
    for (let i = 0; i < 90; i++) { const a = rnd() * Math.PI * 2, r = 24 + rnd() * 40; this.ekle(g, { m: agac[Math.floor(rnd() * agac.length)]!, x: Math.cos(a) * r, z: Math.sin(a) * r, r: rnd() * 6, s: 2.4 + rnd() * 1.8 }); }
    const tas = [S("rock-a"), S("rock-b"), S("rock-c"), N("rock_largeA"), N("rock_largeB"), N("rock_smallA")];
    for (let i = 0; i < 36; i++) { const a = rnd() * Math.PI * 2, r = 20 + rnd() * 38; this.ekle(g, { m: tas[Math.floor(rnd() * tas.length)]!, x: Math.cos(a) * r, z: Math.sin(a) * r, r: rnd() * 6, s: 1.6 + rnd() * 2.4 }); }
    for (let i = 0; i < 30; i++) { const a = rnd() * Math.PI * 2, r = 19 + rnd() * 20; this.ekle(g, { m: [N("plant_bush"), N("grass_large"), N("grass_leafs"), k ? N("flower_yellowA") : N("mushroom_redGroup"), k ? N("flower_redA") : N("stump_old")][Math.floor(rnd() * 5)]!, x: Math.cos(a) * r, z: Math.sin(a) * r, r: rnd() * 6, s: 1.8 + rnd() }); }

    // köyün sınırı: ilk çağda taş çember, Cilalı Taş'ta ahşap çit
    for (let i = 0; i < (k ? 44 : 56); i++) {
      const a = (i / (k ? 44 : 56)) * Math.PI * 2, x = Math.cos(a) * 20, z = Math.sin(a) * 20;
      if (Math.abs(a - Math.PI * 0.9) < 0.22 && !k) continue;          // mağaranın önü açık
      this.ekle(g, k ? { m: S("fence"), x, z, r: -a + Math.PI / 2, s: 1.7 } : { m: [S("rock-a"), S("rock-b"), S("rock-c")][i % 3]!, x, z, r: i, s: 1.1 + (i % 4) * 0.12 });
    }
    // ilk çağda mağara, Cilalı Taş'ta tarlalar
    if (!k) this.ekle(g, { m: N("cliff_cave_rock"), x: -27, z: -2, r: Math.PI / 2 - 0.2, s: 5 });
    else for (let i = 0; i < 3; i++) for (let j = 0; j < 4; j++) this.ekle(g, { m: j % 2 ? N("crops_wheatStageB") : N("crops_wheatStageA"), x: -27 + i * 3.6, z: 6 + j * 2.6, s: 2.6 });
    if (k) for (let i = 0; i < 3; i++) for (let j = 0; j < 4; j++) this.ekle(g, { m: N("crops_dirtRow"), x: -27 + i * 3.6, z: 6 + j * 2.6, s: 2.6 });

    // meydan: kamp ateşi, oturaklar, kulübeler/evler (barınak sayısı kadar)
    this.ekle(g, { m: S("campfire-pit"), s: 3.2 });
    this.ekle(g, { m: S("tree-log-small"), x: 2.8, z: 1.6, r: 1.2, s: 1.8 }); this.ekle(g, { m: S("tree-log-small"), x: -2.6, z: 2.2, r: -0.6, s: 1.8 }); this.ekle(g, { m: S("tree-log-small"), x: -2.9, z: -2.0, r: 0.3, s: 1.8 });
    const n = Math.min(14, Math.max(1, d.barinak));
    const evler = k ? [S("structure-canvas"), N("tent_detailedClosed"), S("structure-canvas")] : [S("tent"), N("tent_detailedClosed"), N("tent_smallOpen"), S("tent-canvas")];
    for (let i = 0; i < n; i++) {
      const a = (i / Math.max(n, 7)) * Math.PI * 2 + 0.4, r = 8.2 + (i % 2) * 1.6;
      this.ekle(g, { m: evler[i % evler.length]!, x: Math.cos(a) * r, z: Math.sin(a) * r, r: -a - Math.PI / 2, s: k ? 3.4 : 3.5 });
    }

    // binalar ve arsalar
    for (const b of d.binalar) {
      const [x, z] = ARSA[b.tur]!;
      const grup = new THREE.Group(); grup.position.set(x, 0, z); grup.rotation.y = Math.atan2(-x, -z) + Math.PI; grup.scale.setScalar(1.75); g.add(grup);
      if (b.seviye > 0) for (const p of binaParcalari(b.tur, b.seviye, d.cag)) this.ekle(grup, p);
      else { this.ekle(grup, { m: S("signpost"), s: 2 }); for (let i = 0; i < 6; i++) this.ekle(grup, { m: S("rock-c"), x: Math.cos((i / 6) * 6.28) * 2.8, z: Math.sin((i / 6) * 6.28) * 2.8, s: 0.8 }); }
      const hit = new THREE.Mesh(new THREE.CylinderGeometry(5, 5, 8, 16), new THREE.MeshBasicMaterial({ transparent: true, opacity: 0, depthWrite: false }));
      hit.position.set(x, 3, z); hit.userData.tur = b.tur; g.add(hit); hitler.push(hit);
      const el = document.createElement("div"); el.className = "etiket3d" + (b.seviye ? "" : " bos");
      el.textContent = b.seviye ? `${b.ad} ${"★".repeat(b.seviye)}` : `🏗 ${b.ad}`;
      const et = new CSS2DObject(el); et.position.set(x, 0.2, z + 4.2); g.add(et); etiketler.push(et);
    }

    // çalışan oyuncular: kendi binalarının yanında
    const MESLEK_BINA: Record<string, string> = { avci: "av_kulubesi", oduncu: "odunluk", sifaci: "sifaci_cadiri", tasusta: "tas_atolyesi", izci: "gozcu_kulesi", insaatci: "ambar", toplayici: "ambar" };
    d.calisanlar.forEach((c, i) => {
      const [x, z] = ARSA[MESLEK_BINA[c.meslek] ?? "ambar"]!;
      const kisi = new THREE.Group();
      const govde = new THREE.Mesh(new THREE.CapsuleGeometry(0.42, 0.9, 6, 12), new THREE.MeshStandardMaterial({ color: MESLEK_RENK[c.meslek] ?? 0xcc9944, roughness: 0.8 })); govde.position.y = 0.95; govde.castShadow = true;
      const bas = new THREE.Mesh(new THREE.SphereGeometry(0.34, 14, 10), new THREE.MeshStandardMaterial({ color: 0xe0b48a, roughness: 0.8 })); bas.position.y = 1.9; bas.castShadow = true;
      kisi.add(govde, bas); kisi.position.set(x + 3.4 + (i % 3) * 0.9, 0, z + 1.6 + Math.floor(i / 3) * 0.9); g.add(kisi); isciler.push(kisi);
      const el = document.createElement("div"); el.className = "etiket3d isci"; el.textContent = `${c.ad} · ${c.gorev}`;
      const et = new CSS2DObject(el); et.position.set(0, 2.6, 0); kisi.add(et);
    });
  }
}
