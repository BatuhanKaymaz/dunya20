import "./stil.css";
import { al, gonder, ILK_CAG_MESLEKLERI, MESLEKLER, type Oda } from "./api";
import { avatar } from "./gorunum";
import { geriSayim, type Koy } from "./gorevler";
import { h } from "./h";
import { OdaEkrani } from "./odaekrani";
import { Ses } from "./ses";
import { Sohbet } from "./sohbet";
import { duyuruBaslat, yoneticiSayfasi } from "./yonetim";

const kok = document.getElementById("app")!;
let kimlik: { kullanici: string; tercih: string | null; yonetici: boolean } | null = null;
let yoneticiAcik = false;
let sonOda = "";
const sohbet = new Sohbet();
const ses = new Ses();

const hataYeri = () => h("p", { sinif: "hata", role: "alert" });
function guvenliForm(yap: (f: FormData) => Promise<string | void>, ...icerik: Node[]) {
  const hata = hataYeri();
  const form = h("form", {
    onsubmit: async (e) => {
      e.preventDefault();
      const dugme = form.querySelectorAll("button");
      dugme.forEach((d) => (d.disabled = true));          // çift tıklama iki istek göndermesin
      hata.textContent = (await yap(new FormData(form))) ?? "";
      dugme.forEach((d) => (d.disabled = false));
    },
  }, ...icerik, hata);
  return form;
}
const alan = (etiket: string, ad: string, tur = "text", ozellik: Record<string, string> = {}) =>
  h("label", null, etiket, h("input", { name: ad, type: tur, required: true, ...ozellik }));

async function cikisYap() { await gonder("/api/cikis"); kimlik = null; sonOda = ""; ekranKapat(); await sohbet.durdur(); ses.durdur(); ciz(); }
function ust(): HTMLElement {
  return h("header", null, h("span", { sinif: "marka" }, "DÜNYA ", h("b", null, "2.0")),
    kimlik && h("span", { sinif: "kim" }, avatar(kimlik.kullanici, 32), "@" + kimlik.kullanici),
    kimlik?.yonetici && h("button", { sinif: "ikincil kucuk", onclick: () => { yoneticiAcik = !yoneticiAcik; ekranKapat(); ciz(); } }, yoneticiAcik ? "Oyuna dön" : "🛠 Yönetici"),
    kimlik && h("button", { sinif: "ikincil kucuk", onclick: () => void cikisYap() }, "Çıkış"));
}
function sayfa(...icerik: Node[]) { kok.replaceChildren(ust(), h("main", null, ...icerik, h("p", { sinif: "not", style: "text-align:center" }, h("a", { href: "/gizlilik.html", target: "_blank", rel: "noopener" }, "Gizlilik ve KVKK")))); }

// ---------- giriş, kayıt, şifre sıfırlama ----------
let sekme: "giris" | "kayit" | "sifirla" = "giris";
let kurtarma: string | null = null;
let googleBekliyor = new URLSearchParams(location.search).get("google") === "kayit";

/** Google ile ilk kez gelen kişi: yalnızca kullanıcı adını seçer ve yaşını onaylar (e-posta/ad alınmaz). */
function googleKayitSayfasi() {
  const bitir = () => { history.replaceState(null, "", "/"); googleBekliyor = false; };
  sayfa(h("section", { sinif: "panel dar" }, h("h1", null, "Google ile devam"), h("p", { sinif: "not" }, "Google hesabın doğrulandı. Oyunda görünecek bir kullanıcı adı seç; gerçek adını kullanmak zorunda değilsin."),
    guvenliForm(async (f) => {
      const r = await gonder("/api/google/kayit", { kullanici: f.get("kullanici"), yas: f.get("yas") === "on" });
      if (!r.ok) return r.veri?.hata ?? "Kayıt yapılamadı.";
      bitir(); await basla();
    }, alan("Kullanıcı adı", "kullanici", "text", { autocomplete: "username", maxlength: "20" }),
      h("label", { sinif: "satir" }, h("input", { type: "checkbox", name: "yas", required: true }), "13 yaşından büyüğüm"),
      h("p", { sinif: "not" }, "Devam ederek ", h("a", { href: "/gizlilik.html", target: "_blank", rel: "noopener" }, "Gizlilik ve KVKK aydınlatma metnini"), " okuduğunu kabul edersin."), h("button", null, "Devam et")),
    h("button", { sinif: "ikincil kucuk", onclick: () => { bitir(); ciz(); } }, "Vazgeç")));
}

function girisSayfasi() {
  if (kurtarma) return kurtarmaSayfasi();
  if (googleBekliyor) return googleKayitSayfasi();
  const googleKutu = h("div", { sinif: "google-kutu" });
  void al<{ etkin: boolean }>("/api/google/ayar").then((r) => { if (r.ok && r.veri?.etkin) googleKutu.replaceChildren(h("a", { href: "/api/google/baslat", sinif: "google-dugme" }, "G  Google ile giriş yap / kayıt ol"), h("p", { sinif: "not" }, "veya kullanıcı adı ve şifreyle:")); });
  const ad = (k: string, t: string) => h("button", { type: "button", role: "tab", "aria-selected": String(sekme === k), onclick: () => { sekme = k as typeof sekme; ciz(); } }, t);
  const kullanici = alan("Kullanıcı adı", "kullanici", "text", { autocomplete: "username", maxlength: "20" });
  let form: HTMLFormElement;
  if (sekme === "giris")
    form = guvenliForm(async (f) => {
      const r = await gonder("/api/giris", { kullanici: f.get("kullanici"), sifre: f.get("sifre") });
      if (!r.ok) return r.veri?.hata ?? "Giriş yapılamadı."; await basla();
    }, kullanici, alan("Şifre", "sifre", "password", { autocomplete: "current-password" }), h("button", null, "Giriş yap"));
  else if (sekme === "kayit")
    form = guvenliForm(async (f) => {
      const govde = { kullanici: f.get("kullanici"), sifre: f.get("sifre"), yas: f.get("yas") === "on", tercih: f.get("tercih") || null };
      const r = await gonder("/api/kayit", govde);
      if (!r.ok) return r.veri?.hata ?? "Kayıt yapılamadı.";
      kurtarma = r.veri.kurtarmaKodu;
      const g = await gonder("/api/giris", { kullanici: govde.kullanici, sifre: govde.sifre });
      if (!g.ok) return g.veri?.hata ?? "Kayıt tamam; giriş yapılamadı.";
      await basla();
    }, kullanici, alan("Şifre (en az 10 karakter)", "sifre", "password", { autocomplete: "new-password", minlength: "10" }),
      h("label", null, "Mesleğin ne olsun? (tercih; mesleği odanın şefi verir)",
        h("select", { name: "tercih" }, h("option", { value: "" }, "Henüz bilmiyorum"), ...ILK_CAG_MESLEKLERI.map((k) => h("option", { value: k }, MESLEKLER[k])))),
      h("label", { sinif: "satir" }, h("input", { type: "checkbox", name: "yas", required: true }), "13 yaşından büyüğüm"), h("p", { sinif: "not" }, "Kayıt olarak ", h("a", { href: "/gizlilik.html", target: "_blank", rel: "noopener" }, "Gizlilik ve KVKK aydınlatma metnini"), " okuduğunu kabul edersin."), h("button", null, "Kayıt ol"));
  else
    form = guvenliForm(async (f) => {
      const r = await gonder("/api/sifre-sifirla", { kullanici: f.get("kullanici"), kurtarmaKodu: f.get("kod"), yeniSifre: f.get("sifre") });
      if (!r.ok) return r.veri?.hata ?? "Sıfırlanamadı.";
      kurtarma = r.veri.kurtarmaKodu; sekme = "giris"; ciz();
    }, kullanici, alan("Kurtarma kodu", "kod", "text", { autocomplete: "off" }), alan("Yeni şifre (en az 10 karakter)", "sifre", "password", { autocomplete: "new-password", minlength: "10" }), h("button", null, "Şifreyi sıfırla"));
  sayfa(h("section", { sinif: "panel dar" }, h("h1", null, "Kabileye katıl"), googleKutu,
    h("div", { sinif: "sekmeler", role: "tablist" }, ad("giris", "Giriş"), ad("kayit", "Kayıt"), ad("sifirla", "Şifremi unuttum")), form,
    sekme === "sifirla" && h("p", { sinif: "not" }, "Kayıtta gösterilen kurtarma kodunu yaz. E-posta kullanılmaz.")));
}

function kurtarmaSayfasi() {
  sayfa(h("section", { sinif: "panel dar" }, h("h1", null, "Kurtarma kodun"),
    h("p", null, "Şifreni unutursan hesabını yalnızca bu kodla kurtarabilirsin. Bir yere yaz; bir daha gösterilmeyecek."),
    h("p", { sinif: "kod" }, kurtarma), h("button", { onclick: () => { kurtarma = null; basla(); } }, "Kaydettim, devam et")));
}

// ---------- oda seçimi ----------
function odaSecimi() {
  sayfa(h("section", { sinif: "ikili" },
    h("div", { sinif: "panel" }, h("h2", null, "Oda kur"), h("p", { sinif: "not" }, "Odayı kuran kişi o odanın şefi olur."),
      guvenliForm(async (f) => { const r = await gonder("/api/oda", { ad: f.get("ad") }); if (!r.ok) return r.veri?.hata ?? "Kurulamadı."; await basla(); },
        alan("Oda adı", "ad", "text", { minlength: "3", maxlength: "40", placeholder: "Mağara Halkı" }), h("button", null, "Odayı kur, şef ol"))),
    h("div", { sinif: "panel" }, h("h2", null, "Davet koduyla katıl"), h("p", { sinif: "not" }, "Bir arkadaşının odasının kodunu yaz."),
      guvenliForm(async (f) => { const r = await gonder("/api/oda/katil", { kod: f.get("kod") }); if (!r.ok) return r.veri?.hata ?? "Katılamadın."; await basla(); },
        alan("Davet kodu", "kod", "text", { autocapitalize: "characters", maxlength: "8" }), h("button", null, "Katıl")))));
}

// ---------- oda: tam ekran oyun ----------
let ekran: OdaEkrani | null = null;

async function odayiYenile(zorla = false) {
  const [r, kr] = await Promise.all([al<Oda>("/api/oda"), al<Koy>("/api/koy")]);
  if (r.durum === 404) { sonOda = ""; ekranKapat(); await sohbet.durdur(); ses.durdur(); return odaSecimi(); }
  if (!r.ok) return;
  sohbet.baslat(kimlik!.kullanici, () => { sonOda = ""; ekranKapat(); odayiYenile(true); }).catch(() => {});
  const k = kr.ok ? kr.veri : null;
  const imza = JSON.stringify([r.veri, k && { ...k, sunucuSaati: 0 }]);
  if (imza === sonOda && !zorla) return;
  sonOda = imza;
  if (!ekran) {
    ekran = new OdaEkrani(kimlik!.kullanici, sohbet, ses, () => odayiYenile(true), () => { ekranKapat(); odayiYenile(true); }, () => void cikisYap());
    document.body.classList.add("oyunda");
    kok.replaceChildren(ekran.kok);
  }
  ekran.guncelle(r.veri, k);
}
function ekranKapat() { ekran = null; document.body.classList.remove("oyunda"); }

async function basla() {
  const b = await al("/api/ben");
  if (!b.ok) { kimlik = null; return ciz(); }
  kimlik = { kullanici: b.veri.kullanici, tercih: b.veri.tercih, yonetici: !!b.veri.yonetici };
  ciz();
}
function ciz() {
  if (!kimlik) return girisSayfasi();
  if (kurtarma) return kurtarmaSayfasi();
  if (yoneticiAcik && kimlik.yonetici) { sonOda = ""; return sayfa(yoneticiSayfasi(() => { yoneticiAcik = false; ciz(); })); }
  sonOda = ""; odayiYenile(true);
}
setInterval(() => { if (kimlik && !kurtarma && !document.hidden) odayiYenile(); }, 5000);
setInterval(geriSayim, 1000);
duyuruBaslat();
basla();
