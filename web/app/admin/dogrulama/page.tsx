"use client";
import { createBrowserClient } from "@supabase/ssr";
import { useEffect, useRef, useState } from "react";

// İki adımlı doğrulama tarayıcıda yapılır; bu yüzden oturum çerezleri httpOnly değildir.
export default function Dogrulama() {
  const [sb] = useState(() => createBrowserClient(process.env.NEXT_PUBLIC_SUPABASE_URL!, process.env.NEXT_PUBLIC_SUPABASE_ANON_KEY!));
  const [faktor, setFaktor] = useState("");
  const [qr, setQr] = useState<{ resim: string; anahtar: string }>();
  const [hata, setHata] = useState("");
  const basladi = useRef(false);

  useEffect(() => {
    if (basladi.current) return;
    basladi.current = true;
    (async () => {
      const liste = await sb.auth.mfa.listFactors();
      if (liste.error) return setHata("Önce giriş yapmalısın.");
      const hazir = liste.data.totp[0];
      if (hazir) return setFaktor(hazir.id);
      for (const yarim of liste.data.all) await sb.auth.mfa.unenroll({ factorId: yarim.id });
      const yeni = await sb.auth.mfa.enroll({ factorType: "totp" });
      if (yeni.error) return setHata("Doğrulama kurulamadı.");
      setFaktor(yeni.data.id);
      setQr({ resim: yeni.data.totp.qr_code, anahtar: yeni.data.totp.secret });
    })();
  }, [sb]);

  async function onayla(f: FormData) {
    const { error } = await sb.auth.mfa.challengeAndVerify({ factorId: faktor, code: String(f.get("kod")).trim() });
    if (error) return setHata("Kod yanlış.");
    window.location.assign("/admin");
  }

  return (
    <main>
      <section className="panel dar">
        <h1>İki adımlı doğrulama</h1>
        {qr && (
          <>
            <p>Telefonundaki doğrulayıcı uygulamayla (Google Authenticator gibi) bu kodu okut.</p>
            {/* eslint-disable-next-line @next/next/no-img-element */}
            <img src={qr.resim} alt="Doğrulama QR kodu" width={200} height={200} className="qr" />
            <p className="not">Okutamazsan anahtarı elle gir: <code>{qr.anahtar}</code></p>
          </>
        )}
        <form action={onayla}>
          <fieldset>
            <label>6 haneli kod<input name="kod" inputMode="numeric" autoComplete="one-time-code" required maxLength={6} /></label>
            <button disabled={!faktor}>Doğrula</button>
          </fieldset>
        </form>
        <p className="hata" role="alert">{hata}</p>
      </section>
    </main>
  );
}
