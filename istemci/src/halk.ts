import * as THREE from "three";
import { Insan, UzakInsan, type Mod } from "./insan";
import { GercekInsan, gercekInsanVar } from "./gercekinsan";

export type Uye = { ad: string; meslek: string; seviye?: number };
export type Calisan = { ad: string; gorev: string; meslek: string };
type Figur = { gizli?: boolean; ad: string; cag: string; basit: UzakInsan; gercek?: GercekInsan | Insan; yakin: boolean; insan: Insan | GercekInsan | UzakInsan; meslek: string; seviye: number; hedef: THREE.Vector3 | null; bekle: number; mod: Mod; aci: number; baktigi: [number, number] | null };

const MESLEK_BINA: Record<string, string> = { avci: "av_kulubesi", oduncu: "odunluk", sifaci: "sifaci_cadiri", tasusta: "tas_atolyesi", izci: "gozcu_kulesi", komutan: "kisla", insaatci: "ambar", toplayici: "ambar", asker: "kisla", ciftci: "ambar", comlekci: "ambar", dokumaci: "sifaci_cadiri", sef: "elcilik", elci: "elcilik" };
const BOY = 2.3;

/** Köydeki insanlar: her figür gerçek bir üyedir (NPC yok). Görevi olan kendi binasında çalışır, askerler devriye gezer, diğerleri meydanda dolaşır. */
export class Halk {
  readonly grup = new THREE.Group();
  private f = new Map<string, Figur>();
  private cag = "";
  /** Köyün büyüme çarpanı: meydanda dolaşma ve devriye alanı köyle birlikte genişler. */
  olcek = 1;
  constructor(private arsa: Record<string, [number, number]>) {}

  private yeniFigur(u: Uye, cag: string, i: number): Figur {
    const insan = new UzakInsan(u.ad, u.meslek, cag);                 // uzaktan çok hafif model (3 parça); kameraya yaklaşınca ayrıntılı insan modeli devreye girer
    insan.grup.scale.setScalar(BOY);
    const a = Math.random() * Math.PI * 2, r = 3 + Math.random() * 7;
    insan.grup.position.set(Math.cos(a) * r, 0, 11 + Math.sin(a) * r);
    this.grup.add(insan.grup);
    return { ad: u.ad, cag, basit: insan, yakin: false, insan, meslek: u.meslek, seviye: u.seviye ?? 1, hedef: null, bekle: Math.random() * 3, mod: "bekle", aci: (i / 6) * Math.PI * 2, baktigi: null };
  }

  /** Oyuncunun kendi figürünü gizler/gösterir (saha görevinde kendi karakterini yönetir); köydeki konumunu döndürür. */
  gizle(ad: string, gizle: boolean): { x: number; z: number } | null {
    const f = this.f.get(ad); if (!f) return null;
    f.gizli = gizle; f.insan.grup.visible = !gizle; return { x: f.insan.grup.position.x, z: f.insan.grup.position.z };
  }

  private sil(f: Figur) { this.grup.remove(f.insan.grup); }

  /** Üye listesi ve çalışanlar değişince çağrılır; figürleri ekler, çıkarır, görevlere yerleştirir. */
  esitle(uyeler: Uye[], calisanlar: Calisan[], cag: string) {
    if (cag !== this.cag) { this.f.forEach((f) => this.sil(f)); this.f.clear(); this.cag = cag; }
    const adlar = new Set(uyeler.map((u) => u.ad));
    for (const [ad, f] of this.f) if (!adlar.has(ad)) { this.sil(f); this.f.delete(ad); }
    uyeler.forEach((u, i) => {
      const var_ = this.f.get(u.ad);
      if (var_ && (var_.meslek !== u.meslek || var_.seviye !== (u.seviye ?? 1))) { this.sil(var_); this.f.delete(u.ad); }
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
      const a = Math.random() * Math.PI * 2, r = (4 + Math.random() * 24) * this.olcek;
      const x = Math.cos(a) * r, z = Math.sin(a) * r;
      if (Object.values(this.arsa).every(([bx, bz]) => Math.hypot(bx - x, bz - z) > 6.5)) { f.hedef = new THREE.Vector3(x, 0, z); return; }
    }
    f.hedef = new THREE.Vector3((Math.random() - 0.5) * 6, 0, 9.5 + (Math.random() - 0.3) * 3);
  }

  private kure = new THREE.Sphere();
  /** Kameraya bu mesafeden yakın figürler gerçek insan modeliyle, uzaktakiler hafif modelle çizilir (telefonda büyük kazanç). */
  yakinMesafe = 140;
  private mesafeDegis(f: Figur, yakin: boolean, u: { meslek: string; seviye: number }) {
    const eski = f.insan.grup;
    const yeni = yakin ? (f.gercek ??= gercekInsanVar() ? new GercekInsan(f.ad, u.meslek, f.cag, u.seviye) : new Insan(f.ad, u.meslek, f.cag, u.seviye)) : f.basit;
    yeni.grup.scale.setScalar(BOY); yeni.grup.position.copy(eski.position); yeni.grup.rotation.y = eski.rotation.y; yeni.grup.visible = eski.visible;
    this.grup.remove(eski); this.grup.add(yeni.grup); f.insan = yeni; f.yakin = yakin;
  }
  /** Her kare: figürleri yürütür; kameranın görmediği figürler gizlenir ve animasyonları ilerletilmez (telefonda büyük kazanç). */
  adim(dt: number, t: number, kamera?: THREE.Frustum, kamKonum?: THREE.Vector3) {
    for (const f of this.f.values()) {
      if (kamKonum) {
        const uz = kamKonum.distanceTo(f.insan.grup.position);
        if (!f.yakin && uz < this.yakinMesafe) this.mesafeDegis(f, true, f);
        else if (f.yakin && uz > this.yakinMesafe * 1.3) this.mesafeDegis(f, false, f);
      }
      const g = f.insan.grup;
      let hiz = 2.1, yurur = false;
      if (f.meslek === "asker" && !f.baktigi) {                                   // devriye: köyün çevresinde tur
        f.aci += (2.0 / 30) * dt;
        const hx = Math.cos(f.aci) * 44 * this.olcek, hz = Math.sin(f.aci) * 44 * this.olcek;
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
      const gor = !kamera || kamera.intersectsSphere(this.kure.set(g.position, 10));
      g.visible = gor && !f.gizli;
      if (gor) f.insan.guncelle(t, f.mod, yurur ? hiz / 2.1 : 1);
    }
  }

  private don(g: THREE.Object3D, hedef: number, dt: number) {
    let fark = hedef - g.rotation.y; fark = Math.atan2(Math.sin(fark), Math.cos(fark));
    g.rotation.y += fark * Math.min(1, dt * 8);
  }
}
