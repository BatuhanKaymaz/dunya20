import * as THREE from "three";

/** Kodla üretilmiş, eklemli 3B insan. Kol ve bacaklar menteşelidir; yürür, çalışır, talim yapar. Kişiye özgü yüz ve saç rengi kullanıcı adından gelir. */
export type Mod = "bekle" | "yuru" | "calis" | "talim";

export const TEN = [0xe3b78e, 0xd4a07a, 0xc48e66, 0xb37a52, 0x9c6540, 0x7a4e32];
export const SAC = [0x2b1a12, 0x3b2a20, 0x4a3a2a, 0x7a2e1a, 0xc2562e, 0xd8d2c8, 0x111111];
export const GOMLEK: Record<string, number> = { avci: 0x8a5a33, toplayici: 0x6f8f3f, oduncu: 0x9a4a2e, insaatci: 0xc79a3a, sifaci: 0x3f8f86, tasusta: 0x6e7480, izci: 0x6a4a8f, asker: 0x7a2c25, komutan: 0x5a1f1a, cirak: 0x8a7a63, ciftci: 0x5f8a3a, comlekci: 0xa8583a, dokumaci: 0x8a6fb0, sef: 0x7a3f1d, elci: 0x2f5f9a };
/** Şapka, miğfer ve taçlar kapalı; açmak için true. */
const SAPKALAR = false;
export const ozet = (s: string) => { let h = 2166136261; for (const c of s) { h ^= c.charCodeAt(0); h = Math.imul(h, 16777619); } return h >>> 0; };
export const mat = (c: number, r = 0.85, m = 0) => new THREE.MeshStandardMaterial({ color: c, roughness: r, metalness: m });
const golge = <T extends THREE.Object3D>(o: T): T => { o.traverse((x) => { if ((x as THREE.Mesh).isMesh) x.castShadow = true; }); return o; };
const kapsul = (r: number, u: number, m: THREE.Material) => new THREE.Mesh(new THREE.CapsuleGeometry(r, u, 4, 10), m);
const kutu = (w: number, h: number, d: number, m: THREE.Material) => new THREE.Mesh(new THREE.BoxGeometry(w, h, d), m);
const silindir = (r1: number, r2: number, u: number, m: THREE.Material, seg = 12) => new THREE.Mesh(new THREE.CylinderGeometry(r1, r2, u, seg), m);
const pivot = (x: number, y: number, z: number) => { const g = new THREE.Group(); g.position.set(x, y, z); return g; };

/** Sonraki çağların mesleklerinin eldeki aleti türü. */
const ALET_TURU: Record<string, string> = { madenci: "kazma", bronzusta: "cekic", demirci: "cekic", zirhci: "cekic", darphaneci: "cekic", loncaci: "cekic", tuccar: "kese", sarraf: "kese", denizci: "kurek",
  katip: "tomar", yargic: "tomar", filozof: "tomar", mimar: "tomar", vergici: "tomar", vergimemuru: "tomar", muhendis: "tomar", gazeteci: "tomar", muhasebeci: "tomar", ogretmen: "tomar",
  ciftlikci: "tirmik", sovalye: "kilic", banker: "cantas", ekonomist: "cantas", bankaci: "cantas", borsaci: "cantas", girisimci: "cantas", doktor: "cantas", vergiuzmani: "cantas",
  yazilimci: "laptop", fabrikaci: "anahtar", makinist: "anahtar" };
/** Elde taşınan alet: sapı +Y yönünde, el noktasında başlar. */
export function alet(meslek: string, k2: boolean): THREE.Object3D {
  const g = new THREE.Group(), ahsap = mat(0x6b4a2a), tas = mat(0x8a90a3, 0.7), metal = mat(k2 ? 0xb8bcc6 : 0x8a90a3, 0.45, k2 ? 0.6 : 0);
  const sap = (u: number) => { const s = silindir(0.03, 0.035, u, ahsap, 8); s.position.y = u / 2 - 0.2; return s; };
  switch (meslek) {
    case "avci": case "asker": { g.add(sap(2)); const uc = new THREE.Mesh(new THREE.ConeGeometry(0.07, 0.3, 8), metal); uc.position.y = 1.95; g.add(uc); break; }
    case "oduncu": { g.add(sap(1.1)); const b = kutu(0.34, 0.2, 0.05, tas); b.position.set(0.15, 0.82, 0); g.add(b); break; }
    case "insaatci": { g.add(sap(0.9)); const b = kutu(0.3, 0.16, 0.16, ahsap); b.position.set(0, 0.68, 0); g.add(b); break; }
    case "tasusta": { g.add(sap(1.05)); const b = kutu(0.6, 0.08, 0.08, tas); b.position.set(0, 0.84, 0); g.add(b); break; }
    case "sifaci": { g.add(sap(1.7)); const y = new THREE.Mesh(new THREE.SphereGeometry(0.14, 10, 8), mat(0x6fae4a)); y.position.y = 1.55; g.add(y); break; }
    case "izci": { g.add(sap(1.8)); break; }
    case "sef": { g.add(sap(1.9)); const t = new THREE.Mesh(new THREE.SphereGeometry(0.13, 10, 8), mat(0xd9a82f, 0.4, 0.5)); t.position.y = 1.78; g.add(t); break; }
    case "elci": { g.add(sap(1.7)); const b = kutu(0.5, 0.3, 0.03, mat(0x2f5f9a)); b.position.set(0.28, 1.45, 0); g.add(b); break; }
    case "ciftci": { g.add(sap(1.3)); const b = kutu(0.3, 0.07, 0.05, tas); b.position.set(0.1, 1.05, 0); b.rotation.z = -0.6; g.add(b); break; }
    case "comlekci": { const k = silindir(0.14, 0.2, 0.34, mat(0xb4623f, 0.7), 12); k.position.y = 0.1; g.add(k); break; }
    case "dokumaci": { g.add(sap(0.8)); const y = new THREE.Mesh(new THREE.TorusGeometry(0.12, 0.05, 8, 14), mat(0xd9c9a8)); y.position.y = 0.55; g.add(y); break; }
    case "toplayici": { const s = silindir(0.2, 0.15, 0.3, mat(0x9a7a45), 10); s.position.y = 0.05; g.add(s); break; }
    default: {
      const t = ALET_TURU[meslek]; if (!t) return g;
      const koyu = mat(0x2a2a30, 0.6), krem = mat(0xe8dcc0, 0.8);
      if (t === "kazma") { g.add(sap(1.0)); const b = kutu(0.55, 0.07, 0.07, metal); b.position.set(0, 0.8, 0); g.add(b); }
      else if (t === "cekic") { g.add(sap(0.8)); const b = kutu(0.24, 0.15, 0.15, metal); b.position.set(0, 0.62, 0); g.add(b); }
      else if (t === "kese") { const s = new THREE.Mesh(new THREE.SphereGeometry(0.15, 10, 8), mat(0x9a7a45)); s.position.y = 0.0; g.add(s); }
      else if (t === "kurek") { g.add(sap(1.5)); const b = kutu(0.3, 0.4, 0.03, ahsap); b.position.set(0, 1.25, 0); g.add(b); }
      else if (t === "tomar") { const r = silindir(0.05, 0.05, 0.5, krem, 8); r.rotation.z = Math.PI / 2; r.position.y = 0.05; g.add(r); }
      else if (t === "tirmik") { g.add(sap(1.4)); const b = kutu(0.5, 0.06, 0.06, ahsap); b.position.set(0, 1.15, 0); g.add(b); }
      else if (t === "kilic") { g.add(sap(0.3)); const b = kutu(0.07, 0.9, 0.02, metal); b.position.set(0, 0.65, 0); g.add(b); const k = kutu(0.3, 0.05, 0.05, ahsap); k.position.set(0, 0.2, 0); g.add(k); }
      else if (t === "cantas") { const b = kutu(0.34, 0.24, 0.09, koyu); b.position.set(0, -0.05, 0); g.add(b); }
      else if (t === "laptop") { const b = kutu(0.3, 0.02, 0.22, mat(0x9aa0aa, 0.4, 0.5)); b.position.set(0, 0.05, 0); g.add(b); }
      else { g.add(sap(0.7)); const b = kutu(0.1, 0.3, 0.04, metal); b.position.set(0, 0.55, 0); g.add(b); }
      break;
    }
  }
  return golge(g);
}

export class Insan {
  readonly grup = new THREE.Group();
  readonly meslek: string;
  private d: Record<"kalca" | "govde" | "bas" | "kolS" | "kolSd" | "kolR" | "kolRd" | "bacS" | "bacSd" | "bacR" | "bacRd", THREE.Group>;
  private faz = Math.random() * 6.28;

  constructor(ad: string, meslek: string, cag: string, seviye = 1) {
    this.meslek = meslek;
    const h = ozet(ad), e = Math.min(8, Math.max(1, Number(cag.replace("cag", "")) || 1)), k2 = e > 1;
    const ten = mat(TEN[h % TEN.length]!, 0.62), sac = mat(SAC[(h >>> 5) % SAC.length]!, 0.9);
    const ust = GOMLEK[meslek] ?? (0x707070 + (ozet(meslek) % 0x80) * 0x010203);
    // çağın giyimi: üst giysinin boyu ve genişliği, bacak ve ayakkabı malzemesi
    const KETEN = 0xd9ccaa, YUN = 0x6e5a42, KURK = 0x6a4a2e, DERI = 0x4a3220;
    const govdeRenk = [0x7d5c3a, KETEN, ust, YUN, 0xe8e0cc, ust, ust, ust][e - 1]!;                    // 1 kürk, 2 keten, 3 renkli tunik, 4 yün, 5 krem tunik, 6-8 mesleğin rengi
    const alt = [0, 0, 0, 0x4b3d30, 0, 0x6a3a3a, 0x3a3a42, 0x3c5078][e - 1]!;                      // pantolon/çorap: 4 yün, 6 çorap, 7 ceket pantolonu, 8 kot
    const yb = [-0.16, -0.38, -0.26, -0.18, -0.8, -0.3, -0.12, -0.02][e - 1]!;                    // üst giysinin etek ucu
    const rb = [0.2, 0.25, 0.23, 0.2, 0.33, 0.23, 0.18, 0.17][e - 1]!;                             // etek ucu genişliği
    const gomlek = mat(govdeRenk, e === 1 ? 1 : 0.9), pantolon = alt ? mat(alt, 0.9) : ten, kemer = mat(0x3a2a1c);
    const kalca = pivot(0, 0.95, 0), govde = pivot(0, 0.02, 0), bas = pivot(0, 0.7, 0);
    const d = { kalca, govde, bas, kolS: pivot(-0.235, 0.57, 0), kolSd: pivot(0, -0.33, 0), kolR: pivot(0.235, 0.57, 0), kolRd: pivot(0, -0.33, 0), bacS: pivot(-0.095, 0, 0), bacSd: pivot(0, -0.43, 0), bacR: pivot(0.095, 0, 0), bacRd: pivot(0, -0.43, 0) };
    this.d = d;
    this.grup.add(kalca); kalca.add(govde);
    // gövde: göğüsten çağın etek boyuna inen yumuşak koni (yassı: göğüs derinliği genişliğinin üçte ikisi)
    const gh = 0.62 - yb, tunik = silindir(0.17, rb, gh, gomlek, 16); tunik.scale.z = 0.66; tunik.position.y = 0.62 - gh / 2; govde.add(tunik);
    const omuz = kapsul(0.075, 0.28, gomlek); omuz.rotation.z = Math.PI / 2; omuz.position.y = 0.56; omuz.scale.z = 1.2; govde.add(omuz);
    const kmr = silindir(0.16, 0.165, 0.05, kemer, 16); kmr.scale.z = 0.7; kmr.position.y = 0.05; if (e !== 8 || meslek !== "doktor") govde.add(kmr);
    const boyun = silindir(0.045, 0.055, 0.12, ten, 10); boyun.position.y = 0.65; govde.add(boyun);
    if (e === 1) {                                                                                  // kürk: omuzdan sarılı post, bel kürkü
      const post = kutu(0.46, 0.5, 0.05, mat(KURK, 1)); post.position.set(0.02, 0.36, 0.13); post.rotation.z = 0.5; govde.add(post);
      const bel = silindir(0.17, 0.23, 0.26, mat(KURK, 1), 14); bel.scale.z = 0.7; bel.position.y = -0.05; govde.add(bel);
    }
    if (e === 3) { const b = new THREE.Mesh(new THREE.TorusGeometry(rb * 0.98, 0.018, 6, 20), mat(0xb87333, 0.4, 0.6)); b.rotation.x = Math.PI / 2; b.scale.set(1, 0.7, 1); b.position.y = yb + 0.02; govde.add(b); }   // tunik kenarında tunç şerit
    if (e === 4 || e === 6) { const pel = kutu(0.46, 0.7, 0.04, mat(e === 4 ? 0x3d4a3a : 0x5a2a2a, 1)); pel.position.set(0, 0.2, -0.17); pel.rotation.x = 0.06; govde.add(pel); const ik = new THREE.Mesh(new THREE.SphereGeometry(0.03, 8, 6), mat(0xc8ccd6, 0.4, 0.6)); ik.position.set(0.2, 0.56, 0.02); govde.add(ik); }   // pelerin + toka
    if (e === 5) { const seri = kutu(0.1, 0.78, 0.02, mat(0x7a2f45, 0.9)); seri.position.set(-0.06, 0.2, 0.116); seri.rotation.z = -0.35; govde.add(seri); }   // togadaki bordo şerit
    if (e === 7) { const yelek = kutu(0.3, 0.42, 0.01, mat(0x2a2a30, 0.9)); yelek.position.set(0, 0.36, 0.113); govde.add(yelek); }
    // baş: gerçekçi oran için küçültülür (yaklaşık 7,5 baş boyu)
    govde.add(bas); bas.scale.setScalar(0.7);
    const kafa = new THREE.Mesh(new THREE.SphereGeometry(0.18, 18, 14), ten); kafa.scale.set(0.88, 1.12, 0.98); kafa.position.y = 0.2; bas.add(kafa);
    const cene = new THREE.Mesh(new THREE.SphereGeometry(0.1, 12, 8), ten); cene.scale.set(1, 0.7, 0.9); cene.position.set(0, 0.07, 0.05); bas.add(cene);
    const burun = new THREE.Mesh(new THREE.SphereGeometry(0.03, 8, 6), ten); burun.scale.set(0.8, 1.2, 1.3); burun.position.set(0, 0.19, 0.18); bas.add(burun);
    for (const x of [-0.06, 0.06]) {
      const g = new THREE.Mesh(new THREE.SphereGeometry(0.018, 8, 6), mat(0x14181a)); g.position.set(x, 0.235, 0.165); bas.add(g);
      const kas = kutu(0.065, 0.012, 0.02, sac); kas.position.set(x, 0.265, 0.17); bas.add(kas);
      const kulak = new THREE.Mesh(new THREE.SphereGeometry(0.035, 8, 6), ten); kulak.scale.set(0.4, 1, 0.8); kulak.position.set(x * 2.9, 0.2, 0); bas.add(kulak);
    }
    const agiz = kutu(0.07, 0.012, 0.015, mat(0x7a3a30)); agiz.position.set(0, 0.115, 0.17); bas.add(agiz);
    const saclar = new THREE.Mesh(new THREE.SphereGeometry(0.19, 18, 12, 0, Math.PI * 2, 0, Math.PI * 0.55), sac); saclar.scale.set(0.9, 1.1, 1); saclar.position.y = 0.21; saclar.rotation.x = -0.25; bas.add(saclar);
    if (e === 1 || e === 6 && h % 2) { const uzun = kapsul(0.12, 0.2, sac); uzun.scale.set(1, 1, 0.55); uzun.position.set(0, 0.03, -0.12); bas.add(uzun); }   // uzun saç
    if ((h >>> 9) % 3 === 0 || e === 1 && h % 2) { const sakal = new THREE.Mesh(new THREE.SphereGeometry(0.14, 12, 8, 0, Math.PI * 2, Math.PI * 0.5, Math.PI * 0.5), sac); sakal.scale.set(0.85, 1.1, 0.9); sakal.position.set(0, 0.15, 0.05); bas.add(sakal); }
    this.baslik(bas, meslek, k2);
    // kollar: kısa kollu (2-3, 5, 8) ya da uzun kollu (4, 6, 7) giysi; ilk çağda çıplak
    const ustKol = e >= 2, altKol = e === 4 || e === 6 || e === 7;
    for (const [omuzP, dirsek, sol] of [[d.kolS, d.kolSd, true], [d.kolR, d.kolRd, false]] as const) {
      govde.add(omuzP);
      const u = kapsul(0.056, 0.26, ustKol ? (e === 7 ? mat(0xe8e2d0, 0.9) : gomlek) : ten); u.position.y = -0.17; omuzP.add(u);
      omuzP.add(dirsek); dirsek.position.y = -0.34;
      const a = kapsul(0.048, 0.24, altKol ? (e === 7 ? mat(0xe8e2d0, 0.9) : gomlek) : ten); a.position.y = -0.15; dirsek.add(a);
      const el = new THREE.Mesh(new THREE.SphereGeometry(0.05, 8, 6), ten); el.scale.set(0.8, 1.1, 1.1); el.position.y = -0.3; dirsek.add(el);
      if (e === 3) { const b = new THREE.Mesh(new THREE.TorusGeometry(0.06, 0.014, 6, 12), mat(0xb87333, 0.4, 0.6)); b.rotation.x = Math.PI / 2; b.position.y = -0.2; omuzP.add(b); }
      if (sol && meslek === "asker") { const kalkan = silindir(0.36, 0.36, 0.06, mat(k2 ? 0x8a2c25 : 0x6b4a2a, 0.8), 18); kalkan.rotation.x = Math.PI / 2; kalkan.position.set(-0.08, -0.22, 0.12); dirsek.add(kalkan); const kb = new THREE.Mesh(new THREE.SphereGeometry(0.08, 10, 8), mat(0xb8bcc6, 0.4, 0.6)); kb.position.set(-0.08, -0.22, 0.17); dirsek.add(kb); }
      if (!sol) { const al = alet(meslek, k2); al.position.set(0, -0.28, 0); al.rotation.x = Math.PI / 2; dirsek.add(al); }
    }
    // bacaklar ve ayaklar: ilk çağda çıplak ayak, sonra sarılı kürk, sandalet, bot, ayakkabı
    const ayakkabi = [0, KURK, 0x5a3d26, DERI, 0x5a3d26, 0x2a1c12, 0x1c1c20, 0xf0f0f0][e - 1]!;
    const bot = e === 4 || e === 6 || e === 7;
    for (const [kalcaP, diz] of [[d.bacS, d.bacSd], [d.bacR, d.bacRd]] as const) {
      kalca.add(kalcaP);
      const uyluk = kapsul(0.08, 0.3, pantolon); uyluk.position.y = -0.22; kalcaP.add(uyluk);
      kalcaP.add(diz); diz.position.y = -0.43;
      const baldir = kapsul(0.062, 0.3, pantolon); baldir.position.y = -0.22; diz.add(baldir);
      if (bot || e === 2) { const b = silindir(0.072, 0.066, bot ? 0.3 : 0.14, mat(ayakkabi, 0.8), 10); b.position.y = bot ? -0.3 : -0.4; diz.add(b); }   // bot konçu / sarma
      const ayak = kutu(0.1, 0.07, 0.25, ayakkabi ? mat(ayakkabi, 0.8) : ten); ayak.position.set(0, -0.44, 0.06); diz.add(ayak);
    }
    this.sirt(govde, meslek, k2);
    this.rozet(govde, bas, seviye);
    golge(this.grup);
  }

  private baslik(bas: THREE.Group, meslek: string, k2: boolean) {
    if (!SAPKALAR) return;                                                          // şapka ve miğferler kapalı: saç ve yüz görünsün
    if (meslek === "asker") {
      const kask = new THREE.Mesh(new THREE.SphereGeometry(0.205, 16, 10, 0, Math.PI * 2, 0, Math.PI * 0.55), k2 ? mat(0xb8bcc6, 0.4, 0.65) : mat(0x6b4a2a, 0.9)); kask.position.y = 0.22; bas.add(kask);
      if (k2) { const t = new THREE.Mesh(new THREE.ConeGeometry(0.05, 0.28, 6), mat(0xc0362c)); t.position.set(0, 0.5, -0.02); bas.add(t); }
      else for (const x of [-1, 1]) { const b = new THREE.Mesh(new THREE.ConeGeometry(0.04, 0.2, 6), mat(0xe8dcc0)); b.position.set(x * 0.17, 0.34, 0); b.rotation.z = -x * 0.6; bas.add(b); }
    } else if (meslek === "sef") {
      const tac = silindir(0.17, 0.2, 0.12, mat(0xd9a82f, 0.4, 0.5), 10); tac.position.y = 0.4; bas.add(tac);
      for (let i = 0; i < 5; i++) { const u = new THREE.Mesh(new THREE.ConeGeometry(0.035, 0.12, 5), mat(0xd9a82f, 0.4, 0.5)); const a = (i / 5) * Math.PI * 2; u.position.set(Math.cos(a) * 0.16, 0.5, Math.sin(a) * 0.16); bas.add(u); }
      const tuy = new THREE.Mesh(new THREE.CylinderGeometry(0.01, 0.015, 0.4, 5), mat(0xc0362c)); tuy.position.set(0.1, 0.55, -0.08); tuy.rotation.z = -0.4; bas.add(tuy);
    } else if (meslek === "elci") {
      const sapka = new THREE.Mesh(new THREE.SphereGeometry(0.2, 14, 8, 0, Math.PI * 2, 0, Math.PI * 0.5), mat(0x2f5f9a)); sapka.position.y = 0.24; bas.add(sapka);
    } else if (meslek === "izci") { const k = new THREE.Mesh(new THREE.ConeGeometry(0.22, 0.34, 10), mat(0x4a3a63)); k.position.set(0, 0.44, -0.02); bas.add(k); }
    else if (meslek === "insaatci" || ["madenci", "fabrikaci", "makinist", "muhendis"].includes(meslek)) { const k = new THREE.Mesh(new THREE.SphereGeometry(0.2, 14, 8, 0, Math.PI * 2, 0, Math.PI * 0.5), mat(meslek === "madenci" ? 0xe8c030 : 0xd6a23a)); k.position.y = 0.26; bas.add(k); }
    else if (meslek === "sovalye") { const k = new THREE.Mesh(new THREE.SphereGeometry(0.21, 14, 10, 0, Math.PI * 2, 0, Math.PI * 0.6), mat(0xb8bcc6, 0.4, 0.65)); k.position.y = 0.22; bas.add(k); const t = new THREE.Mesh(new THREE.ConeGeometry(0.05, 0.3, 6), mat(0xc0362c)); t.position.set(0, 0.5, -0.02); bas.add(t); }
    else if (meslek === "denizci") { const k = new THREE.Mesh(new THREE.SphereGeometry(0.2, 14, 8, 0, Math.PI * 2, 0, Math.PI * 0.45), mat(0x2a4a7a)); k.position.y = 0.24; bas.add(k); }
    else if (meslek === "doktor") { const k = new THREE.Mesh(new THREE.CylinderGeometry(0.17, 0.19, 0.1, 14), mat(0xf4f4f4)); k.position.y = 0.38; bas.add(k); }
    else this.digerBaslik(bas, meslek);
  }

  /** Sonraki çağ mesleklerinin başlıkları: silindir şapka, hasır şapka, tülbent, kep, sarık, mezuniyet kepi, kulaklık. */
  private digerBaslik(bas: THREE.Group, meslek: string) {
    const kubbe = (r: number, renk: number, y: number, oran = 0.5) => { const k = new THREE.Mesh(new THREE.SphereGeometry(r, 14, 8, 0, Math.PI * 2, 0, Math.PI * oran), mat(renk)); k.position.y = y; bas.add(k); };
    const kenar = (r: number, renk: number, y: number, h = 0.03) => { const k = silindir(r, r, h, mat(renk), 18); k.position.y = y; bas.add(k); };
    switch (meslek) {
      case "banker": case "bankaci": case "ekonomist": case "borsaci": case "girisimci": {     // silindir şapka (girişimci/borsacı daha açık renk)
        const renk = meslek === "girisimci" ? 0x2f5f9a : meslek === "borsaci" ? 0x1f6f4a : 0x1c1c22;
        kenar(0.26, renk, 0.27); const t = silindir(0.17, 0.17, 0.3, mat(renk), 14); t.position.y = 0.42; bas.add(t); break;
      }
      case "ciftci": case "ciftlikci": kenar(0.33, 0xd8c070, 0.26, 0.025); kubbe(0.19, 0xd8c070, 0.26, 0.45); break;     // hasır şapka
      case "dokumaci": case "sifaci": kubbe(0.2, meslek === "sifaci" ? 0xe8e4d4 : 0xb48fd0, 0.24, 0.55); break;                // tülbent
      case "comlekci": case "demirci": case "zirhci": case "bronzusta": case "darphaneci": case "tasusta": {                   // deri başlık/bandana
        const k = silindir(0.205, 0.205, 0.07, mat(meslek === "comlekci" ? 0xa8583a : 0x3a2a1c), 16); k.position.y = 0.25; bas.add(k); break;
      }
      case "tuccar": case "sarraf": { kubbe(0.22, meslek === "tuccar" ? 0xc0362c : 0x6a3a8f, 0.26, 0.55); const t = new THREE.Mesh(new THREE.TorusGeometry(0.2, 0.05, 8, 18), mat(0xe8dcc0)); t.rotation.x = Math.PI / 2; t.position.y = 0.28; bas.add(t); break; }   // sarık
      case "yargic": case "katip": case "vergici": case "vergimemuru": case "vergiuzmani": case "muhasebeci": kenar(0.2, 0x2a2a32, 0.26, 0.05); break;   // yassı kep
      case "filozof": { kubbe(0.2, 0xe8e4d4, 0.24, 0.5); const sakal = new THREE.Mesh(new THREE.ConeGeometry(0.12, 0.3, 8), mat(0xe8e4d4)); sakal.position.set(0, -0.2, 0.14); sakal.rotation.x = Math.PI; bas.add(sakal); break; }
      case "mimar": kubbe(0.21, 0x7a6a50, 0.24, 0.5); break;
      case "gazeteci": { kubbe(0.2, 0x5a6b52, 0.24, 0.5); const siper = kutu(0.3, 0.02, 0.16, mat(0x5a6b52)); siper.position.set(0, 0.25, 0.22); bas.add(siper); break; }
      case "ogretmen": { const k = kutu(0.46, 0.04, 0.46, mat(0x1c1c22)); k.position.y = 0.32; bas.add(k); const t = kutu(0.2, 0.1, 0.2, mat(0x1c1c22)); t.position.y = 0.26; bas.add(t); break; }   // mezuniyet kepi
      case "yazilimci": { const t = new THREE.Mesh(new THREE.TorusGeometry(0.21, 0.025, 6, 20, Math.PI), mat(0x222831)); t.position.y = 0.05; bas.add(t); for (const x of [-1, 1]) { const k = silindir(0.06, 0.06, 0.06, mat(0xd9534f), 10); k.rotation.z = Math.PI / 2; k.position.set(x * 0.21, 0.05, 0); bas.add(k); } break; }   // kulaklık
    }
  }

  /** Ustalık göstergesi: seviye 2 bronz, 3 gümüş, 4 altın kuşak; 5. seviyede başa tüy eklenir. */
  private rozet(govde: THREE.Group, bas: THREE.Group, seviye: number) {
    if (seviye < 2) return;
    const renk = [0, 0, 0xb87333, 0xc8ccd6, 0xd9a82f, 0xd9a82f][Math.min(seviye, 5)]!;
    const kusak = new THREE.Mesh(new THREE.TorusGeometry(0.235, 0.035, 6, 20), mat(renk, 0.35, 0.6)); kusak.rotation.set(Math.PI / 2.6, 0, 0.7); kusak.position.y = 0.3; govde.add(kusak);
    if (seviye >= 5) { const tuy = new THREE.Mesh(new THREE.ConeGeometry(0.04, 0.34, 6), mat(0xc0362c)); tuy.position.set(0.12, 0.46, -0.04); tuy.rotation.z = -0.35; bas.add(tuy); }
  }

  private sirt(govde: THREE.Group, meslek: string, k2: boolean) {
    if (meslek === "toplayici") { const s = silindir(0.2, 0.15, 0.38, mat(0x9a7a45), 10); s.position.set(0, 0.3, -0.3); govde.add(s); }
    if (["demirci", "zirhci", "bronzusta", "darphaneci", "comlekci", "tasusta", "fabrikaci", "makinist"].includes(meslek)) { const onluk = new THREE.Mesh(new THREE.BoxGeometry(0.42, 0.52, 0.04), mat(0x4a3a2c, 1)); onluk.position.set(0, 0.0, 0.26); govde.add(onluk); }   // önlük
    if (["doktor", "ogretmen", "muhendis", "yazilimci"].includes(meslek)) { const onluk = new THREE.Mesh(new THREE.BoxGeometry(0.5, 0.62, 0.04), mat(0xf2f2f2, 1)); onluk.position.set(0, 0.02, 0.255); govde.add(onluk); }   // önlük/gömlek
    if (["yargic", "filozof", "sarraf", "banker", "bankaci"].includes(meslek)) { const cuppe = new THREE.Mesh(new THREE.BoxGeometry(0.58, 0.9, 0.06), mat(meslek === "yargic" ? 0x1c1c22 : 0x4a2c63, 0.9)); cuppe.position.set(0, -0.1, -0.24); govde.add(cuppe); }   // cüppe/pelerin
    if (meslek === "avci") { const p = new THREE.Mesh(new THREE.BoxGeometry(0.6, 0.55, 0.06), mat(0x5a3d26, 1)); p.position.set(0, 0.35, -0.24); p.rotation.x = 0.1; govde.add(p); }
    if (meslek === "sef") { const kep = new THREE.Mesh(new THREE.BoxGeometry(0.62, 0.7, 0.05), mat(0x5a3d26, 1)); kep.position.set(0, 0.28, -0.26); kep.rotation.x = 0.08; govde.add(kep); }
    if (meslek === "elci") { const el = new THREE.Mesh(new THREE.BoxGeometry(0.5, 0.55, 0.05), mat(0xe8dcc0)); el.position.set(0, 0.3, -0.25); govde.add(el); }
    if (meslek === "asker" && k2) { const p = new THREE.Mesh(new THREE.BoxGeometry(0.5, 0.5, 0.05), mat(0xc0362c)); p.position.set(0, 0.28, -0.25); govde.add(p); }
  }

  /** Her kare: seçilen animasyonu eklemlere uygular. */
  guncelle(t: number, mod: Mod, hiz = 1) {
    const d = this.d, p = t * 5.5 * hiz + this.faz;
    d.kalca.position.y = 0.95; d.govde.rotation.set(0, 0, 0); d.bas.rotation.set(0, 0, 0);
    for (const k of [d.kolS, d.kolR, d.bacS, d.bacR, d.kolSd, d.kolRd, d.bacSd, d.bacRd]) k.rotation.set(0, 0, 0);
    if (mod === "yuru") {
      const s = Math.sin(p);
      d.bacS.rotation.x = s * 0.75; d.bacR.rotation.x = -s * 0.75;
      d.bacSd.rotation.x = Math.max(0, -Math.sin(p + 1.2)) * 0.9; d.bacRd.rotation.x = Math.max(0, Math.sin(p + 1.2)) * 0.9;
      d.kolS.rotation.x = -s * 0.6; d.kolR.rotation.x = s * 0.6; d.kolSd.rotation.x = -0.25; d.kolRd.rotation.x = -0.25;
      d.kalca.position.y = 0.95 + Math.abs(Math.cos(p)) * 0.05; d.govde.rotation.y = s * 0.08; d.bas.rotation.y = -s * 0.05;
      if (this.meslek === "asker" || this.meslek === "avci") d.kolR.rotation.x = -0.5;
    } else if (mod === "calis" || mod === "talim") {
      const m = this.meslek, vur = Math.sin(t * 4.2 + this.faz);
      d.bacS.rotation.x = 0.2; d.bacR.rotation.x = -0.25;
      if (mod === "talim" || m === "asker" || m === "avci") {                     // mızrak savurma / hamle
        const it = Math.max(0, vur);
        d.kolR.rotation.x = -1.3 - it * 0.6; d.kolRd.rotation.x = -0.2; d.kolS.rotation.x = -0.9; d.kolS.rotation.z = 0.2; d.govde.rotation.y = -0.25 + it * 0.4;
        d.bacS.rotation.x = 0.35 + it * 0.3; d.bacR.rotation.x = -0.45;
      } else if (m === "sifaci" || m === "toplayici" || m === "ciftci") {                           // eğilip toplama
        const e = 0.55 + Math.sin(t * 1.8 + this.faz) * 0.25;
        d.govde.rotation.x = e; d.kolR.rotation.x = -e - 0.4; d.kolS.rotation.x = -e - 0.2; d.kolRd.rotation.x = -0.4; d.bas.rotation.x = -e * 0.6;
      } else if (m === "izci" || m === "sef" || m === "elci") {                   // etrafı gözlemek, konuşma hareketi
        d.bas.rotation.y = Math.sin(t * 1.3 + this.faz) * 0.9; d.kolR.rotation.x = -0.4;
      } else {                                                                    // balta, kazma, çekiç: iner kalkar
        const k = (vur + 1) / 2;
        d.kolR.rotation.x = -2.3 + k * 1.9; d.kolS.rotation.x = -2.0 + k * 1.7; d.kolRd.rotation.x = -0.3; d.govde.rotation.x = 0.1 + k * 0.35; d.kalca.position.y = 0.95 - k * 0.04;
      }
    } else {
      const n = Math.sin(t * 1.7 + this.faz);
      d.govde.scale.y = 1 + n * 0.008; d.kolS.rotation.x = n * 0.04; d.kolR.rotation.x = -n * 0.04; d.bas.rotation.y = Math.sin(t * 0.6 + this.faz) * 0.25;
      if (this.meslek === "asker") d.kolR.rotation.x = -0.15;
    }
  }
}

/** Uzaktan görünen çok hafif insan: gövde, bacak ve baş (3 parça, paylaşılan geometri ve malzeme). Kameraya yaklaşınca yerini ayrıntılı modele bırakır. */
const UZAK_GOVDE = new THREE.CapsuleGeometry(0.2, 0.55, 3, 8), UZAK_BACAK = new THREE.CapsuleGeometry(0.13, 0.5, 3, 6), UZAK_BAS = new THREE.SphereGeometry(0.17, 8, 6);
const uzakMat = new Map<number, THREE.MeshStandardMaterial>();
const uzakMalzeme = (c: number) => { let m = uzakMat.get(c); if (!m) { m = new THREE.MeshStandardMaterial({ color: c, roughness: 0.9 }); uzakMat.set(c, m); } return m; };
export class UzakInsan {
  readonly grup = new THREE.Group();
  private govde: THREE.Mesh; private bacak: THREE.Mesh; private faz = Math.random() * 6.28;
  constructor(ad: string, meslek: string, cag: string) {
    const h = ozet(ad), e = Number(cag.replace("cag", "")) || 1;
    this.bacak = new THREE.Mesh(UZAK_BACAK, uzakMalzeme(e === 1 || e === 2 || e === 3 || e === 5 ? TEN[h % TEN.length]! : 0x4b3d30)); this.bacak.scale.x = 1.45; this.bacak.position.y = 0.5;
    this.govde = new THREE.Mesh(UZAK_GOVDE, uzakMalzeme(GOMLEK[meslek] ?? 0x8a7a63)); this.govde.position.y = 1.18;
    const bas = new THREE.Mesh(UZAK_BAS, uzakMalzeme(TEN[h % TEN.length]!)); bas.position.y = 1.78;
    this.grup.add(this.bacak, this.govde, bas);
  }
  guncelle(t: number, mod: Mod, hiz = 1) {
    const yuru = mod === "yuru";
    const z = yuru ? Math.abs(Math.sin(t * 6 * hiz + this.faz)) * 0.07 : mod === "calis" || mod === "talim" ? Math.sin(t * 4 + this.faz) * 0.05 : 0;
    this.govde.position.y = 1.18 + z; this.grup.children[2]!.position.y = 1.78 + z;
    this.govde.rotation.x = mod === "calis" ? 0.25 + Math.sin(t * 4 + this.faz) * 0.15 : 0;
  }
}
