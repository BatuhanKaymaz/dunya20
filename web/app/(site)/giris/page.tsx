import Link from "next/link";
import { GirisFormu } from "@/app/_b/GirisFormu";

export default async function Giris({ searchParams }: { searchParams: Promise<{ kayit?: string }> }) {
  const { kayit } = await searchParams;
  return (
    <section className="panel dar">
      <h1>Giriş yap</h1>
      {kayit && <p className="bilgi">Kaydın tamam. Şimdi giriş yap.</p>}
      <GirisFormu />
      <p><Link href="/sifremi-unuttum">Şifremi unuttum</Link></p>
    </section>
  );
}
