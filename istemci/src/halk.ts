import * as THREE from "three";
import { CSS2DObject } from "three/addons/renderers/CSS2DRenderer.js";
import { Insan, type Mod } from "./insan";

export type Uye = { ad: string; meslek: string };
export type Calisan = { ad: string; gorev: string; meslek: string };
type Figur = { insan: Insan; meslek: string; hedef: THREE.Vector3 | null; bekle: number; mod: Mod; aci: number; baktigi: [number, number] | null };

const MESLEK_BINA: Record<string, string> = { avci: "av_kulubesi", oduncu: "odunluk", sifaci: "sifaci_cadiri", tasusta: "tas_atolyesi", izci: "gozcu_kulesi", insaatci: "ambar", toplayici: "ambar", asker: "kisla", ciftci: "ambar", comlekci: "ambar", dokumaci: "sifaci_cadiri", sef: "elcilik", elci: "elcilik" };
const BOY = 1.5;

/** Köydeki insanlar: her figür gerçek bir üyedir (NPC yok). Görevi olan kendi binasında çalışır, askerler devriye gezer, diğerleri meydanda dolaşır. */
export class Halk {
  readonly grup = new THREE.Group();
  private f = new Map<string, Figur>();
  private cag = "";
  constructor(private arsa: Record<string, [number, number]>) {}

  private yeniFigur(u: Uye, cag: string, i: number): Figur {
    const insan = new Insan(u.ad, u.meslek, cag);
    insan.grup.scale.setScalar(BOY);
    const a = Math.random() * Math.PI * 2, r = 4.5 + Math.random() * 8;
    insan.grup.position.set(Math.cos(a) * r, 0, Math.sin(a) * r);
    const el = document.createElement("div"); el.className = "etiket3d isci"; el.textContent = u.ad;
    const et = new CSS2DObject(el); et.position.set(0, 2.15, 0); insan.grup.add(et);
    this.grup.add(insan.grup);
    return { insan, meslek: u.meslek, hedef: null, bekle: Math.random() * 3, mod: "bekle", aci: (i / 6) * Math.PI * 2, baktigi: null };
  }

  private sil(f: Figur) { f.insan.grup.traverse((o) => { if (o instanceof CSS2DObject) o.element.remove(); }); this.grup.remove(f.insan.grup); }

  /** Üye listesi ve çalışanlar değişince çağrılır; figürleri ekler, çıkarır, görevlere yerleştirir. */
  esitle(uyeler: Uye[], calisanlar: Calisan[], cag: string) {
    if (cag !== this.cag) { this.f.forEach((f) => this.sil(f)); this.f.clear(); this.cag = cag; }
    const adlar = new Set(uyeler.map((u) => u.ad));
    for (const [ad, f] of this.f) if (!adlar.has(ad)) { this.sil(f); this.f.delete(ad); }
    uyeler.forEach((u, i) => {
      const var_ = this.f.get(u.ad);
      if (var_ && var_.meslek !== u.meslek) { this.sil(var_); this.f.delete(u.ad); }
      if (!this.f.has(u.ad)) this.f.set(u.ad, this.yeniFigur(u, cag, i));
    });
    // çalışanlar: kendi binalarının önündeki yere gider
    const sayac = new Map<string, number>();
    for (const f of this.f.values()) { f.hedef = null; f.baktigi = null; }
    for (const c of calisanlar) {
      const f = this.f.get(c.ad); if (!f) continue;
      const bina = MESLEK_BINA[c.meslek] ?? "ambar", [bx, bz] = this.arsa[bina]!;
      const n = sayac.get(bina) ?? 0; sayac.set(bina, n + 1);
      const uz = Math.hypot(bx, bz) || 1, ix = -bx / uz, iz = -bz / uz;          // merkeze doğru
      const mesafe = bina === "kisla" ? 7 : 5.4, yan = (n - 1) * 1.9 * (n % 2 ? 1 : -1);
      f.hedef = new THREE.Vector3(bx + ix * mesafe - iz * yan, 0, bz + iz * mesafe + ix * yan);
      f.baktigi = bina === "kisla" ? [bx + ix * mesafe + ix * 8, bz + iz * mesafe + iz * 8] : [bx, bz];
      f.mod = "calis";
    }
  }

  private yenisiniSec(f: Figur) {
    if (f.meslek === "sef") { f.hedef = new THREE.Vector3((Math.random() - 0.5) * 8, 0, 4.5 + Math.random() * 2); return; }   // şef ortadaki mağarasının önünde dolaşır
    for (let i = 0; i < 12; i++) {
      const a = Math.random() * Math.PI * 2, r = 3.6 + Math.random() * 9;
      const x = Math.cos(a) * r, z = Math.sin(a) * r;
      if (Object.values(this.arsa).every(([bx, bz]) => Math.hypot(bx - x, bz - z) > 6.5)) { f.hedef = new THREE.Vector3(x, 0, z); return; }
    }
    f.hedef = new THREE.Vector3((Math.random() - 0.5) * 6, 0, 9.5 + (Math.random() - 0.3) * 3);
  }

  adim(dt: number, t: number) {
    for (const f of this.f.values()) {
      const g = f.insan.grup;
      let hiz = 2.1, yurur = false;
      if (f.meslek === "asker" && !f.baktigi) {                                   // devriye: köyün çevresinde tur
        f.aci += (2.0 / 21) * dt;
        const hx = Math.cos(f.aci) * 21, hz = Math.sin(f.aci) * 21;
        const dx = hx - g.position.x, dz = hz - g.position.z, d = Math.hypot(dx, dz);
        if (d > 0.01) { g.position.x += (dx / d) * Math.min(d, 3.4 * dt); g.position.z += (dz / d) * Math.min(d, 3.4 * dt); this.don(g, Math.atan2(dx, dz), dt); }
        yurur = true; f.mod = "yuru";
      } else if (f.hedef) {
        hiz = f.baktigi ? 3.4 : 2.1;
        const dx = f.hedef.x - g.position.x, dz = f.hedef.z - g.position.z, d = Math.hypot(dx, dz);
        if (d > 0.25) { g.position.x += (dx / d) * hiz * dt; g.position.z += (dz / d) * hiz * dt; this.don(g, Math.atan2(dx, dz), dt); yurur = true; }
        else if (f.baktigi) { this.don(g, Math.atan2(f.baktigi[0] - g.position.x, f.baktigi[1] - g.position.z), dt); }
        else { f.hedef = null; f.bekle = 1.5 + Math.random() * 4; }
        f.mod = yurur ? "yuru" : f.baktigi ? (f.meslek === "asker" ? "talim" : "calis") : "bekle";
      } else {
        f.bekle -= dt; f.mod = "bekle";
        if (f.bekle <= 0) this.yenisiniSec(f);
      }
      f.insan.guncelle(t, f.mod, yurur ? hiz / 2.1 : 1);
    }
  }

  private don(g: THREE.Object3D, hedef: number, dt: number) {
    let fark = hedef - g.rotation.y; fark = Math.atan2(Math.sin(fark), Math.cos(fark));
    g.rotation.y += fark * Math.min(1, dt * 8);
  }
}
