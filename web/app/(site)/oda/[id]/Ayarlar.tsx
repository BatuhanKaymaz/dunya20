import { grupKaydet, grupSil, grupUyeligi, odaAyarla, odaSil, sefDevret } from "@/app/actions/oda";
import { Form } from "@/app/_b/Form";
import type { Grup, Oda } from "./tipler";

const YETKILER = [["anket_ac", "Anket açma"], ["anket_kapat", "Anket kapatma"], ["uye_kabul", "Üye kabul etme"],
  ["mesaj_sil", "Mesaj silme"], ["sustur", "Susturma"], ["cikar", "Odadan çıkarma"]] as const;

function GrupAlanlari({ g }: { g?: Grup }) {
  return (
    <>
      {g && <input type="hidden" name="grup" value={g.id} />}
      <label>Grup adı<input name="ad" required maxLength={40} defaultValue={g?.ad} placeholder="Yardımcı" /></label>
      {YETKILER.map(([k, t]) => <label key={k} className="satir"><input type="checkbox" name={k} defaultChecked={g?.[k]} /> {t}</label>)}
    </>
  );
}

export function Ayarlar({ oda }: { oda: Oda }) {
  const digerleri = oda.uyeler!.filter((u) => !u.sef);
  const gizli = <input type="hidden" name="oda" value={oda.id} />;
  return (
    <>
      <section className="panel">
        <h2>Yetki grupları</h2>
        {oda.gruplar!.map((g) => (
          <details key={g.id} className="kutu">
            <summary>{g.ad} · {digerleri.filter((u) => u.gruplar.includes(g.id)).length} kişi</summary>
            <Form eylem={grupKaydet}>{gizli}<GrupAlanlari g={g} /><button>Kaydet</button></Form>
            <ul className="liste">
              {digerleri.map((u) => {
                const var_ = u.gruplar.includes(g.id);
                return (
                  <li key={u.id}>
                    <span>@{u.ad}</span>
                    <Form eylem={grupUyeligi}>{gizli}<input type="hidden" name="grup" value={g.id} /><input type="hidden" name="uye" value={u.id} />
                      <input type="hidden" name="uyede" value={var_ ? "0" : "1"} /><button className={var_ ? "ikincil" : ""}>{var_ ? "Yetkiyi al" : "Yetki ver"}</button></Form>
                  </li>
                );
              })}
              {!digerleri.length && <li className="not">Odada senden başka üye yok.</li>}
            </ul>
            <Form eylem={grupSil}>{gizli}<input type="hidden" name="grup" value={g.id} /><button className="ikincil">Grubu sil</button></Form>
          </details>
        ))}
        <details className="kutu" open={!oda.gruplar!.length}>
          <summary>Yeni grup</summary>
          <Form eylem={grupKaydet}>{gizli}<GrupAlanlari /><button>Grup oluştur</button></Form>
        </details>
      </section>
      <section className="panel">
        <h2>Oda ayarları</h2>
        <Form eylem={odaAyarla}>
          {gizli}
          <label>Oda adı<input name="ad" required minLength={3} maxLength={40} defaultValue={oda.ad} /></label>
          <label className="satir"><input type="checkbox" name="davetli" defaultChecked={oda.davetli} /> Davetli oda</label>
          <label className="satir"><input type="checkbox" name="onayli" defaultChecked={oda.onayli_giris} /> Katılanları onayla</label>
          <button>Kaydet</button>
        </Form>
      </section>
      {digerleri.length > 0 && (
        <details className="panel">
          <summary>Şefliği devret</summary>
          <Form eylem={sefDevret}>
            {gizli}
            <label>Yeni şef<select name="uye">{digerleri.map((u) => <option key={u.id} value={u.id}>@{u.ad}</option>)}</select></label>
            <label className="satir"><input type="checkbox" name="eminim" /> Şefliği bırakıyorum</label>
            <button>Devret</button>
          </Form>
        </details>
      )}
      <details className="panel">
        <summary>Odayı sil</summary>
        <Form eylem={odaSil}>{gizli}<label className="satir"><input type="checkbox" name="eminim" /> Oda, sohbet ve anketler kalıcı olarak silinsin</label><button>Odayı sil</button></Form>
      </details>
    </>
  );
}
