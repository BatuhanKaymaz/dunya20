import Link from "next/link";
import { davetleKatil, odaKatil, odaKur } from "@/app/actions/oda";
import { Form } from "@/app/_b/Form";
import { sunucuIstemci } from "@/lib/supabase/server";

type Satir = { id: number; ad: string; sef: string; uye_sayisi: number; davetli: boolean; durum: string | null };

export default async function AnaSayfa({ searchParams }: { searchParams: Promise<{ kod?: string }> }) {
  const { kod } = await searchParams;
  const sb = await sunucuIstemci();
  const [ben, site, odalar] = await Promise.all([sb.rpc("ben"), sb.rpc("site"), sb.rpc("oda_listesi")]);
  if (site.error) throw new Error(site.error.message);
  const uye = (ben.data as { engelli: boolean }[] | null)?.[0];
  const metin = (site.data as { karsilama: string; duyuru: string; kurallar: string }[])[0];
  const liste = (odalar.data ?? []) as Satir[];
  return (
    <>
      <section className="kahraman">
        <h1>Kendi <b>kabileni</b> kur</h1>
        <p className="not">{metin.karsilama}</p>
      </section>
      {metin.duyuru && <section className="uyari"><b>Duyuru:</b> {metin.duyuru}</section>}
      {uye?.engelli && <section className="uyari">Hesabın site yöneticisi tarafından engellendi.</section>}

      {uye && !uye.engelli && (
        <div className="ikili">
          <section className="panel">
            <h2>Oda kur</h2>
            <Form eylem={odaKur}>
              <label>Oda adı<input name="ad" required minLength={3} maxLength={40} placeholder="Mağara Halkı" /></label>
              <label className="satir"><input type="checkbox" name="davetli" /> Davetli oda (listede görünmez)</label>
              <label className="satir"><input type="checkbox" name="onayli" /> Katılanları ben onaylayayım</label>
              <button>Odayı kur, şef ol</button>
            </Form>
          </section>
          <section className="panel">
            <h2>Davet koduyla katıl</h2>
            <Form eylem={davetleKatil}>
              <label>Davet kodu<input name="kod" required defaultValue={kod} autoCapitalize="characters" /></label>
              <button>Katıl</button>
            </Form>
          </section>
        </div>
      )}
      {!uye && <section className="panel dar"><p>Oda kurmak ya da katılmak için <Link href="/kayit">kayıt ol</Link>.</p></section>}

      <section className="panel">
        <h2>Odalar</h2>
        <ul className="liste">
          {liste.map((o) => (
            <li key={o.id}>
              <span><b>{o.ad}</b> <small>şef @{o.sef} · {o.uye_sayisi} kişi{o.davetli && " · davetli"}</small></span>
              {o.durum ? <Link href={`/oda/${o.id}`} className="dugme">{o.durum === "bekliyor" ? "Onay bekliyor" : "Odaya gir"}</Link>
                : uye && !uye.engelli ? <Form eylem={odaKatil}><input type="hidden" name="oda" value={o.id} /><button>Katıl</button></Form> : null}
            </li>
          ))}
          {!liste.length && <li className="not">Henüz oda yok. İlkini sen kur.</li>}
        </ul>
      </section>
      <details className="panel"><summary>Oda kuralları</summary><p className="cok">{metin.kurallar}</p></details>
    </>
  );
}
