import Link from "next/link";
import { oyVer } from "@/app/actions/islemler";
import { Form } from "@/app/_b/Form";
import { AnketAcFormu, AnketDugmeleri, OnayListesi, Sonuclar } from "@/app/_b/parcalar";
import { veriAl, type Bekleyen } from "@/app/_b/veri";

export default async function AnaSayfa() {
  const { sb, ben, durum, anketler } = await veriAl();
  const acik = anketler.find((a) => a.acik);
  const kapali = anketler.filter((a) => !a.acik);
  const yetki = (y: string) => !!ben?.yetkiler.includes(y);
  const bekleyen = yetki("uye_onayla") ? (((await sb.rpc("bekleyen_uyeler")).data ?? []) as Bekleyen[]) : [];
  return (
    <>
      <section className="kahraman">
        <p className="etiket">Sezon 1 · İlk çağ</p>
        {durum.basladi ? <h1>Kabile yola çıktı</h1> : <h1><b>{durum.uye_sayisi}</b> kişi toplandı</h1>}
        <p className="not">{durum.basladi ? `${durum.uye_sayisi} kişilik kabile.` : "Bir mağara, bir ateş. Admin oyunu başlatınca yolculuk açılacak."}</p>
      </section>

      {ben && !ben.onayli && (
        <section className="uyari">
          <h2>Hesabını onaylat</h2>
          <p>Instagram’dan <b>@dunya20official</b> hesabına bu kodu DM olarak gönder:</p>
          <p className="kod">{ben.dm_kodu}</p>
          <p className="not">Onaylanana kadar izleyebilirsin ama oy veremezsin.</p>
        </section>
      )}

      <section className="kart">
        {!acik ? <><h2>Şu an açık anket yok</h2><p>Yeni anket açılınca burada görünecek.</p></> : (
          <>
            <p className="etiket">Açık anket</p>
            <h2>{acik.soru}</h2>
            {acik.sonuclar ? <Sonuclar a={acik} /> : ben?.onayli ? (
              <Form eylem={oyVer}>
                <input type="hidden" name="anket" value={acik.id} />
                <div className="secim">{acik.secenekler.map((s, i) => <button key={s} name="secim" value={i}>{s}</button>)}</div>
              </Form>
            ) : (
              <>
                <ul className="liste">{acik.secenekler.map((s) => <li key={s}>{s}</li>)}</ul>
                <p>{ben ? "Oy vermek için hesabının onaylanması gerekiyor." : <Link href="/kayit" className="dugme">Oy vermek için kayıt ol</Link>}</p>
              </>
            )}
            <AnketDugmeleri a={acik} kapat={yetki("anket_kapat")} />
          </>
        )}
      </section>

      {yetki("anket_ac") && !acik && <section className="panel"><h2>Anket aç</h2><AnketAcFormu /></section>}
      {yetki("uye_onayla") && <section className="panel"><h2>Onay bekleyenler</h2><OnayListesi liste={bekleyen} /></section>}

      {kapali.length > 0 && (
        <section className="panel">
          <h2>Sonuçlar</h2>
          {kapali.map((a) => <div key={a.id}><h3>{a.soru}</h3><Sonuclar a={a} /></div>)}
        </section>
      )}
    </>
  );
}
