import { redirect } from "next/navigation";
import { sifreDegistir } from "@/app/actions/hesap";
import { Form } from "@/app/_b/Form";
import { sunucuIstemci } from "@/lib/supabase/server";

export default async function Sifre() {
  const { data } = await (await sunucuIstemci()).auth.getUser();
  if (!data.user) redirect("/giris");
  return (
    <section className="panel dar">
      <h1>Şifre değiştir</h1>
      <Form eylem={sifreDegistir}>
        <label>Yeni şifre (en az 10 karakter)<input name="sifre" type="password" required minLength={10} autoComplete="new-password" /></label>
        <button>Değiştir</button>
      </Form>
    </section>
  );
}
