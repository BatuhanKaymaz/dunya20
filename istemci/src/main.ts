import "./stil.css";
import { al, gonder, MESLEKLER, type Oda } from "./api";
import { avatar, sahne } from "./gorunum";
import { gorevPaneli, geriSayim, type Koy } from "./gorevler";
import { h } from "./h";
import { koyCiz } from "./koy";
import { Ses } from "./ses";
import { Sohbet } from "./sohbet";

const kok = document.getElementById("app")!;
let kimlik: { kullanici: string; tercih: string | null } | null = null;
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

function ust(): HTMLElement {
  return h("header", null, h("span", { sinif: "marka" }, "DÜNYA ", h("b", null, "2.0")),
    kimlik && h("span", { sinif: "kim" }, avatar(kimlik.kullanici, 32), "@" + kimlik.kullanici),
    kimlik && h("button", { sinif: "ikincil kucuk", onclick: async () => { await gonder("/api/cikis"); kimlik = null; sonOda = ""; await sohbet.durdur(); ses.durdur(); ciz(); } }, "Çıkış"));
}
function sayfa(...icerik: Node[]) { kok.replaceChildren(ust(), h("main", null, ...icerik)); }

// ---------- giriş, kayıt, şifre sıfırlama ----------
let sekme: "giris" | "kayit" | "sifirla" = "giris";
let kurtarma: string | null = null;

function girisSayfasi() {
  if (kurtarma) return kurtarmaSayfasi();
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
        h("select", { name: "tercih" }, h("option", { value: "" }, "Henüz bilmiyorum"), ...Object.entries(MESLEKLER).filter(([k]) => k !== "cirak").map(([k, t]) => h("option", { value: k }, t)))),
      h("label", { sinif: "satir" }, h("input", { type: "checkbox", name: "yas", required: true }), "13 yaşından büyüğüm"), h("button", null, "Kayıt ol"));
  else
    form = guvenliForm(async (f) => {
      const r = await gonder("/api/sifre-sifirla", { kullanici: f.get("kullanici"), kurtarmaKodu: f.get("kod"), yeniSifre: f.get("sifre") });
      if (!r.ok) return r.veri?.hata ?? "Sıfırlanamadı.";
      kurtarma = r.veri.kurtarmaKodu; sekme = "giris"; ciz();
    }, kullanici, alan("Kurtarma kodu", "kod", "text", { autocomplete: "off" }), alan("Yeni şifre (en az 10 karakter)", "sifre", "password", { autocomplete: "new-password", minlength: "10" }), h("button", null, "Şifreyi sıfırla"));
  sayfa(h("section", { sinif: "panel dar" }, h("h1", null, "Kabileye katıl"),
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

// ---------- oda, köy ve şef paneli ----------
const CAG_ADI: Record<string, string> = { cag1: "Yontma Taş Çağı", cag2: "Cilalı Taş Çağı" };
const ETKI: Record<string, string> = {
  ambar: "Saklanan yiyeceği korur; her seviye ambar gücünü artırır.", av_kulubesi: "Av görevlerinin ödülü her seviyede +%10.",
  odunluk: "Odun görevlerinin ödülü her seviyede +%10.", sifaci_cadiri: "Şifacıların çadırı; yaralıların iyileşmesi hızlanır.",
  tas_atolyesi: "Alet yapımının keşif puanı her seviyede +%10.", gozcu_kulesi: "Seferlerin riskini azaltır, baskında savunma sağlar.",
};
let secili: string | null = null;
let sonKoy: Koy | null = null;

function koyPaneli(k: Koy, hata: HTMLElement, yenile: () => Promise<void>): HTMLElement {
  const o = k.oda;
  const bilgi = h("div", { sinif: "binabilgi", "aria-live": "polite" });
  const bilgiYaz = () => {
    const b = k.binalar.find((x) => x.tur === secili);
    if (!b) { bilgi.replaceChildren(h("p", { sinif: "not" }, "Bir binaya dokun: seviyesini ve etkisini gör.")); return; }
    const hedef = o.yukseltHedefi === b.tur;
    bilgi.replaceChildren(h("b", null, `${b.ad} · ${b.seviye ? `${b.seviye}. seviye` : "henüz kurulmadı"}`), h("p", { sinif: "not" }, ETKI[b.tur] ?? ""),
      b.seviye >= b.maks ? h("p", { sinif: "bilgi" }, "En üst seviyede.") : o.benSef
        ? h("button", { sinif: "kucuk", disabled: hedef, onclick: async () => { const r = await gonder("/api/sef/yukselt", { tur: b.tur }); hata.textContent = r.ok ? "" : r.veri?.hata ?? "Yapılamadı."; await yenile(); } }, hedef ? "Sıradaki yükseltme bu bina" : "Sıradaki yükseltme bu olsun")
        : h("p", { sinif: "not" }, hedef ? "İnşaatçılar sıradaki yükseltme olarak bunu yapacak." : "Yükseltilecek binayı şef seçer."));
  };
  const cip = (simge: string, ad: string, deger: number | string, az = false) => h("span", { sinif: "ambar" + (az ? " az" : ""), title: ad }, simge, " ", h("b", null, deger), h("small", null, " " + ad));
  const yill = o.halk * 25, yilO = o.halk * 8;
  const svgEl = koyCiz({ cag: o.cag, barinak: o.barinak, binalar: k.binalar, calisanlar: k.calisanlar, kesifler: o.kesifler, yukseltHedefi: o.yukseltHedefi }, (tur) => { secili = tur; bilgiYaz(); });
  bilgiYaz();
  return h("section", { sinif: "panel koypanel" },
    h("div", { sinif: "yilbasi" }, h("h2", null, `${o.yil}. yıl · ${CAG_ADI[o.cag] ?? o.cag}`), h("span", { sinif: "not" }, `Gelişim ${o.gelisim}/${o.gelisimHedef}${o.cag === "cag1" ? " · çağ atlamak için Tarım ve Hayvan evcilleştirme de gerekir" : ""}`)),
    h("div", { sinif: "cubuk", role: "progressbar", "aria-valuenow": String(o.gelisim), "aria-valuemax": String(o.gelisimHedef) }, h("i", { style: `width:${Math.min(100, (o.gelisim / o.gelisimHedef) * 100)}%` })),
    h("div", { sinif: "ambarlar" }, cip("🍖", "yiyecek", Math.floor(o.yiyecek), o.yiyecek < yill), cip("🪵", "odun", Math.floor(o.odun), o.odun < yilO), cip("🪨", "taş", Math.floor(o.tas)), cip("🌿", "ot", Math.floor(o.ot)),
      cip("✨", "keşif", Math.floor(o.kesifPuani)), cip("🛖", "barınak", `${o.halk}/${o.barinak}`, o.halk > o.barinak), cip("🙂", "moral", Math.round(o.moral), o.moral < 35)),
    h("div", { sinif: "koykutu" }, svgEl), bilgi, o.ipucu && h("p", { sinif: "not" }, "👁 " + o.ipucu));
}

function kesifPaneli(k: Koy, hata: HTMLElement, yenile: () => Promise<void>): HTMLElement {
  return h("section", { sinif: "panel" }, h("h2", null, "Keşif ağacı"),
    h("p", { sinif: "not" }, k.oda.benSef ? "Puan yetince keşfi şef seçer (halk oylaması sonraki aşamada)." : "Keşfi şef seçer. Alet yapımıyla puan birikir."),
    h("ul", { sinif: "liste" }, ...k.kesifAgaci.map((x) => {
      const kilit = !!x.onKosul && !k.oda.kesifler.includes(x.onKosul), yetmez = k.oda.kesifPuani < x.bedel;
      return h("li", { sinif: x.yapildi ? "bulundu" : kilit ? "kilitli" : "" }, h("span", { sinif: "kim" }, x.yapildi ? "✅" : kilit ? "🔒" : "✨", h("span", null, x.ad, h("br"), h("small", { sinif: "not" }, x.etki))),
        !x.yapildi && (k.oda.benSef && !kilit && !yetmez ? h("button", { sinif: "kucuk", onclick: async () => { const r = await gonder("/api/sef/kesif", { kod: x.kod }); hata.textContent = r.ok ? "" : r.veri?.hata ?? "Yapılamadı."; await yenile(); } }, `Keşfet · ${x.bedel}`) : h("small", { sinif: "not" }, `${x.bedel} puan`)));
    })));
}

function odaSayfasi(o: Oda, k: Koy | null) {
  const sef = o.benSef;
  const hataKutusu = hataYeri();
  const yenile = () => odayiYenile(true);
  const islem = (yol: string, govde?: unknown) => async () => { const r = await gonder(yol, govde); if (!r.ok) hataKutusu.textContent = r.veri?.hata ?? "Yapılamadı."; else { hataKutusu.textContent = ""; await odayiYenile(true); } };
  const digerleri = o.uyeler.filter((u) => !u.sef);
  const uyeSatiri = (u: (typeof o.uyeler)[number]) => {
    const secim = h("select", { "aria-label": u.ad + " mesleği" }, ...Object.entries(MESLEKLER).filter(([kk]) => kk !== "cirak").map(([kk, t]) => h("option", { value: kk, selected: kk === (u.meslek === "cirak" ? u.tercih : u.meslek) }, t)));
    return h("li", null, h("span", { sinif: "kim" }, avatar(u.ad), "@" + u.ad, h("small", { sinif: "not" }, u.sef ? "⭐ şef · " : "", MESLEKLER[u.meslek] ?? u.meslek, u.susturuldu ? " · susturuldu" : "", u.tercih && u.meslek === "cirak" ? ` · tercih: ${MESLEKLER[u.tercih]}` : "")),
      sef && h("span", { sinif: "sefsatir" }, secim,
        h("button", { sinif: "kucuk", onclick: () => islem("/api/sef/meslek", { hedef: u.ad, meslek: (secim as HTMLSelectElement).value })() }, "Ver"),
        !u.sef && h("button", { sinif: "kucuk ikincil", onclick: islem("/api/sef/sustur", { hedef: u.ad, sustur: !u.susturuldu }) }, u.susturuldu ? "Sesini aç" : "Sustur"),
        !u.sef && h("button", { sinif: "kucuk ikincil", onclick: islem("/api/sef/cikar", { hedef: u.ad }) }, "Çıkar")));
  };
  const devret = h("select", { "aria-label": "Yeni şef" }, ...digerleri.map((u) => h("option", { value: u.ad }, "@" + u.ad)));
  const onay = h("input", { type: "checkbox" });
  sayfa(
    h("section", { sinif: "oda-baslik" }, h("h1", null, o.ad), h("div", { sinif: "rozetler" }, h("span", { sinif: "rozet" }, "⭐ @" + o.sef), h("span", { sinif: "rozet" }, `${o.uyeler.length}/${o.sinir} kişi`))),
    k ? koyPaneli(k, hataKutusu, yenile) : h("section", { sinif: "vitrin" }, sahne(o.uyeler.map((u) => u.ad))),
    h("section", { sinif: "sutunlar" },
      h("div", { sinif: "sutun" }, k && gorevPaneli(k, hataKutusu, yenile), k && kesifPaneli(k, hataKutusu, yenile)),
      h("div", { sinif: "sutun" }, ses.kok, sohbet.kok),
      h("div", { sinif: "sutun" },
        h("div", { sinif: "panel" }, h("h2", null, "Kabile"), h("ul", { sinif: "liste" }, ...o.uyeler.map(uyeSatiri)), hataKutusu),
        sef && h("div", { sinif: "panel" }, h("h2", null, "Davet kodu"), h("p", { sinif: "kod" }, o.davetKodu), h("p", { sinif: "not" }, "Arkadaşların bu kodla katılır. Kodu yenilersen eskisi geçersiz olur."),
          h("button", { sinif: "ikincil kucuk", onclick: islem("/api/sef/davet") }, "Kodu yenile")),
        sef && digerleri.length > 0 && h("details", { sinif: "panel" }, h("summary", null, "Şefliği devret"),
          h("label", null, "Yeni şef", devret), h("label", { sinif: "satir" }, onay, "Şefliği bırakıyorum"),
          h("button", { sinif: "ikincil", onclick: () => { if ((onay as HTMLInputElement).checked) islem("/api/sef/devret", { hedef: (devret as HTMLSelectElement).value })(); } }, "Devret")),
        h("div", { sinif: "panel" }, h("h2", null, "Kronik"), h("ul", { sinif: "liste" }, ...o.kronik.map((kr) => h("li", null, kr.metin)))),
        h("button", { sinif: "ikincil", onclick: islem("/api/oda/ayril") }, sef ? "Odadan ayrıl (yalnızsan oda kapanır)" : "Odadan ayrıl"))));
  geriSayim();
}

async function odayiYenile(zorla = false) {
  const [r, kr] = await Promise.all([al<Oda>("/api/oda"), al<Koy>("/api/koy")]);
  if (r.durum === 404) { sonOda = ""; await sohbet.durdur(); ses.durdur(); return odaSecimi(); }
  if (!r.ok) return;
  sohbet.baslat(kimlik!.kullanici, () => { sonOda = ""; odayiYenile(true); }).catch(() => {});
  const k = kr.ok ? kr.veri : null;
  const imza = JSON.stringify([r.veri, k && { ...k, sunucuSaati: 0 }]);
  const yazıyor = document.activeElement instanceof HTMLInputElement || document.activeElement instanceof HTMLSelectElement;
  if (imza === sonOda || (!zorla && yazıyor)) return;
  sonOda = imza; sonKoy = k;
  odaSayfasi(r.veri, k);
}

async function basla() {
  const b = await al("/api/ben");
  if (!b.ok) { kimlik = null; return ciz(); }
  kimlik = { kullanici: b.veri.kullanici, tercih: b.veri.tercih };
  ciz();
}
function ciz() {
  if (!kimlik) return girisSayfasi();
  if (kurtarma) return kurtarmaSayfasi();
  sonOda = ""; odayiYenile(true);
}
setInterval(() => { if (kimlik && !kurtarma && !document.hidden) odayiYenile(); }, 5000);
setInterval(geriSayim, 1000);
basla();
