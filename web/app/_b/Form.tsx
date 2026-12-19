"use client";
import { useActionState, useEffect, useRef, type ReactNode } from "react";
import type { Sonuc } from "@/lib/hata";

type Eylem = (f: FormData) => Promise<Sonuc>;
declare global {
  interface Window { turnstile?: { render: (el: HTMLElement, o: object) => string; reset: (id: string) => void; remove: (id: string) => void } }
}

export function Form({ eylem, children, bot }: { eylem: Eylem; children: ReactNode; bot?: boolean }) {
  const [durum, gonder, bekliyor] = useActionState(async (_: Sonuc, f: FormData) => (await eylem(f)) ?? {}, {});
  const kutu = useRef<HTMLDivElement>(null);
  const kimlik = useRef<string>(undefined);
  useEffect(() => {
    if (!bot) return;
    const ciz = () => {
      if (window.turnstile && kutu.current && !kimlik.current)
        kimlik.current = window.turnstile.render(kutu.current, { sitekey: process.env.NEXT_PUBLIC_TURNSTILE_SITE_KEY });
    };
    let etiket = document.getElementById("ts") as HTMLScriptElement | null;
    if (!etiket) {
      etiket = document.createElement("script");
      etiket.id = "ts";
      etiket.src = "https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit";
      document.head.appendChild(etiket);
    }
    etiket.addEventListener("load", ciz);
    ciz();
    return () => {
      etiket.removeEventListener("load", ciz);
      if (kimlik.current) window.turnstile?.remove(kimlik.current);
      kimlik.current = undefined;
    };
  }, [bot]);
  useEffect(() => { if (kimlik.current) window.turnstile?.reset(kimlik.current); }, [durum]);
  // submitter'ın name/value değeri (oy seçimi) FormData'ya React tarafından eklenir
  return (
    <form action={gonder}>
      <fieldset disabled={bekliyor}>
        {bot && <div ref={kutu} />}
        {children}
      </fieldset>
      <p className="hata" role="alert">{durum.hata}</p>
      {durum.bilgi && <p className="bilgi" role="status">{durum.bilgi}</p>}
    </form>
  );
}
