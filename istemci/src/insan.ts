import * as THREE from "three";

/** Kodla üretilmiş, eklemli 3B insan. Kol ve bacaklar menteşelidir; yürür, çalışır, talim yapar. Kişiye özgü yüz ve saç rengi kullanıcı adından gelir. */
export type Mod = "bekle" | "yuru" | "calis" | "talim";

const TEN = [0xf0c9a0, 0xe0b48a, 0xd9a477, 0xc98b5e, 0xb97a4f, 0x8a5a3c];
const SAC = [0x2b1a12, 0x3b2a20, 0x4a3a2a, 0x7a2e1a, 0xc2562e, 0xd8d2c8, 0x111111];
const GOMLEK: Record<string, number> = { avci: 0x8a5a33, toplayici: 0x6f8f3f, oduncu: 0x9a4a2e, insaatci: 0xc79a3a, sifaci: 0x3f8f86, tasusta: 0x6e7480, izci: 0x6a4a8f, asker: 0x7a2c25, komutan: 0x5a1f1a, cirak: 0x8a7a63, ciftci: 0x5f8a3a, comlekci: 0xa8583a, dokumaci: 0x8a6fb0, sef: 0x7a3f1d, elci: 0x2f5f9a };
const ozet = (s: string) => { let h = 2166136261; for (const c of s) { h ^= c.charCodeAt(0); h = Math.imul(h, 16777619); } return h >>> 0; };
const mat = (c: number, r = 0.85, m = 0) => new THREE.MeshStandardMaterial({ color: c, roughness: r, metalness: m });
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
function alet(meslek: string, k2: boolean): THREE.Object3D {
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
    const h = ozet(ad), k2 = cag !== "cag1";
    const ten = mat(TEN[h % TEN.length]!), sac = mat(SAC[(h >>> 5) % SAC.length]!, 0.9);
    const gomlek = mat(GOMLEK[meslek] ?? (0x707070 + (ozet(meslek) % 0x80) * 0x010203)), pantolon = mat(k2 ? 0x4a3d33 : 0x6b4a2a, 0.95), kemer = mat(0x3a2a1c);
    const kalca = pivot(0, 0.95, 0), govde = pivot(0, 0.02, 0), bas = pivot(0, 0.72, 0);
    const d = { kalca, govde, bas, kolS: pivot(-0.3, 0.6, 0), kolSd: pivot(0, -0.34, 0), kolR: pivot(0.3, 0.6, 0), kolRd: pivot(0, -0.34, 0), bacS: pivot(-0.12, 0, 0), bacSd: pivot(0, -0.42, 0), bacR: pivot(0.12, 0, 0), bacRd: pivot(0, -0.42, 0) };
    this.d = d;
    this.grup.add(kalca); kalca.add(govde);
    // gövde: tunik, kemer, omuzlar
    const tunik = silindir(0.2, 0.25, k2 ? 0.62 : 0.5, gomlek, 14); tunik.position.y = k2 ? 0.28 : 0.3; govde.add(tunik);
    const omuz = kapsul(0.16, 0.34, gomlek); omuz.rotation.z = Math.PI / 2; omuz.position.y = 0.58; govde.add(omuz);
    const kmr = silindir(0.255, 0.255, 0.07, kemer, 14); kmr.position.y = 0.04; govde.add(kmr);
    if (!k2) { const kurk = new THREE.Mesh(new THREE.TorusGeometry(0.21, 0.07, 8, 16), mat(0x5a3d26, 1)); kurk.rotation.x = Math.PI / 2; kurk.position.y = 0.62; govde.add(kurk); }
    // baş
    bas.position.set(0, 0.72, 0); govde.add(bas);
    const kafa = new THREE.Mesh(new THREE.SphereGeometry(0.18, 16, 12), ten); kafa.position.y = 0.2; bas.add(kafa);
    const burun = new THREE.Mesh(new THREE.SphereGeometry(0.035, 8, 6), ten); burun.position.set(0, 0.19, 0.18); bas.add(burun);
    for (const x of [-0.065, 0.065]) { const g = new THREE.Mesh(new THREE.SphereGeometry(0.022, 8, 6), mat(0x1c2a2c)); g.position.set(x, 0.23, 0.16); bas.add(g); }
    const saclar = new THREE.Mesh(new THREE.SphereGeometry(0.19, 16, 10, 0, Math.PI * 2, 0, Math.PI * 0.55), sac); saclar.position.y = 0.21; saclar.rotation.x = -0.25; bas.add(saclar);
    if ((h >>> 9) % 3 === 0) { const sakal = new THREE.Mesh(new THREE.SphereGeometry(0.14, 10, 8, 0, Math.PI * 2, Math.PI * 0.5, Math.PI * 0.5), sac); sakal.position.set(0, 0.17, 0.05); bas.add(sakal); }
    this.baslik(bas, meslek, k2);
    // kollar
    for (const [omuzP, dirsek, sol] of [[d.kolS, d.kolSd, true], [d.kolR, d.kolRd, false]] as const) {
      govde.add(omuzP);
      const ust = kapsul(0.07, 0.26, k2 ? gomlek : ten); ust.position.y = -0.17; omuzP.add(ust);
      omuzP.add(dirsek); dirsek.position.y = -0.36;
      const alt = kapsul(0.06, 0.24, ten); alt.position.y = -0.15; dirsek.add(alt);
      const el = new THREE.Mesh(new THREE.SphereGeometry(0.07, 8, 6), ten); el.position.y = -0.31; dirsek.add(el);
      if (sol && meslek === "asker") { const kalkan = silindir(0.36, 0.36, 0.06, mat(k2 ? 0x8a2c25 : 0x6b4a2a, 0.8), 18); kalkan.rotation.x = Math.PI / 2; kalkan.position.set(-0.08, -0.22, 0.12); dirsek.add(kalkan); const kb = new THREE.Mesh(new THREE.SphereGeometry(0.08, 10, 8), mat(0xb8bcc6, 0.4, 0.6)); kb.position.set(-0.08, -0.22, 0.17); dirsek.add(kb); }
      if (!sol) { const a = alet(meslek, k2); a.position.set(0, -0.3, 0); a.rotation.x = Math.PI / 2; dirsek.add(a); }
    }
    // bacaklar
    for (const [kalcaP, diz] of [[d.bacS, d.bacSd], [d.bacR, d.bacRd]] as const) {
      kalca.add(kalcaP);
      const uyluk = kapsul(0.095, 0.3, pantolon); uyluk.position.y = -0.22; kalcaP.add(uyluk);
      kalcaP.add(diz); diz.position.y = -0.44;
      const baldir = kapsul(0.08, 0.3, pantolon); baldir.position.y = -0.22; diz.add(baldir);
      const ayak = kutu(0.13, 0.08, 0.26, mat(0x3a2a1c)); ayak.position.set(0, -0.44, 0.05); diz.add(ayak);
    }
    this.sirt(govde, meslek, k2);
    this.rozet(govde, bas, seviye);
    golge(this.grup);
  }

  private baslik(bas: THREE.Group, meslek: string, k2: boolean) {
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
