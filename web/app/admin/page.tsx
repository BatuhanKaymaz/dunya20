import Link from "next/link";
import { redirect } from "next/navigation";
import { cikisYap, girisYap } from "@/app/actions/hesap";
import { grupKaydet, grupSil, grupUyeligi, oyunuBaslat, sifreSifirla } from "@/app/actions/islemler";
import { Form } from "@/app/_b/Form";
import { AnketAcFormu, AnketDugmeleri, OnayListesi, Sonuclar } from "@/app/_b/parcalar";
import { veriAl, type Bekleyen } from "@/app/_b/veri";

export const dynamic = "force-dynamic";

type Uye = { id: string; kullanici: string; onayli: boolean };
type Grup = { id: number; ad: string; anket_ac: boolean; anket_kapat: boolean; uye_onayla: boolean; uyeler: string[] };
const YETKILER = [["anket_ac", "Anket açma"], ["anket_kapat", "Anket kapatma"], ["uye_onayla", "Üye onaylama"]] as const;

function GrupAlanlari({ g }: { g?: Grup }) {
  return (
    <>
      {g && <input type="hidden" name="grup" value={g.id} />}
      <label>Grup adı<input name="ad" required maxLength={40} defaultValue={g?.ad} placeholder="Anketçi" /></label>
      {YETKILER.map(([k, t]) => <label key={k} className="satir"><input type="checkbox" name={k} defaultChecked={g?.[k]} /> {t}</label>)}
    </>
  );
}

export default async function Admin() {
  const { sb, ben, durum, anketler } = await veriAl();
  if (!ben) {
    return (
      <main>
        <section className="panel dar">
          <h1>Admin girişi</h1>
          <Form eylem={girisYap} bot>
            <label>Kullanıcı adı<input name="kullanici" required autoComplete="username" /></label>
            <label>Şifre<input name="sifre" type="password" required autoComplete="current-password" /></label>
            <button>Giriş yap</button>
          </Form>
        </section>
      </main>
    );
  }
  if (!ben.admin) {
    return (
      <main>
        <section className="panel dar">
          <h1>Bu sayfa yalnızca admin için</h1>
          <p>@{ben.kullanici} olarak giriş yapmışsın. Admin girişi için önce çıkış yap.</p>
          <form action={cikisYap}><button>Çıkış yap</button></form>
          <p><Link href="/">Siteye dön</Link></p>
        </section>
      </main>
    );
  }
  if ((await sb.rpc("admin_mi")).data !== true) redirect("/admin/dogrulama");
  const [b, u, g] = await Promise.all([sb.rpc("bekleyen_uyeler"), sb.rpc("uyeler"), sb.rpc("gruplar")]);
  const bekleyen = (b.data ?? []) as Bekleyen[];
  const uyeler = (u.data ?? []) as Uye[];
  const gruplar = (g.data ?? []) as Grup[];
  const onayli = uyeler.filter((x) => x.onayli);
  const acik = anketler.find((a) => a.acik);
  return (
    <>
      <header>
        <span className="marka">DÜNYA <b>2.0</b> · Admin</span>
        <Link href="/">Siteye git</Link>
        <form action={cikisYap}><button className="ikincil">Çıkış</button></form>
      </header>
      <main>
        <div className="ozet">
          <div><b>{onayli.length}</b>onaylı üye</div>
          <div><b>{bekleyen.length}</b>onay bekleyen</div>
          <div><b>{gruplar.length}</b>yetki grubu</div>
          <div><b>{durum.basladi ? "Başladı" : "Bekliyor"}</b>oyun</div>
        </div>
        {!durum.basladi && (
          <section className="panel">
            <h2>Oyunu başlat</h2>
            <Form eylem={oyunuBaslat}>
              <label className="satir"><input type="checkbox" name="eminim" /> {onayli.length} kişiyle başlatmak istiyorum (geri alınamaz)</label>
              <button>Oyunu başlat</button>
            </Form>
          </section>
        )}
        <section className="panel">
          <h2>Anketler</h2>
          {!acik && <AnketAcFormu />}
          {anketler.map((a) => (
            <div key={a.id} className="kutu">
              <h3>{a.soru} <small>{a.acik ? "açık" : "kapandı"}</small></h3>
              {a.sonuclar ? <Sonuclar a={a} /> : <p className="not">{a.secenekler.join(" · ")} (sonuçlar kapanınca görünür)</p>}
              <AnketDugmeleri a={a} kapat sil />
            </div>
          ))}
        </section>
        <section className="panel"><h2>Onay bekleyenler</h2><OnayListesi liste={bekleyen} /></section>
        <section className="panel">
          <h2>Yetki grupları</h2>
          {gruplar.map((gr) => (
            <details key={gr.id} className="kutu">
              <summary>{gr.ad} · {gr.uyeler.length} kişi</summary>
              <Form eylem={grupKaydet}><GrupAlanlari g={gr} /><button>Kaydet</button></Form>
              <ul className="liste">
                {onayli.map((x) => {
                  const uyede = gr.uyeler.includes(x.id);
                  return (
                    <li key={x.id}>
                      <span>@{x.kullanici}</span>
                      <Form eylem={grupUyeligi}>
                        <input type="hidden" name="grup" value={gr.id} /><input type="hidden" name="uye" value={x.id} />
                        <input type="hidden" name="uyede" value={uyede ? "0" : "1"} />
                        <button className={uyede ? "ikincil" : ""}>{uyede ? "Gruptan çıkar" : "Yetki ver"}</button>
                      </Form>
                    </li>
                  );
                })}
                {!onayli.length && <li className="not">Henüz onaylı üye yok.</li>}
              </ul>
              <Form eylem={grupSil}><input type="hidden" name="grup" value={gr.id} /><button className="ikincil">Grubu sil</button></Form>
            </details>
          ))}
          <details className="kutu" open={!gruplar.length}>
            <summary>Yeni grup</summary>
            <Form eylem={grupKaydet}><GrupAlanlari /><button>Grup oluştur</button></Form>
          </details>
        </section>
        <section className="panel">
          <h2>Üyeler</h2>
          <ul className="liste">
            {uyeler.map((x) => (
              <li key={x.id}>
                <span>@{x.kullanici} <small>{x.onayli ? "onaylı" : "onaysız"}</small></span>
                <Form eylem={sifreSifirla}><input type="hidden" name="uye" value={x.id} /><button className="ikincil">Şifre sıfırla</button></Form>
              </li>
            ))}
            {!uyeler.length && <li className="not">Henüz üye yok.</li>}
          </ul>
        </section>
      </main>
    </>
  );
}
