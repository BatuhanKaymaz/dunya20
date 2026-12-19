import { isYap, kesfet } from "@/app/actions/oda";
import { Form } from "@/app/_b/Form";
import type { Oda } from "./tipler";

const ISLER = [["avla", "🏹", "Avlan", "Yiyecek getirir, sürüyü azaltır"], ["topla", "🌿", "Topla", "Az ama güvenli yiyecek"],
  ["odun", "🪵", "Odun getir", "Kışı ısıtır"], ["barinak", "🛖", "Barınak kur", "Kalabalığı önler"],
  ["alet", "🪓", "Alet yap", "Keşif puanı kazandırır"], ["sifa", "🌱", "Şifa topla", "Hastalıktan korur"]] as const;
const KESIFLER = [["mizrak", "Taş uçlu mızrak", "Av +%30", null], ["ot", "Şifalı otlar", "Şifa güçlenir", null],
  ["comlek", "Çömlek", "Yiyecek bozulmaz", null], ["evcil", "Hayvan evcilleştirme", "Sürü hızlı toparlanır", "mizrak"],
  ["tarim", "Tarım", "Toplamadan tarlaya", "comlek"], ["kerpic", "Kerpiç ev", "Barınak +%50", "tarim"]] as const;

export function Isler({ oda }: { oda: Oda }) {
  const o = oda.oyun!;
  return (
    <section className="panel">
      <h2>Bugün ne yapacaksın?</h2>
      {o.ata ? <p className="bilgi">Bu yıl ata ruhusun. Gelecek yıl kabileye döneceksin.</p>
        : <p className="not">Kalan hakkın: {"●".repeat(o.hak)}{"○".repeat(5 - o.hak)} (24 saatte 5 iş)</p>}
      <Form eylem={isYap}>
        <input type="hidden" name="oda" value={oda.id} />
        <div className="isler">
          {ISLER.map(([k, simge, ad, not]) => (
            <button key={k} name="is" value={k} className="ikincil" disabled={o.ata || !o.hak}>
              <span className="simge">{simge}</span><b>{ad}</b><small>{not}</small>
            </button>
          ))}
        </div>
      </Form>
    </section>
  );
}

export function Kesifler({ oda }: { oda: Oda }) {
  const o = oda.oyun!;
  const secebilir = oda.yetkiler!.includes("anket_ac");
  return (
    <section className="panel">
      <h2>Keşif ağacı</h2>
      <p className="not">{secebilir ? "Puan yetince keşfi sen seçersin; önce anketle kabileye sorabilirsin." : "Keşfi şef ya da yetkili seçer."}</p>
      <ul className="liste agac">
        {KESIFLER.map(([k, ad, etki, kosul]) => {
          const var_ = o.kesifler.includes(k), kilit = !!kosul && !o.kesifler.includes(kosul);
          return (
            <li key={k} className={var_ ? "bulundu" : kilit ? "kilitli" : ""}>
              <span className="kim"><span>{var_ ? "✅" : kilit ? "🔒" : "✨"}</span><span>{ad}<br /><small>{etki}</small></span></span>
              {!var_ && (secebilir && !kilit && o.kesif >= o.bedeller[k]
                ? <Form eylem={kesfet}><input type="hidden" name="oda" value={oda.id} /><input type="hidden" name="kesif" value={k} /><button>Keşfet · {o.bedeller[k]}</button></Form>
                : <small>{o.bedeller[k]} puan</small>)}
            </li>
          );
        })}
      </ul>
    </section>
  );
}
