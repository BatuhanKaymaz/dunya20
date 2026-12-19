import Link from "next/link";
import { kayitOl } from "@/app/actions/hesap";
import { Form } from "@/app/_b/Form";

export default function Kayit() {
  return (
    <section className="panel dar">
      <h1>Kabileye katıl</h1>
      <Form eylem={kayitOl} bot>
        <label>Instagram kullanıcı adın<input name="kullanici" required maxLength={31} autoComplete="username" placeholder="@kullaniciadi" /></label>
        <label>Şifre (en az 10 karakter)<input name="sifre" type="password" required minLength={10} autoComplete="new-password" /></label>
        <label className="satir"><input type="checkbox" name="yas" required /> 13 yaşından büyüğüm</label>
        <button>Kayıt ol</button>
      </Form>
      <p className="not">Instagram şifreni yazma; bu siteye özel bir şifre belirle. Zaten üyeysen <Link href="/giris">giriş yap</Link>.</p>
    </section>
  );
}
