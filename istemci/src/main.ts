import "./stil.css";
import { al, gonder, ILK_CAG_MESLEKLERI, MESLEKLER, type Oda } from "./api";
import { avatar } from "./gorunum";
import { geriSayim, type Koy } from "./gorevler";
import { h } from "./h";
import { OdaEkrani } from "./odaekrani";
import { rehberHazirla, rehberKaldir } from "./rehber";
import { Ses } from "./ses";
import { Sohbet } from "./sohbet";
import { duyuruBaslat, yoneticiSayfasi } from "./yonetim";

const kok = document.getElementById("app")!;
let kimlik: { kullanici: string; tercih: string | null; yonetici: boolean; eposta: string | null; epostaDogrulandi: boolean } | null = null;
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

async function cikisYap() { await gonder("/api/cikis"); anaSayfada = false; kimlik = null; sonOda = ""; ekranKapat(); await sohbet.durdur(); ses.durdur(); ciz(); }
function ust(): HTMLElement {
  return h("header", null, h("span", { sinif: "marka" }, "DÜNYA ", h("b", null, "2.0")),
    kimlik && h("span", { sinif: "kim" }, avatar(kimlik.kullanici, 32), "@" + kimlik.kullanici),
    kimlik && h("button", { sinif: "ikincil kucuk", onclick: () => void cikisYap() }, "Çıkış"));
}
/** E-posta doğrulanmamışsa üstte hatırlatma ve "tekrar gönder" düğmesi. */
function dogrulamaUyarisi(): HTMLElement | null {
  if (!kimlik?.eposta || kimlik.epostaDogrulandi) return null;
  const not = h("small", { sinif: "not" });
  return h("div", { sinif: "bilgi", role: "status" }, `📧 ${kimlik.eposta} adresini doğrula: gelen kutundaki bağlantıya tıkla (şifreni e-postayla sıfırlayabilmen için gerekli). `,
    h("button", { sinif: "kucuk ikincil", onclick: async () => { const r = await gonder("/api/eposta/tekrar-gonder"); not.textContent = r.ok ? " Gönderildi." : " " + (r.veri?.hata ?? "Gönderilemedi."); } }, "Bağlantıyı tekrar gönder"), not);
}
function sayfa(...icerik: Node[]) { kok.replaceChildren(ust(), h("main", null, dogrulamaUyarisi(), ...icerik, h("p", { sinif: "not", style: "text-align:center" }, h("a", { href: "/gizlilik.html", target: "_blank", rel: "noopener" }, "Gizlilik ve KVKK")))); }

// ---------- giriş, kayıt, şifre sıfırlama ----------
let sekme: "giris" | "kayit" | "sifirla" = "giris";
let oturumNotu: string | null = null;   // başka yerden girişle oturum düşünce giriş ekranında gösterilir
let kurtarma: string | null = null;

/** Bağlantıdaki ?eposta=dogrula ya da ?sifirla=eposta parametrelerini işler. */
const adres = new URLSearchParams(location.search);
let epostaIslemi: { tur: "dogrula" | "sifirla"; id: string; jeton: string } | null =
  adres.get("id") && adres.get("jeton") && (adres.get("eposta") === "dogrula" || adres.get("sifirla") === "eposta")
    ? { tur: adres.get("eposta") === "dogrula" ? "dogrula" : "sifirla", id: adres.get("id")!, jeton: adres.get("jeton")! } : null;

function epostaIslemSayfasi() {
  const islem = epostaIslemi!, bitir = () => { epostaIslemi = null; history.replaceState(null, "", "/"); void basla(); };
  if (islem.tur === "dogrula") {
    const kutu = h("p", { sinif: "not" }, "Doğrulanıyor…");
    void gonder("/api/eposta/dogrula", { id: islem.id, jeton: islem.jeton }).then((r) => kutu.replaceChildren(r.ok ? "✅ E-posta adresin doğrulandı. Teşekkürler!" : r.veri?.hata ?? "Doğrulanamadı."));
    return sayfa(h("section", { sinif: "panel dar" }, h("h1", null, "E-posta doğrulama"), kutu, h("button", { onclick: bitir }, "Devam et")));
  }
  sayfa(h("section", { sinif: "panel dar" }, h("h1", null, "Yeni şifre belirle"),
    guvenliForm(async (f) => {
      const r = await gonder("/api/sifre-eposta-sifirla", { id: islem.id, jeton: islem.jeton, yeniSifre: f.get("sifre") });
      if (!r.ok) return r.veri?.hata ?? "Sıfırlanamadı.";
      sekme = "giris"; epostaIslemi = null; history.replaceState(null, "", "/"); ciz();
    }, alan("Yeni şifre (en az 10 karakter)", "sifre", "password", { autocomplete: "new-password", minlength: "10", maxlength: "128" }), h("button", null, "Şifreyi kaydet")),
    h("button", { sinif: "ikincil kucuk", onclick: bitir }, "Vazgeç")));
}

function girisSayfasi() {
  if (kurtarma) return kurtarmaSayfasi();
  const ad = (k: string, t: string) => h("button", { type: "button", role: "tab", "aria-selected": String(sekme === k), onclick: () => { sekme = k as typeof sekme; ciz(); } }, t);
  const kullanici = alan("Kullanıcı adı", "kullanici", "text", { autocomplete: "username", maxlength: "20" });
  const girisAlani = alan("Kullanıcı adı ya da e-posta", "kullanici", "text", { autocomplete: "username", maxlength: "120" });
  const kayitliAd = localStorage.getItem("dunya20.kullanici");
  if (kayitliAd) (girisAlani.querySelector("input") as HTMLInputElement).value = kayitliAd;                  // "beni hatırla": kullanıcı adı kendiliğinden gelir
  let form: HTMLFormElement;
  if (sekme === "giris")
    form = guvenliForm(async (f) => {
      const hatirla = f.get("hatirla") === "on";
      const r = await gonder("/api/giris", { kullanici: f.get("kullanici"), sifre: f.get("sifre"), hatirla });
      if (!r.ok) return r.veri?.hata ?? "Giriş yapılamadı.";
      if (hatirla) localStorage.setItem("dunya20.kullanici", String(f.get("kullanici") ?? "")); else localStorage.removeItem("dunya20.kullanici");
      await basla();
    }, girisAlani, alan("Şifre", "sifre", "password", { autocomplete: "current-password", maxlength: "128" }),
      h("label", { sinif: "satir" }, h("input", { type: "checkbox", name: "hatirla", checked: true }), "Beni hatırla (bu cihazda 30 gün açık kalsın)"), h("button", null, "Giriş yap"));
  else if (sekme === "kayit")
    form = guvenliForm(async (f) => {
      const govde = { kullanici: f.get("kullanici"), eposta: f.get("eposta"), sifre: f.get("sifre"), yas: f.get("yas") === "on", tercih: f.get("tercih") || null };
      const r = await gonder("/api/kayit", govde);
      if (!r.ok) return r.veri?.hata ?? "Kayıt yapılamadı.";
      kurtarma = r.veri.kurtarmaKodu;
      const g = await gonder("/api/giris", { kullanici: govde.kullanici, sifre: govde.sifre });
      if (!g.ok) return g.veri?.hata ?? "Kayıt tamam; giriş yapılamadı.";
      await basla();
    }, kullanici, alan("E-posta adresin", "eposta", "email", { autocomplete: "email", maxlength: "120" }), h("p", { sinif: "not" }, "Doğrulama bağlantısı ve şifre sıfırlama bu adrese gelir. Başkalarına gösterilmez."),
      alan("Şifre (en az 10 karakter)", "sifre", "password", { autocomplete: "new-password", minlength: "10", maxlength: "128" }),
      h("label", null, "Mesleğin ne olsun? (tercih; mesleği odanın şefi verir)",
        h("select", { name: "tercih" }, h("option", { value: "" }, "Henüz bilmiyorum"), ...ILK_CAG_MESLEKLERI.map((k) => h("option", { value: k }, MESLEKLER[k])))),
      h("label", { sinif: "satir" }, h("input", { type: "checkbox", name: "yas", required: true }), "13 yaşından büyüğüm"), h("p", { sinif: "not" }, "Kayıt olarak ", h("a", { href: "/gizlilik.html", target: "_blank", rel: "noopener" }, "Gizlilik ve KVKK aydınlatma metnini"), " okuduğunu kabul edersin."), h("button", null, "Kayıt ol"));
  else
    form = guvenliForm(async (f) => {
      const r = await gonder("/api/sifre-sifirla", { kullanici: f.get("kullanici"), kurtarmaKodu: f.get("kod"), yeniSifre: f.get("sifre") });
      if (!r.ok) return r.veri?.hata ?? "Sıfırlanamadı.";
      kurtarma = r.veri.kurtarmaKodu; sekme = "giris"; ciz();
    }, kullanici, alan("Kurtarma kodu", "kod", "text", { autocomplete: "off" }), alan("Yeni şifre (en az 10 karakter)", "sifre", "password", { autocomplete: "new-password", minlength: "10" }), h("button", null, "Şifreyi sıfırla"));
  const epostaIste = sekme !== "sifirla" ? null : (() => {
    const mesaj = h("p", { sinif: "bilgi", role: "status" });
    return h("div", { style: "display:grid;gap:8px" }, h("h2", null, "E-postayla sıfırla"),
      guvenliForm(async (f) => {
        const r = await gonder("/api/sifre-eposta-iste", { eposta: f.get("eposta") });
        if (!r.ok) return r.veri?.hata ?? "Gönderilemedi.";
        mesaj.textContent = "Bu adres bir hesaba bağlı ve doğrulanmışsa şifre sıfırlama bağlantısı gönderildi. Gelen kutunu (ve gereksiz kutusunu) kontrol et.";
      }, alan("Kayıtlı e-posta adresin", "eposta", "email", { autocomplete: "email", maxlength: "120" }), h("button", null, "Sıfırlama bağlantısı gönder")), mesaj,
      h("h2", null, "Kurtarma koduyla sıfırla"));
  })();
  const hero = h("div", { sinif: "hero" },
    h("h1", null, "Kabileni kur, ", h("b", null, "çağları aş")),
    h("p", null, "Taş Çağı'nda bir mağarada başla; arkadaşlarınla avlan, topla, köyünü büyüt, komşu kabilelerle ticaret yap ya da savaş. Her çağda köyün, giysilerin ve işlerin değişir."),
    h("ul", { sinif: "hero-liste" }, h("li", null, "🏹 Ormanda avlan, ağaç kes, kaynak topla"), h("li", null, "🏗 Köyünü surlarla çevir, çağ atla"), h("li", null, "🤝 Diplomasi, ittifak ve savaş"), h("li", null, "🌍 Gerçek zamanlı ortak dünya")));
  sayfa(h("div", { sinif: "karsilama" }, hero, h("section", { sinif: "panel dar" }, h("h1", null, "Kabileye katıl"), oturumNotu ? h("p", { sinif: "bilgi", role: "status" }, oturumNotu) : null,
    h("div", { sinif: "sekmeler", role: "tablist" }, ad("giris", "Giriş"), ad("kayit", "Kayıt"), ad("sifirla", "Şifremi unuttum")), epostaIste, form,
    sekme === "sifirla" && h("p", { sinif: "not" }, "Eski hesaplarda e-posta yoksa: kayıtta gösterilen kurtarma kodunu yaz."))));
}

function kurtarmaSayfasi() {
  sayfa(h("section", { sinif: "panel dar" }, h("h1", null, "Kurtarma kodun"),
    h("p", null, "Şifreni unutursan hesabını yalnızca bu kodla kurtarabilirsin. Bir yere yaz; bir daha gösterilmeyecek."),
    h("p", { sinif: "kod" }, kurtarma), h("button", { onclick: () => { kurtarma = null; basla(); } }, "Kaydettim, devam et")));
}

// ---------- oda seçimi ----------
function odaSecimi() {
  if (document.getElementById("oda-secimi")) return;           // her 5 saniyelik yoklamada form yeniden çizilip yazılan oda adı silinmesin
  void eskiOdaKutusu();
  sayfa(h("section", { sinif: "ikili", id: "oda-secimi" },
    h("div", { sinif: "panel" }, h("h2", null, "Oda kur"), h("p", { sinif: "not" }, "Odayı kuran kişi o odanın şefi olur."),
      guvenliForm(async (f) => { const r = await gonder("/api/oda", { ad: f.get("ad") }); if (!r.ok) return r.veri?.hata ?? "Kurulamadı."; await basla(); },
        alan("Oda adı", "ad", "text", { minlength: "3", maxlength: "40", placeholder: "Mağara Halkı" }), h("button", null, "Odayı kur, şef ol"))),
    h("div", { sinif: "panel" }, h("h2", null, "Davet koduyla katıl"), h("p", { sinif: "not" }, "Bir arkadaşının odasının kodunu yaz."),
      guvenliForm(async (f) => { const r = await gonder("/api/oda/katil", { kod: f.get("kod") }); if (!r.ok) return r.veri?.hata ?? "Katılamadın."; await basla(); },
        alan("Davet kodu", "kod", "text", { autocapitalize: "characters", maxlength: "8" }), h("button", null, "Katıl")))));
}

/** Odadan ayrılmış oyuncuya ana ekranda eski odasını gösterir (oda hâlâ varsa). */
async function eskiOdaKutusu() {
  const r = await al<{ ad: string; sef: boolean; halk: number; dolu: boolean }>("/api/oda/eski");
  const yer = document.querySelector("section.ikili");
  if (!r.ok || !r.veri || !yer || document.getElementById("eski-oda")) return;
  const v = r.veri, hata = h("p", { sinif: "hata", role: "alert" });
  yer.before(h("section", { id: "eski-oda", sinif: "panel", style: "margin-bottom:12px" }, h("h2", null, "Eski odan"),
    h("p", null, h("b", null, v.ad), ` · ${v.halk} kişi`, v.sef ? " · şef sensin" : ""),
    h("button", { disabled: v.dolu && !v.sef, onclick: async () => { const x = await gonder("/api/oda/geri"); if (!x.ok) hata.textContent = x.veri?.hata ?? "Dönülemedi."; else await basla(); } }, v.sef ? "Odama dön (şef olarak)" : "Eski odama dön"), hata));
}

// ---------- oda: tam ekran oyun ----------
let ekran: OdaEkrani | null = null;
let anaSayfada = false;   // odadayken ana sayfaya dönüldü (odadan ayrılmadan)

/** Odadan ayrılmadan ana sayfaya dönüş: oyuncu hâlâ odanın üyesidir, istediğinde odaya döner. */
function anaSayfaCiz(o: Oda) {
  const imza = "ana:" + o.ad + ":" + o.uyeler.length + ":" + o.benSef;
  if (imza === sonOda) return;
  sonOda = imza;
  const git = () => { anaSayfada = false; sonOda = ""; void odayiYenile(true); };
  sayfa(h("section", { sinif: "ikili" },
    h("div", { sinif: "panel" }, h("h2", null, "Odan"), h("p", null, h("b", null, o.ad), ` · ${o.uyeler.length} kişi`, o.benSef ? " · şef sensin" : "", o.sefsiz ? " · şefsiz" : ""),
      h("button", { onclick: git }, "Odaya dön")),
    h("div", { sinif: "panel" }, h("h2", null, "Başka bir oda mı?"), h("p", { sinif: "not" }, "Başka odaya katılmak ya da yeni oda kurmak için önce bu odadan ayrılman gerekir. Ayrılırsan ana sayfadan eski odana dönebilirsin."),
      h("button", { sinif: "ikincil", onclick: async () => {
        if (!confirm(o.benSef ? "Şef olarak ayrılırsan kabile şefsiz kalır; üyeler yeni şef seçer. Ayrılmak istiyor musun?" : "Odadan ayrılmak istiyor musun?")) return;
        const r = await gonder("/api/oda/ayril"); if (r.ok) { anaSayfada = false; sonOda = ""; await basla(); } else alert(r.veri?.hata ?? "Yapılamadı.");
      } }, "🚪 Odadan ayrıl"))));
}

async function odayiYenile(zorla = false) {
  const [r, kr] = await Promise.all([al<Oda>("/api/oda"), al<Koy>("/api/koy")]);
  if (r.durum === 401 && kimlik) {                                   // aynı hesapla başka yerden giriş yapıldı (ya da oturum bitti)
    oturumNotu = "Hesabına başka bir yerden giriş yapıldı, bu oturum kapatıldı. Yeniden giriş yapabilirsin.";
    kimlik = null; sonOda = ""; anaSayfada = false; ekranKapat(); await sohbet.durdur(); ses.durdur(); return ciz();
  }
  if (r.durum === 404) { sonOda = ""; ekranKapat(); await sohbet.durdur(); ses.durdur(); return odaSecimi(); }
  if (!r.ok) return;
  if (anaSayfada) return anaSayfaCiz(r.veri);
  sohbet.baslat(kimlik!.kullanici, () => { sonOda = ""; ekranKapat(); odayiYenile(true); }).catch(() => {});
  const k = kr.ok ? kr.veri : null;
  const imza = JSON.stringify([r.veri, k && { ...k, sunucuSaati: 0 }]);
  if (imza === sonOda && !zorla) return;
  sonOda = imza;
  if (!ekran) {
    ekran = new OdaEkrani(kimlik!.kullanici, sohbet, ses, () => odayiYenile(true), () => { ekranKapat(); odayiYenile(true); }, () => void cikisYap(), () => { anaSayfada = true; sonOda = ""; ekranKapat(); void sohbet.durdur(); ses.durdur(); void odayiYenile(true); });
    document.body.classList.add("oyunda");
    kok.replaceChildren(ekran.kok);
  }
  ekran.guncelle(r.veri, k);
}
function ekranKapat() { ekran = null; document.body.classList.remove("oyunda"); }

async function basla() {
  const b = await al("/api/ben");
  if (!b.ok) { kimlik = null; return ciz(); }
  oturumNotu = null;
  kimlik = { kullanici: b.veri.kullanici, tercih: b.veri.tercih, yonetici: !!b.veri.yonetici, eposta: b.veri.eposta ?? null, epostaDogrulandi: !!b.veri.epostaDogrulandi };
  ciz();
}
function ciz() {
  if (epostaIslemi) return epostaIslemSayfasi();
  if (!kimlik) { rehberKaldir(); return girisSayfasi(); }
  if (kurtarma) return kurtarmaSayfasi();
  rehberHazirla(kimlik.kullanici);
  if (kimlik.yonetici) { sonOda = ""; return sayfa(yoneticiSayfasi(null)); }                     // yönetici hesabı oyuna girmez: yalnızca yönetim sayfası
  sonOda = ""; odayiYenile(true);
}
setInterval(() => { if (kimlik && !kimlik.yonetici && !kurtarma && !document.hidden) odayiYenile(); }, 5000);
setInterval(geriSayim, 1000);
duyuruBaslat();
basla();
