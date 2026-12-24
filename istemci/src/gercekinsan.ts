import * as THREE from "three";
import { GLTFLoader } from "three/addons/loaders/GLTFLoader.js";
import { clone } from "three/addons/utils/SkeletonUtils.js";
import { TEN, SAC, GOMLEK, ozet, mat, alet, type Mod } from "./insan";

/** Gerçek insan modeli (Mixamo "Remy"): kıyafet parçaları ayrı olduğundan her çağ için gizlenir, boyanır ya da üstüne giysi eklenir. */
const yukleyici = new GLTFLoader();
const KLIPLER = ["bekle", "yuru", "vur", "kaz", "topla", "kilic"] as const;
type Klip = (typeof KLIPLER)[number];
let kaynak: THREE.Group | null = null;
const klip: Partial<Record<Klip, THREE.AnimationClip>> = {};
let yukleniyor: Promise<void> | null = null;
let olcek = 1, yerden = 0;

/** Modeli ve hareketleri bir kez indirir. Hazır olmadan figürler kodla üretilmiş insanlarla çizilir. */
export function gercekInsanHazirla(): Promise<void> {
  yukleniyor ??= (async () => {
    const g = await yukleyici.loadAsync("/modeller/insan/remy.glb");
    const k = new THREE.Box3().setFromObject(g.scene), boy = k.max.y - k.min.y;
    olcek = 1.9 / boy; yerden = -k.min.y * olcek;
    for (const ad of KLIPLER) {
      const a = (await yukleyici.loadAsync(`/modeller/insan/${ad}.glb`)).animations[0]; if (!a) continue;
      for (const t of a.tracks) if (/Hips\.position$/.test(t.name)) { const v = t.values; for (let i = 3; i < v.length; i += 3) { v[i] = v[0]!; v[i + 2] = v[2]!; } }   // yerinde yürüsün
      a.name = ad; klip[ad] = a;
    }
    kaynak = g.scene;
  })();
  return yukleniyor;
}
export const gercekInsanVar = () => !!kaynak;

const kumas = (c: number, r = 0.95) => { const m = mat(c, r); m.side = THREE.DoubleSide; return m; };
const hamur = (r1: number, r2: number, h: number, m: THREE.Material, y: number, zOran = 0.72) => {
  const o = new THREE.Mesh(new THREE.CylinderGeometry(r1, r2, h, 20, 1, true), m); o.scale.z = zOran; o.position.y = y; o.castShadow = true; return o;
};

export class GercekInsan {
  readonly grup = new THREE.Group();
  readonly meslek: string;
  private mixer: THREE.AnimationMixer;
  private aksiyon = new Map<Klip, THREE.AnimationAction>();
  private suan: Klip | null = null;
  private sonT = 0;
  private etek: THREE.Object3D[] = [];

  constructor(ad: string, meslek: string, cag: string, seviye = 1) {
    this.meslek = meslek;
    const h = ozet(ad), e = Math.min(8, Math.max(1, Number(cag.replace("cag", "")) || 1));
    const m = clone(kaynak!) as THREE.Group;
    m.scale.setScalar(olcek); m.position.y = yerden; this.grup.add(m);
    this.mixer = new THREE.AnimationMixer(m);

    const ust = GOMLEK[meslek] ?? (0x707070 + (ozet(meslek) % 0x80) * 0x010203);
    const ten = new THREE.Color(TEN[h % TEN.length]!), sac = new THREE.Color(SAC[(h >>> 5) % SAC.length]!);
    const KETEN = 0xd9ccaa, YUN = 0x6e5a42, KURK = 0x7d5c3a, DERI = 0x3a2616;
    // çağın giyimi: [üst, alt, ayakkabı] — 0: parça gizli
    const giyim: [number, number, number][] = [[0, 0, 0], [0, 0, 0], [0, 0, 0], [YUN, 0x4b3d30, DERI], [0, 0, 0], [ust, 0x6a3a3a, DERI], [0xe8e2d0, 0x3a3a42, 0x1c1c20], [ust, 0x3c5078, 0xe8e8e8]];
    const [gUst, gAlt, gAyak] = giyim[e - 1]!;
    m.traverse((o) => {
      const me = o as THREE.SkinnedMesh; if (!me.isMesh) return;
      me.castShadow = true; me.frustumCulled = false;
      const boya = (c: number) => { const x = (me.material as THREE.MeshStandardMaterial).clone(); x.map = null; x.color.set(c); x.roughness = 0.95; x.metalness = 0; me.material = x; };
      switch (o.name) {
        case "Tops": gUst ? boya(gUst) : (me.visible = false); break;
        case "Bottoms": gAlt ? boya(gAlt) : (me.visible = false); break;
        case "Shoes": gAyak ? boya(gAyak) : (me.visible = false); break;
        case "Hair": { const x = (me.material as THREE.MeshStandardMaterial).clone(); x.color.copy(sac).multiplyScalar(1.6); me.material = x; break; }
        case "Body": { const x = (me.material as THREE.MeshStandardMaterial).clone(); x.color.copy(ten).lerp(new THREE.Color(0xffffff), 0.18); me.material = x; break; }
      }
    });
    this.giysiEkle(e, ust, h);
    // eldeki alet
    const el = m.getObjectByName("mixamorigRightHand");
    if (el) {
      this.grup.updateMatrixWorld(true);
      const ws = new THREE.Vector3(); el.getWorldScale(ws);
      const al = alet(meslek, e > 1); al.scale.setScalar(1.6 / ws.x); al.rotation.z = -Math.PI / 2; el.add(al);   // aletler ekranda seçilsin diye biraz büyük
      const sol = m.getObjectByName("mixamorigLeftHand");
      if ((meslek === "asker" || meslek === "komutan") && sol) {                                   // asker ve komutan sol elinde kalkan taşır
        const k = new THREE.Mesh(new THREE.CylinderGeometry(0.34, 0.34, 0.05, 22), kumas(e === 1 ? 0x6b4a2a : e === 4 ? 0x77736a : 0x8a2c25, 0.7));
        const bos = new THREE.Mesh(new THREE.SphereGeometry(0.07, 10, 8), mat(0xc8ccd6, 0.4, 0.6)); bos.position.y = 0.04; k.add(bos);
        k.castShadow = true; k.scale.setScalar(1 / ws.x); k.position.set(0, 0, 0.05 / ws.x); k.rotation.z = Math.PI / 2; sol.add(k);
      }
    }
    void seviye;
    this.baslat();
  }

  /** İlk çağda kürk, sonra keten tunik, tunç şeritli tunik, yün pelerin, toga, ortaçağ pelerini, yelek. Gövdeyle birlikte durur. */
  private giysiEkle(e: number, ust: number, h: number) {
    const g = this.grup, KURK = kumas(0x6a4a2e, 1), kemer = kumas(0x3a2a1c);
    const ekle = (o: THREE.Object3D) => { g.add(o); return o; };
    if (e === 1) {
      ekle(hamur(0.19, 0.27, 0.36, KURK, 0.86));                                             // bel kürkü
      const post = new THREE.Mesh(new THREE.BoxGeometry(0.36, 0.5, 0.05), KURK); post.position.set(0.05, 1.3, 0.12); post.rotation.z = 0.55; post.castShadow = true; ekle(post);
    } else if (e === 2) {
      ekle(hamur(0.19, 0.27, 0.95, kumas(0xd9ccaa), 1.0));                                  // keten tunik (dize kadar)
      ekle(hamur(0.2, 0.2, 0.06, kemer, 1.02));
    } else if (e === 3) {
      ekle(hamur(0.19, 0.25, 0.72, kumas(ust), 1.12));                                       // renkli kısa tunik
      const b = hamur(0.25, 0.25, 0.04, kumas(0xb87333, 0.4), 0.78); ekle(b);                // tunç kenar şeridi
      ekle(hamur(0.2, 0.2, 0.06, kemer, 1.04));
    } else if (e === 4 || e === 6) {
      const pel = new THREE.Mesh(new THREE.BoxGeometry(0.46, 0.82, 0.035), kumas(e === 4 ? 0x3d4a3a : 0x5a2a2a, 1)); pel.position.set(0, 1.1, -0.17); pel.castShadow = true; ekle(pel);
    } else if (e === 5) {
      ekle(hamur(0.2, 0.34, 1.38, kumas(0xe8e0cc), 0.82));                                   // toga (bileğe kadar)
      const seri = new THREE.Mesh(new THREE.BoxGeometry(0.09, 1.0, 0.02), kumas(0x7a2f45)); seri.position.set(-0.05, 0.95, 0.15); seri.rotation.z = -0.3; ekle(seri);
    } else if (e === 7) {
      const y = new THREE.Mesh(new THREE.BoxGeometry(0.3, 0.42, 0.02), kumas(0x2a2a30)); y.position.set(0, 1.3, 0.125); ekle(y);
    }
    void h;
  }

  private baslat() { this.oynat("bekle", 0.7, 0); }

  private oynat(ad: Klip, hiz: number, gecis = 0.25) {
    let a = this.aksiyon.get(ad);
    if (!a) { const c = klip[ad]; if (!c) return; a = this.mixer.clipAction(c); a.time = Math.random() * c.duration; this.aksiyon.set(ad, a); }
    a.timeScale = hiz;
    if (this.suan !== ad) {
      const eski = this.suan ? this.aksiyon.get(this.suan) : null;
      a.reset().play(); a.time = Math.random() * a.getClip().duration;
      if (eski) a.crossFadeFrom(eski, gecis, false);
      this.suan = ad;
    }
  }

  /** Her kare: moda ve mesleğe uygun hareketi seçer, iskeleti ilerletir. */
  guncelle(t: number, mod: Mod, hiz = 1) {
    const dt = Math.min(0.1, Math.max(0, t - this.sonT || 0.016)); this.sonT = t;
    const m = this.meslek;
    if (mod === "yuru") this.oynat("yuru", Math.max(0.5, hiz));
    else if (mod === "talim") this.oynat("kilic", 1);
    else if (mod === "calis") {
      if (m === "asker" || m === "avci" || m === "komutan") this.oynat("kilic", 1);
      else if (["sifaci", "toplayici", "ciftci", "ciftlikci", "dokumaci", "comlekci"].includes(m)) this.oynat("topla", 1);
      else if (["madenci", "tasusta", "insaatci"].includes(m)) this.oynat("kaz", 1);
      else if (["izci", "sef", "elci", "casus"].includes(m)) this.oynat("bekle", 0.7);
      else this.oynat("vur", 1);
    } else this.oynat("bekle", 0.7);
    this.mixer.update(dt);
  }
}
