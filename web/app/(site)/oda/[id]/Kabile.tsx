import { odaAyril, sikayetEt, sustur, uyeCikar, uyeKabul } from "@/app/actions/oda";
import { Form } from "@/app/_b/Form";
import { Avatar } from "@/app/_b/Avatar";
import type { Oda } from "./tipler";

export function Kabile({ oda }: { oda: Oda }) {
  const yetki = (y: string) => oda.yetkiler!.includes(y);
  return (
    <>
      {oda.davet_kodu && (
        <section className="panel">
          <h2>Davet kodu</h2>
          <p className="kod">{oda.davet_kodu}</p>
          <p className="not">Arkadaşların ana sayfadaki “Davet koduyla katıl” kutusuna yazsın.</p>
        </section>
      )}
      {oda.bekleyenler && oda.bekleyenler.length > 0 && (
        <section className="panel">
          <h2>Katılmak isteyenler</h2>
          <ul className="liste">
            {oda.bekleyenler.map((u) => (
              <li key={u.id}>
                <span className="kim"><Avatar ad={u.ad} />@{u.ad}</span>
                {["1", "0"].map((k) => (
                  <Form key={k} eylem={uyeKabul}><input type="hidden" name="oda" value={oda.id} /><input type="hidden" name="uye" value={u.id} />
                    <input type="hidden" name="kabul" value={k} /><button className={k === "1" ? "" : "ikincil"}>{k === "1" ? "Kabul et" : "Reddet"}</button></Form>
                ))}
              </li>
            ))}
          </ul>
        </section>
      )}
      <section className="panel">
        <h2>Üyeler ({oda.uye_sayisi})</h2>
        <ul className="liste">
          {oda.uyeler!.map((u) => {
            // Şefe kimse, yetkili birine yalnızca şef işlem yapabilir (veritabanı da reddeder).
            const dokunulur = !u.sef && (oda.sef_mi || !u.gruplar.length);
            return (
              <li key={u.id}>
                <span className="kim"><Avatar ad={u.ad} />@{u.ad} <small>{u.sef ? "⭐ şef" : u.gruplar.length ? "yetkili" : ""}{u.susturuldu && " · susturuldu"}</small></span>
                {dokunulur && yetki("sustur") && (
                  <Form eylem={sustur}><input type="hidden" name="oda" value={oda.id} /><input type="hidden" name="uye" value={u.id} />
                    <input type="hidden" name="sustur" value={u.susturuldu ? "0" : "1"} /><button className="ikincil">{u.susturuldu ? "Sesini aç" : "Sustur"}</button></Form>
                )}
                {dokunulur && yetki("cikar") && (
                  <Form eylem={uyeCikar}><input type="hidden" name="oda" value={oda.id} /><input type="hidden" name="uye" value={u.id} /><button className="ikincil">Çıkar</button></Form>
                )}
              </li>
            );
          })}
        </ul>
      </section>
      <details className="panel">
        <summary>Bu odayı şikâyet et</summary>
        <Form eylem={sikayetEt}><input type="hidden" name="oda" value={oda.id} /><label>Neden<input name="neden" required minLength={3} maxLength={300} /></label><button>Gönder</button></Form>
      </details>
      {!oda.sef_mi && <Form eylem={odaAyril}><input type="hidden" name="oda" value={oda.id} /><button className="ikincil">Odadan ayrıl</button></Form>}
    </>
  );
}
