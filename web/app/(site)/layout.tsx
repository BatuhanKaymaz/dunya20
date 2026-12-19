import Link from "next/link";
import { cikisYap } from "@/app/actions/hesap";
import { Avatar } from "@/app/_b/Avatar";
import { sunucuIstemci } from "@/lib/supabase/server";

export const dynamic = "force-dynamic";

export default async function Site({ children }: { children: React.ReactNode }) {
  const { data } = await (await sunucuIstemci()).rpc("ben");
  const ben = (data as { kullanici: string; admin: boolean }[] | null)?.[0];
  return (
    <>
      <header>
        <Link href="/" className="marka">DÜNYA <b>2.0</b></Link>
        {ben ? (
          <>
            <span className="kim" title={ben.kullanici}><Avatar ad={ben.kullanici} boy={32} /><span className="adim">@{ben.kullanici}</span></span>
            {ben.admin && <Link href="/admin">Admin sayfası</Link>}
            <Link href="/sifre">Şifre</Link>
            <form action={cikisYap}><button className="ikincil">Çıkış</button></form>
          </>
        ) : (
          <>
            <Link href="/giris">Giriş yap</Link>
            <Link href="/kayit" className="dugme">Kayıt ol</Link>
          </>
        )}
      </header>
      <main>{children}</main>
    </>
  );
}
