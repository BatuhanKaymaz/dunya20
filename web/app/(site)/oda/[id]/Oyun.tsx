import { anketAc, anketKapat, oyunuBaslat, oyVer } from "@/app/actions/oda";
import { Form } from "@/app/_b/Form";
import type { Anket, Oda } from "./tipler";

function Sonuclar({ a }: { a: Anket }) {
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

export function Oyun({ oda }: { oda: Oda }) {
  const yetki = (y: string) => oda.yetkiler!.includes(y);
  const acik = oda.anketler!.find((a) => a.acik);
  const kapali = oda.anketler!.filter((a) => !a.acik);
  return (
    <>
      {!oda.basladi && (
        <section className="uyari">
          <h2>Kabile toplanıyor: {oda.uye_sayisi} kişi</h2>
          {oda.sef_mi ? <Form eylem={oyunuBaslat}><input type="hidden" name="oda" value={oda.id} /><button>Oyunu başlat</button></Form>
            : <p className="not">Şef @{oda.sef} oyunu başlatacak.</p>}
        </section>
      )}
      <section className="kart">
        {!acik ? <><h2>Şu an açık anket yok</h2><p>Yeni anket açılınca burada görünecek.</p></> : (
          <>
            <p className="etiket">Açık anket</p>
            <h2>{acik.soru}</h2>
            {acik.sonuclar ? <Sonuclar a={acik} /> : (
              <Form eylem={oyVer}>
                <input type="hidden" name="anket" value={acik.id} />
                <div className="secim">{acik.secenekler.map((s, i) => <button key={s} name="secim" value={i}>{s}</button>)}</div>
              </Form>
            )}
            {yetki("anket_kapat") && <Form eylem={anketKapat}><input type="hidden" name="oda" value={oda.id} /><input type="hidden" name="anket" value={acik.id} /><button className="ikincil">Anketi kapat</button></Form>}
          </>
        )}
      </section>
      {yetki("anket_ac") && acik && <p className="not">Yeni anket açmak için önce açık anket kapatılmalı.</p>}
      {yetki("anket_ac") && !acik && (
        <section className="panel">
          <h2>Anket aç</h2>
          <Form eylem={anketAc}>
            <input type="hidden" name="oda" value={oda.id} />
            <label>Soru<input name="soru" maxLength={200} required /></label>
            <label>Seçenekler (her satıra bir tane, 2–4)<textarea name="secenekler" rows={4} required /></label>
            <button>Anketi yayınla</button>
          </Form>
        </section>
      )}
      {kapali.length > 0 && (
        <section className="panel"><h2>Sonuçlar</h2>{kapali.map((a) => <div key={a.id}><h3>{a.soru}</h3><Sonuclar a={a} /></div>)}</section>
      )}
    </>
  );
}
