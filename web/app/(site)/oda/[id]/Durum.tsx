import type { Oda } from "./tipler";

export function Durum({ oda }: { oda: Oda }) {
  const o = oda.oyun!;
  const cag = o.kesifler.includes("tarim") && o.kesifler.includes("evcil") ? "Cilalı Taş Çağı" : "Yontma Taş Çağı";
  const kutu = [
    ["🍖", "Yiyecek", o.yiyecek, `yıl sonu ${o.ihtiyac} gerek`, o.yiyecek / Math.max(o.ihtiyac, 1)],
    ["🔥", "Odun", o.ates, `yıl sonu ${o.ates_ihtiyac} gerek`, o.ates / Math.max(o.ates_ihtiyac, 1)],
    ["🛖", "Barınak", o.barinak, `${o.kisi} kişi için`, o.barinak / Math.max(o.kisi, 1)],
    ["🙂", "Moral", o.moral, "100 üzerinden", o.moral / 70],
    ["🦣", "Sürü", `%${o.suru}`, "av hayvanları", o.suru / 100],
    ["🪨", "Keşif puanı", o.kesif, "keşiflere harcanır", 1],
  ] as const;
  return (
    <section className="panel">
      <div className="yilbasi">
        <h2>{o.yil}. yıl · {cag}</h2>
        <span className="not">Çubuk dolunca yıl kendiliğinden biter: {o.ilerleme}/{o.hedef} iş</span>
      </div>
      <div className="cubuk" role="progressbar" aria-valuemin={0} aria-valuemax={o.hedef} aria-valuenow={o.ilerleme} aria-label="Gelişim">
        <i style={{ width: `${(o.ilerleme / o.hedef) * 100}%` }} />
      </div>
      <div className="ozet">
        {kutu.map(([simge, ad, deger, not, oran]) => (
          <div key={ad} className={`gosterge${oran < 0.7 ? " az" : ""}`}>
            <span>{simge} {ad}</span><b>{deger}</b><small>{not}</small>
          </div>
        ))}
      </div>
    </section>
  );
}
