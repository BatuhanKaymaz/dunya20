import Link from "next/link";
import { kayitOl } from "@/app/actions/hesap";
import { Form } from "@/app/_b/Form";

export default function Kayit() {
  return (
    <section className="panel dar">
      <h1>Kayıt ol</h1>
      <Form eylem={kayitOl} bot>
        <label>E-posta<input name="eposta" type="email" required autoComplete="email" /></label>
        <label>Kullanıcı adı<input name="kullanici" required minLength={3} maxLength={20} autoComplete="username" placeholder="ornek_ad" /></label>
        <label>Şifre (en az 10 karakter)<input name="sifre" type="password" required minLength={10} autoComplete="new-password" /></label>
        <label className="satir"><input type="checkbox" name="yas" required /> 13 yaşından büyüğüm</label>
        <button>Kayıt ol</button>
      </Form>
      <p className="not">E-postan kimseye gösterilmez. Zaten üyeysen <Link href="/giris">giriş yap</Link>.</p>
    </section>
  );
}
