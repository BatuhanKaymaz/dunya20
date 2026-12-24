export type Cevap<T = any> = { ok: boolean; durum: number; veri: T };

async function iste<T>(yol: string, secenek: RequestInit): Promise<Cevap<T>> {
  const r = await fetch(yol, { credentials: "same-origin", ...secenek });
  let veri: any = null;
  try { veri = await r.json(); } catch { /* gövdesiz cevap */ }
  return { ok: r.ok, durum: r.status, veri };
}
export const al = <T = any>(yol: string) => iste<T>(yol, {});
export const gonder = <T = any>(yol: string, govde: unknown = {}) =>
  iste<T>(yol, { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(govde) });

export const MESLEKLER: Record<string, string> = {
  cirak: "Çırak", avci: "Avcı", toplayici: "Toplayıcı", oduncu: "Oduncu", insaatci: "İnşaatçı", sifaci: "Şifacı", tasusta: "Taş ustası", izci: "İzci", asker: "Asker", komutan: "Komutan", casus: "Casus", elci: "Elçi", sef: "Şef", ciftci: "Çiftçi", comlekci: "Çömlekçi", dokumaci: "Dokumacı",
  madenci: "Madenci", bronzusta: "Tunç ustası", tuccar: "Tüccar", katip: "Katip", denizci: "Denizci", demirci: "Demirci", zirhci: "Zırhçı", ciftlikci: "Çiftlik yöneticisi", vergici: "Vergi toplayıcı",
  mimar: "Mimar", yargic: "Yargıç", filozof: "Filozof", darphaneci: "Darphane ustası", loncaci: "Loncacı", sovalye: "Şövalye", sarraf: "Sarraf", vergimemuru: "Vergi memuru",
  fabrikaci: "Fabrika işçisi", makinist: "Makinist", muhendis: "Mühendis", banker: "Banker", gazeteci: "Gazeteci", ekonomist: "Ekonomist", bankaci: "Bankacı", borsaci: "Borsa uzmanı",
  girisimci: "Girişimci", muhasebeci: "Muhasebeci", yazilimci: "Yazılımcı", doktor: "Doktor", ogretmen: "Öğretmen", vergiuzmani: "Vergi uzmanı",
};
/** Kayıtta seçilebilen meslekler: herkes İlk Çağ'da başlar. */
export const ILK_CAG_MESLEKLERI = ["avci", "toplayici", "oduncu", "insaatci", "sifaci", "tasusta", "izci", "asker", "komutan", "elci"];
export type Uye = { ad: string; meslek: string; tercih: string | null; susturuldu: boolean; durum: string; sef: boolean };
export type Oda = { id: number; ad: string; sef: string | null; sefsiz: boolean; benSef: boolean; davetKodu: string | null; sinir: number; uyeler: Uye[]; kronik: { metin: string; zaman: string }[] };
