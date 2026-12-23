import { h } from "./h";

/** "Nasıl oynanır" rehberi: adım adım pencere. Her ekranda sol alttaki "?" ile açılır; her oyuncuya ilk girişte bir kez kendiliğinden açılır. */
type Adim = { simge: string; baslik: string; satirlar: string[] };

const ADIMLAR: Adim[] = [
  { simge: "🔥", baslik: "Dünya 2.0'a hoş geldin",
    satirlar: ["Küçük bir kabileyle Yontma Taş Çağı'ndan başlarsın. Birlikte görev yapar, köyü büyütür, keşifler yapar ve çağdan çağa ilerlersin.",
      "Oyun arkadaşlarınla oynanır: bir odada herkes kabilenin bir üyesidir.",
      "Bu rehberi istediğin an sol alttaki ❓ düğmesiyle yeniden açabilirsin."] },
  { simge: "🏕", baslik: "1. Bir odaya gir",
    satirlar: ["Ana ekranda iki yol var: kendi odanı kurarsın ya da arkadaşının davet koduyla onun odasına katılırsın.",
      "Odayı kuran kişi o odanın ŞEFİ olur. Diğerleri halktır.",
      "Test için: bir kişi odayı kursun, diğerleri onun verdiği kodla katılsın.",
      "Odadan çıkmadan ana sayfaya dönebilir (🏠) ya da tamamen ayrılabilirsin (🚪); ayrılırsan ana sayfada eski odan görünür. Şef ayrılırsa kabile şefsiz kalır ve üyeler Kabile panelinden şef seçimi açar."] },
  { simge: "🛠", baslik: "2. Mesleğin",
    satirlar: ["Mesleğini odanın şefi verir (kayıtta seçtiğin meslek yalnızca bir tercihtir). Odaya girince şefe hangi mesleği istediğini söyle.",
      "Şef, ekran altındaki panelden \"👥 Meslek ver\" ile herkese bir meslek atar: avcı, toplayıcı, oduncu, inşaatçı, şifacı, taş usta, izci, asker, elçi.",
      "Mesleğin yoksa önce şefin sana vermesini bekle; görevlerin mesleğine göre değişir."] },
  { simge: "⚒", baslik: "3. Görev yap",
    satirlar: ["Ekrandaki \"Görevim\" kartında \"Görev seç\"e bas, bir görev seç ve \"Başlat\"a bas. Günde en çok 2 görev yapabilirsin (●○ işaretleri kalan hakkını gösterir).",
      "Görev biraz sürer. Süresi dolunca \"Topla\"ya bas, ödül köyün ambarına girer. Süre beklerken uygulamayı kapatabilirsin.",
      "Görevin sürerken çıkan \"🎮 Mini oyun\" düğmesiyle oynarsan ödülün %25'e kadar artar.",
      "Görev yaptıkça ustalığın artar; yeni unvanlar ve görevler açılır."] },
  { simge: "🍖", baslik: "4. Köyü ayakta tut",
    satirlar: ["Üstteki çubukta köyün kaynakları durur: 🍖 yiyecek, 🪵 odun, 🪨 taş, 🌿 ot, ✨ keşif puanı, 🛖 barınak.",
      "Halk her yıl yiyecek ve odun tüketir. Yetmezse kıtlık olur, moral düşer, insanlar hastalanabilir. Kırmızı görünen kaynak azalıyor demektir.",
      "Yiyecek için avcı ve toplayıcılar, odun için oduncular, taş için taş ustaları çalışır. Şifacı hastaları iyileştirir. Birlikte çalışmak önemli."] },
  { simge: "⭐", baslik: "5. Şefsen",
    satirlar: ["Şefin görev çubuğu yoktur; kabileyi yönetir. Şef panelinde:",
      "🗳 Bina anketi: halk hangi binanın yükseltileceğine oy verir.  ✨ Keşif oylaması: yeni bir keşif seçilir.",
      "📣 Ekibe görev: meslek başına görev verirsin.  🕊 Toplantı: diplomasi puanı kazandırır.  🌍 Diplomasi: komşu kabileyle takas, ittifak, savaş.",
      "👥 Meslek ver: herkesin mesleğini sen belirlersin."] },
  { simge: "📅", baslik: "6. Yıllar geçer",
    satirlar: ["Oyun takvimle işler: gerçek hayatta 1 hafta, oyunda 1 yıl eder. Yıl bitince tüketim yapılır ve \"yıl raporu\" penceresi çıkar.",
      "Bazı yıllarda olaylar olur: sert kış, kuraklık, salgın. Ambarı önceden doldurmak işini kolaylaştırır."] },
  { simge: "🏁", baslik: "7. Çağ atla",
    satirlar: ["Sağ üstteki gelişim çubuğu kabilenin ilerlemesini gösterir. \"Görevim\" panelindeki \"Sonraki çağ\" kutusu çağ atlamak için neyin eksik olduğunu tek tek gösterir (gelişim, keşifler, üretim, görev katılımı, moral…).",
      "Koşulların hepsi sağlandığı anda çağ kendiliğinden atlar; belli bir gün ya da saat beklenmez. Her çağın işi o çağda yapılır.",
      "Çağ atlayınca köy herkesin ekranında dönüşür ve yeni meslekler açılır."] },
  { simge: "💬", baslik: "8. Sohbet ve yardım",
    satirlar: ["Köydeki arkadaşlarınla ateş başında yazışabilirsin. Üstteki 🔔 zilde görev hazır olunca ve önemli olaylarda bildirim gelir.",
      "Takıldığın ya da yanlış çalışan bir şey görürsen ne yaptığını ve ekranda ne gördüğünü not et, bize ilet. Teşekkürler, iyi oyunlar!"] },
];

const ANAHTAR = (kullanici: string) => `dunya20-rehber:${kullanici}`;
let acik = false;

/** Rehber penceresini açar. */
export function rehberAc(baslangic = 0) {
  if (acik) return;
  acik = true;
  let i = Math.min(Math.max(0, baslangic), ADIMLAR.length - 1);
  const odak = document.activeElement as HTMLElement | null;
  const govde = h("div", { sinif: "rehber-govde" });
  const noktalar = h("div", { sinif: "rehber-noktalar", "aria-hidden": "true" });
  const geri = h("button", { sinif: "ikincil", onclick: () => git(i - 1) }, "Geri");
  const ileri = h("button", { onclick: () => (i === ADIMLAR.length - 1 ? kapat() : git(i + 1)) }, "İleri");
  const kutu = h("div", { sinif: "mini-kutu rehber-kutu", role: "dialog", "aria-modal": "true", "aria-label": "Nasıl oynanır" },
    govde, noktalar, h("div", { sinif: "rehber-dugmeler" }, geri, ileri));
  const perde = h("div", { sinif: "mini-perde", onclick: (e) => { if (e.target === perde) kapat(); } }, kutu);
  const tus = (e: KeyboardEvent) => { if (e.key === "Escape") kapat(); else if (e.key === "ArrowRight" && i < ADIMLAR.length - 1) git(i + 1); else if (e.key === "ArrowLeft" && i > 0) git(i - 1); };
  function kapat() { document.removeEventListener("keydown", tus); perde.remove(); acik = false; odak?.focus?.(); }
  function git(n: number) {
    i = Math.min(Math.max(0, n), ADIMLAR.length - 1);
    const a = ADIMLAR[i]!;
    govde.replaceChildren(h("h2", null, `${a.simge} ${a.baslik}`), ...a.satirlar.map((s) => h("p", null, s)));
    noktalar.replaceChildren(...ADIMLAR.map((_, k) => h("i", { sinif: k === i ? "ak" : "" })));
    geri.hidden = i === 0;
    ileri.textContent = i === ADIMLAR.length - 1 ? "Tamam, oyuna başla" : "İleri";
    ileri.focus();
  }
  document.addEventListener("keydown", tus);
  document.body.append(perde);
  git(i);
}

/** Giriş yapılmışsa "?" düğmesini ekler; bu oyuncuya ilk kez ise rehberi bir kez kendiliğinden açar. */
export function rehberHazirla(kullanici: string) {
  if (!document.getElementById("rehber-dugme"))
    document.body.append(h("button", { id: "rehber-dugme", sinif: "rehber-dugme", title: "Nasıl oynanır?", "aria-label": "Nasıl oynanır? rehberini aç", onclick: () => rehberAc() }, "❓"));
  try {
    if (!localStorage.getItem(ANAHTAR(kullanici))) { localStorage.setItem(ANAHTAR(kullanici), "1"); rehberAc(); }
  } catch { /* depolama kapalıysa rehber yalnızca düğmeyle açılır */ }
}

/** Çıkış yapılınca düğmeyi kaldırır. */
export function rehberKaldir() { document.getElementById("rehber-dugme")?.remove(); }
