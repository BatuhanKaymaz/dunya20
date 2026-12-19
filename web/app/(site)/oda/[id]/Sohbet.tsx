import { mesajSil, mesajYaz, sikayetEt } from "@/app/actions/oda";
import { Form } from "@/app/_b/Form";
import { Avatar } from "@/app/_b/Avatar";
import type { Oda } from "./tipler";

export function Sohbet({ oda, ben }: { oda: Oda; ben: string }) {
  const silebilir = oda.yetkiler!.includes("mesaj_sil");
  return (
    <section className="panel">
      <h2>Ateş başı</h2>
      <ul className="mesajlar">
        {[...oda.mesajlar!].reverse().map((s) => !s.ad ? <li key={s.id} className="sistem">{s.metin}</li> : (
          <li key={s.id} className={s.ad === ben ? "benim" : ""}>
            <Avatar ad={s.ad} boy={34} />
            <div className="balon">
            <b>@{s.ad}</b><small>{new Date(s.zaman).toLocaleTimeString("tr-TR", { hour: "2-digit", minute: "2-digit", timeZone: "Europe/Istanbul" })}</small>
            <div>{s.metin ?? <i className="not">Mesaj silindi.</i>}</div>
            {s.metin && (
              <div className="sira kucuk">
                {silebilir && <Form eylem={mesajSil}><input type="hidden" name="mesaj" value={s.id} /><button className="ikincil">Sil</button></Form>}
                <details><summary><small>Şikâyet et</small></summary>
                  <Form eylem={sikayetEt}><input type="hidden" name="oda" value={oda.id} /><input type="hidden" name="mesaj" value={s.id} />
                    <label>Neden<input name="neden" required minLength={3} maxLength={300} /></label><button>Gönder</button></Form>
                </details>
              </div>
            )}
            </div>
          </li>
        ))}
        {!oda.mesajlar!.length && <li className="not">Henüz mesaj yok.</li>}
      </ul>
      <Form eylem={mesajYaz}>
        <input type="hidden" name="oda" value={oda.id} />
        <input name="metin" required maxLength={500} autoComplete="off" placeholder="Kabileye yaz…" aria-label="Mesaj" />
        <button>Gönder</button>
      </Form>
    </section>
  );
}
