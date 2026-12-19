import Link from "next/link";
import { cikisYap } from "@/app/actions/hesap";
import { engelle, odaKapat, sikayetCoz, siteKaydet } from "@/app/actions/oda";
import { Form } from "@/app/_b/Form";
import { GirisFormu } from "@/app/_b/GirisFormu";
import { sunucuIstemci } from "@/lib/supabase/server";

export const dynamic = "force-dynamic";

type Sikayet = { id: number; oda_id: number; oda_adi: string; eden: string | null; neden: string; mesaj: string | null; yazan_id: string | null; yazan: string | null; sef_id: string; sef: string };
type Kisi = { id: string; kullanici: string; engelli: boolean };

function Engel({ id, ad, engelli }: { id: string; ad: string; engelli: boolean }) {
  return (
    <Form eylem={engelle}>
      <input type="hidden" name="uye" value={id} /><input type="hidden" name="engelli" value={engelli ? "0" : "1"} />
      <button className="ikincil">{engelli ? `@${ad} engelini kaldır` : `@${ad} engelle`}</button>
    </Form>
  );
}

export default async function Admin() {
  const sb = await sunucuIstemci();
  const ben = ((await sb.rpc("ben")).data as { kullanici: string; admin: boolean }[] | null)?.[0];
  if (!ben?.admin) {
    return (
      <main>
        <section className="panel dar">
          <h1>{ben ? "Bu sayfa yalnızca admin için" : "Admin girişi"}</h1>
          {ben ? (
            <>
              <p>@{ben.kullanici} olarak giriş yapmışsın. Admin girişi için önce çıkış yap.</p>
              <form action={cikisYap}><button>Çıkış yap</button></form>
              <p><Link href="/">Siteye dön</Link></p>
            </>
          ) : <GirisFormu donus="/admin" />}
        </section>
      </main>
    );
  }
  const [site, sik, kisi, oda] = await Promise.all([sb.rpc("site"), sb.rpc("sikayet_listesi"), sb.rpc("kullanicilar"), sb.rpc("oda_listesi")]);
  const metin = (site.data as { karsilama: string; duyuru: string; kurallar: string }[])[0];
  const sikayetler = (sik.data ?? []) as Sikayet[];
  const kisiler = (kisi.data ?? []) as Kisi[];
  const odalar = (oda.data ?? []) as { id: number; ad: string; sef: string; uye_sayisi: number }[];
  return (
    <>
      <header>
        <span className="marka">DÜNYA <b>2.0</b> · Admin</span>
        <Link href="/">Siteye git</Link>
        <form action={cikisYap}><button className="ikincil">Çıkış</button></form>
      </header>
      <main>
        <section className="panel">
          <h2>Site yazıları</h2>
          <Form eylem={siteKaydet}>
            <label>Karşılama yazısı<input name="karsilama" maxLength={300} defaultValue={metin.karsilama} /></label>
            <label>Duyuru (boşsa görünmez)<input name="duyuru" maxLength={500} defaultValue={metin.duyuru} /></label>
            <label>Oda kuralları<textarea name="kurallar" rows={4} maxLength={3000} defaultValue={metin.kurallar} /></label>
            <button>Kaydet</button>
          </Form>
        </section>
        <section className="panel">
          <h2>Şikâyetler</h2>
          {!sikayetler.length && <p className="not">Bekleyen şikâyet yok.</p>}
          {sikayetler.map((s) => (
            <div key={s.id} className="kutu">
              <h3>{s.oda_adi} <small>şikâyet eden @{s.eden ?? "?"}</small></h3>
              <p>{s.neden}</p>
              {s.mesaj && <p className="not">@{s.yazan}: {s.mesaj}</p>}
              <div className="sira">
                {s.yazan_id && <Engel id={s.yazan_id} ad={s.yazan!} engelli={false} />}
                <Engel id={s.sef_id} ad={s.sef} engelli={false} />
                <Form eylem={odaKapat}><input type="hidden" name="oda" value={s.oda_id} /><button className="ikincil">Odayı kapat</button></Form>
                <Form eylem={sikayetCoz}><input type="hidden" name="sikayet" value={s.id} /><button>Çözüldü</button></Form>
              </div>
            </div>
          ))}
        </section>
        <section className="panel">
          <h2>Açık odalar</h2>
          <ul className="liste">
            {odalar.map((o) => (
              <li key={o.id}>
                <span>{o.ad} <small>@{o.sef} · {o.uye_sayisi} kişi</small></span>
                <Form eylem={odaKapat}><input type="hidden" name="oda" value={o.id} /><button className="ikincil">Kapat</button></Form>
              </li>
            ))}
            {!odalar.length && <li className="not">Listede oda yok.</li>}
          </ul>
        </section>
        <section className="panel">
          <h2>Kullanıcılar</h2>
          <ul className="liste">
            {kisiler.map((k) => <li key={k.id}><span>@{k.kullanici}{k.engelli && <small> engelli</small>}</span><Engel id={k.id} ad={k.kullanici} engelli={k.engelli} /></li>)}
            {!kisiler.length && <li className="not">Henüz kullanıcı yok.</li>}
          </ul>
        </section>
      </main>
    </>
  );
}
