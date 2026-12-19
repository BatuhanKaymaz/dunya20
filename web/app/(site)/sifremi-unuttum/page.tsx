import { sifremiUnuttum } from "@/app/actions/hesap";
import { Form } from "@/app/_b/Form";

export default async function SifremiUnuttum({ searchParams }: { searchParams: Promise<{ gecersiz?: string }> }) {
  const { gecersiz } = await searchParams;
  return (
    <section className="panel dar">
      <h1>Şifremi unuttum</h1>
      {gecersiz && <p className="hata">Bağlantı geçersiz ya da süresi dolmuş. Yenisini iste.</p>}
      <Form eylem={sifremiUnuttum} bot>
        <label>E-posta<input name="eposta" type="email" required autoComplete="email" /></label>
        <button>Bağlantı gönder</button>
      </Form>
      <p className="not">Bağlantıyı, isteği yaptığın tarayıcıda aç.</p>
    </section>
  );
}
