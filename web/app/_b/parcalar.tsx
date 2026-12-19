import { anketAc, anketKapat, anketSil, onayla, reddet } from "@/app/actions/islemler";
import { Form } from "./Form";
import type { Anket, Bekleyen } from "./veri";

export function Sonuclar({ a }: { a: Anket }) {
  const toplam = a.sonuclar!.reduce((x, y) => x + y, 0);
  const en = Math.max(...a.sonuclar!);
  return (
    <ul className="sonuc">
      {a.secenekler.map((s, i) => (
        <li key={s} className={toplam && a.sonuclar![i] === en ? "onde" : ""}>
          <span>{s}{a.benim_secim === i && " · senin oyun"}</span><span>{a.sonuclar![i]} oy</span>
          <i style={{ width: `${toplam ? (a.sonuclar![i] / toplam) * 100 : 0}%` }} />
        </li>
      ))}
    </ul>
  );
}
export function AnketAcFormu() {
  return (
    <Form eylem={anketAc}>
      <label>Soru<input name="soru" maxLength={200} required /></label>
      <label>Seçenekler (her satıra bir tane, 2–4)<textarea name="secenekler" rows={4} required /></label>
      <button>Anketi yayınla</button>
    </Form>
  );
}
export function AnketDugmeleri({ a, kapat, sil }: { a: Anket; kapat: boolean; sil?: boolean }) {
  return (
    <div className="sira">
      {kapat && a.acik && <Form eylem={anketKapat}><input type="hidden" name="anket" value={a.id} /><button>Kapat ve sonucu yayınla</button></Form>}
      {sil && <Form eylem={anketSil}><input type="hidden" name="anket" value={a.id} /><button className="ikincil">Sil</button></Form>}
    </div>
  );
}
export function OnayListesi({ liste }: { liste: Bekleyen[] }) {
  if (!liste.length) return <p className="not">Onay bekleyen yok.</p>;
  return (
    <ul className="liste">
      {liste.map((u) => (
        <li key={u.id}>
          <span>@{u.kullanici} <b>{u.dm_kodu}</b></span>
          <Form eylem={onayla}><input type="hidden" name="uye" value={u.id} /><button>Onayla</button></Form>
          <Form eylem={reddet}><input type="hidden" name="uye" value={u.id} /><button className="ikincil">Reddet</button></Form>
        </li>
      ))}
    </ul>
  );
}
