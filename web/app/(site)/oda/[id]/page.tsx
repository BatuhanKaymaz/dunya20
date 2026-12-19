import Link from "next/link";
import { notFound, redirect } from "next/navigation";
import { odaKatil } from "@/app/actions/oda";
import { Form } from "@/app/_b/Form";
import { Yenile } from "@/app/_b/Yenile";
import { sunucuIstemci } from "@/lib/supabase/server";
import { Ayarlar } from "./Ayarlar";
import { Kabile } from "./Kabile";
import { Oyun } from "./Oyun";
import { Sohbet } from "./Sohbet";
import type { Oda } from "./tipler";

export default async function OdaSayfasi({ params, searchParams }: { params: Promise<{ id: string }>; searchParams: Promise<{ s?: string }> }) {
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
  const sekmeler = [["oyun", "Oyun"], ["sohbet", "Sohbet"], ["kabile", "Kabile"], ...(oda.sef_mi ? [["ayar", "⚙ Ayarlar"]] : [])];
  const istenen = (await searchParams).s;
  const secili = sekmeler.find(([k]) => k === istenen)?.[0] ?? "oyun";
  return (
    <>
      {secili !== "ayar" && <Yenile />}
      <h1><Link href="/">←</Link> {oda.ad}</h1>
      <nav className="sekmeler">
        {sekmeler.map(([k, t]) => <Link key={k} href={`?s=${k}`} aria-current={k === secili ? "page" : undefined}>{t}</Link>)}
      </nav>
      {secili === "oyun" && <Oyun oda={oda} />}
      {secili === "sohbet" && <Sohbet oda={oda} />}
      {secili === "kabile" && <Kabile oda={oda} />}
      {secili === "ayar" && <Ayarlar oda={oda} />}
    </>
  );
}
