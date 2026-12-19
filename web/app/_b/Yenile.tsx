"use client";
import { useRouter } from "next/navigation";
import { useEffect } from "react";

/** Sayfayı birkaç saniyede bir tazeler (sohbet ve oylar için). */
export function Yenile({ saniye = 4 }: { saniye?: number }) {
  const yonlendirici = useRouter();
  useEffect(() => {
    const t = setInterval(() => { if (!document.hidden) yonlendirici.refresh(); }, saniye * 1000);
    return () => clearInterval(t);
  }, [yonlendirici, saniye]);
  return null;
}
