import { girisYap } from "@/app/actions/hesap";
import { Form } from "./Form";

export function GirisFormu({ donus }: { donus?: string }) {
  return (
    <Form eylem={girisYap} bot>
      <input type="hidden" name="donus" value={donus ?? "/"} />
      <label>E-posta<input name="eposta" type="email" required autoComplete="email" /></label>
      <label>Şifre<input name="sifre" type="password" required autoComplete="current-password" /></label>
      <button>Giriş yap</button>
    </Form>
  );
}
