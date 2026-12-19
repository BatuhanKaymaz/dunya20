import { girisYap } from "@/app/actions/hesap";
import { Form } from "@/app/_b/Form";

export default async function Giris({ searchParams }: { searchParams: Promise<{ kayit?: string }> }) {
  const { kayit } = await searchParams;
  return (
    <section className="panel dar">
      <h1>Giriş yap</h1>
      {kayit && <p className="bilgi">Kaydın tamam. Şimdi giriş yap.</p>}
      <Form eylem={girisYap} bot>
        <label>Kullanıcı adı<input name="kullanici" required autoComplete="username" /></label>
        <label>Şifre<input name="sifre" type="password" required autoComplete="current-password" /></label>
        <button>Giriş yap</button>
      </Form>
      <p className="not">Şifreni unuttuysan @dunya20official’a DM at.</p>
    </section>
  );
}
