import Link from "next/link";
import { notFound, redirect } from "next/navigation";
import { odaKatil } from "@/app/actions/oda";
import { Form } from "@/app/_b/Form";
import { Yenile } from "@/app/_b/Yenile";
import { NasilOynanir } from "@/app/_b/nasil";
import { Durum } from "./Durum";
import { cagBul, CAGLAR } from "@/lib/cag";
import { Isler, Kesifler } from "./Isler";
import { Sahne } from "@/app/_b/Sahne";
import { sunucuIstemci } from "@/lib/supabase/server";
import { Ayarlar } from "./Ayarlar";
import { Kabile } from "./Kabile";
import { Oyun } from "./Oyun";
import { Ses } from "./Ses";
import { Sohbet } from "./Sohbet";
import type { Oda } from "./tipler";

export default async function OdaSayfasi({ params, searchParams }: { params: Promise<{ id: string }>; searchParams: Promise<{ cag?: string }> }) {
  const id = Number((await params).id);
  if (!Number.isSafeInteger(id)) notFound();
  const sb = await sunucuIstemci();
  if (!(await sb.auth.getUser()).data.user) redirect("/giris");
  const oda = (await sb.rpc("oda", { p_oda: id })).data as Oda | null;
  if (!oda) notFound();

  if (!oda.uyeler) {
    return (
      <section className="panel dar">
        <Yenile saniye={8} />
        <h1>{oda.ad}</h1>
        <p>Şef @{oda.sef} · {oda.uye_sayisi} kişi</p>
        {oda.durum === "bekliyor" ? <p className="bilgi">Katılma isteğin şefe iletildi. Onaylanınca oda açılacak.</p>
          : oda.durum === "cikarildi" ? <p className="hata">Bu odadan çıkarıldın.</p>
          : <Form eylem={odaKatil}><input type="hidden" name="oda" value={oda.id} /><button>Odaya katıl</button></Form>}
      </section>
    );
  }
  const ben = ((await sb.rpc("ben")).data as { kullanici: string }[] | null)?.[0]?.kullanici ?? "";
  const onizle = process.env.CAG_ONIZLE === "1";
  const cag = cagBul(oda.oyun?.kesifler, onizle ? (await searchParams).cag : undefined);
  return (
    <div className="oda" data-cag={cag} style={{ display: "grid", gap: 18 }}>
      <Yenile />
      <section className="vitrin alcak">
        <Sahne cag={cag} uyeler={oda.uyeler.map((u) => u.ad)} yanik={oda.basladi} barinak={oda.oyun?.barinak} tarla={oda.oyun?.kesifler.includes("tarim")} />
        <Link href="/" className="geri">← Odalar</Link>
        <div className="yazi">
          <h1>{oda.ad}</h1>
          <div className="rozetler">
            <span className="rozet">⭐ @{oda.sef}</span>
            <span className="rozet">{CAGLAR[cag]}</span>
            <span className="rozet canli">{oda.uye_sayisi} kişi</span>
            <span className="rozet">{oda.basladi ? "🔥 Oyun başladı" : "Kabile toplanıyor"}</span>
          </div>
        </div>
      </section>
      {onizle && (
        <nav className="onizle" aria-label="Çağ görünümünü önizle">
          <span className="not">Görünüm önizleme:</span>
          {Object.entries(CAGLAR).map(([k, ad]) => <Link key={k} href={`?cag=${k}`} aria-current={k === cag ? "true" : undefined}>{ad}</Link>)}
        </nav>
      )}
      {oda.oyun && <Durum oda={oda} cag={cag} />}
      <div className="sutunlar">
        <div className="sutun">
          {oda.oyun && <Isler oda={oda} />}
          <Oyun oda={oda} />
        </div>
        <div className="sutun"><Ses oda={oda.id} /><Sohbet oda={oda} ben={ben} />{!oda.oyun && <NasilOynanir />}</div>
        <div className="sutun">
          {oda.oyun && (
            <section className="panel">
              <h2>Yıl raporu</h2>
              {oda.oyun.rapor.length ? <ul className="rapor">{oda.oyun.rapor.map((x) => <li key={x}>{x}</li>)}</ul>
                : <p className="not">İlk yıl sürüyor. Rapor, yıl bitince burada görünecek.</p>}
            </section>
          )}
          <Kabile oda={oda} />
          {oda.sef_mi && <details className="panel"><summary>⚙ Yetkiler ve oda ayarları</summary><div className="sutun"><Ayarlar oda={oda} /></div></details>}
        </div>
      </div>
      {oda.oyun && <Kesifler oda={oda} />}
    </div>
  );
}
