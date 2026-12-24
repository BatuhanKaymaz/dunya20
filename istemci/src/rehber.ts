import { h } from "./h";

/** "Nasıl oynanır" rehberi: adım adım pencere. Her ekranda sol alttaki "?" ile açılır; her oyuncuya ilk girişte bir kez kendiliğinden açılır. */
type Adim = { simge: string; baslik: string; satirlar: string[] };

const ADIMLAR: Adim[] = [
  { simge: "🔥", baslik: "Dünya 2.0'a hoş geldin",
    satirlar: ["Küçük bir kabileyle Yontma Taş Çağı'ndan başlarsın. Birlikte avlanır, toplar, köyü büyütür, keşif yapar ve sekiz çağ boyunca ilerlersin. Çağ değiştikçe köyün, binaların ve insanların görünümü de değişir.",
      "Oyun arkadaşlarınla oynanır: bir odada herkes aynı kabilenin üyesidir.",
      "Bu rehberi istediğin an sol üstteki ❓ düğmesiyle yeniden açabilirsin."] },
  { simge: "🏕", baslik: "1. Bir odaya gir",
    satirlar: ["Ana ekranda iki yol var: kendi odanı kurarsın ya da arkadaşının davet koduyla onun odasına katılırsın (bir odada en çok 100 kişi).",
      "Odayı kuran kişi o odanın ŞEFİ olur, diğerleri halktır.",
      "Odadan çıkmadan ana sayfaya dönebilir (🏠) ya da tamamen ayrılabilirsin (🚪). Şef ayrılırsa kabile şefsiz kalır; üyeler Kabile panelinden şef seçimi açar."] },
  { simge: "🛠", baslik: "2. Mesleğin",
    satirlar: ["İlk girişte mesleğin yoksa çırak olarak başlarsın (kayıtta seçtiğin meslek tercih olarak uygulanır). Mesleği şef verir; çırak olan kendi mesleğini sağ taraftaki 👥 Kabile panelinden de seçebilir.",
      "Meslekler: avcı, toplayıcı, oduncu, inşaatçı, şifacı, taş ustası, izci, asker, komutan, elçi, casus… Çağ ilerledikçe yenileri açılır.",
      "🧬 Çağ ilerleyince mesleğin \"evrimleşebilir\": ustalığını koruyarak yeni çağın mesleğine geçersin (örnek: toplayıcı → çiftçi, taş ustası → madenci). Görev panelinde çıkan şeritten seçersin.",
      "🕵 Casus herkese çırak görünür; başka kabilelere gizlice sızar."] },
  { simge: "⚒", baslik: "3. Görev yap: köyün dışında!",
    satirlar: ["\"Görevim\" kartındaki görev düğmesine bas. Karakterin surun kapısından çıkıp ormandaki görev alanına KENDİ yürür. Süre sınırı yoktur, acele etme.",
      "Gitmek istediğin yere dokun ya da tıkla, karakter oraya yürür (bilgisayarda WASD ve ok tuşları da çalışır). Takıldıysan 📍 Hedefe git düğmesi seni en yakın hedefe götürür. Yeşil ok ve mesafe hedefin yönünü gösterir.",
      "Görevler mesleğine göre değişir: parlayan nesneleri topla, ağaç ve kayayı kes (karakter birkaç saniye çalışır), avlan, yeni yerleri keşfet ya da haberi karşı bayrağa ulaştır.",
      "🏹 Avlanırken \"Ok modu\"nu aç: dokunduğun ya da sağ tıkladığın yere ok atarsın (menzili sınırlı, halka olarak görünür). Avcı olmayanlar da av görevinde ok kullanabilir. Köyü koruma görevlerinde kurtlar sana koşar!",
      "Hedefin yarısını bitirince \"Şimdi bitir\" ile ödülü alabilir, istersen devam edebilirsin. Vazgeçersen ödül yoktur."] },
  { simge: "📜", baslik: "4. Görev defteri ve ortak görev",
    satirlar: ["Görevler panelindeki 📜 Görev defteri tüm görevlerini gösterir: anlık görev zincirin (20 adım, her tur ödül artar), süreli görevler, yardımlaşma ve çağ hedefi.",
      "Süreli görevler yalnızca bina yükseltme, elçilik ve usta (özel) görevlerdir; günde en çok 2 tane, bitince \"Topla\" ile ödül alırsın.",
      "🎯 Oyun zaman zaman kabileye ORTAK GÖREV verir (örneğin 30 odun görevi). Herkesin aynı türdeki görevleri ortak çubuğu doldurur; 48 saatte dolarsa kabile ödül ve moral kazanır.",
      "🙋 Yardımlaşma: bir şeye ihtiyacın varsa iste, ilgili meslekler sana yardım eder ve ödül kazanır."] },
  { simge: "🍖", baslik: "5. Köyü ayakta tut",
    satirlar: ["Üstteki çubukta köyün kaynakları durur: 🍖 yiyecek, 🪵 odun, 🪨 taş, 🌿 ot, ✨ keşif puanı, 🛖 barınak, ⚔ ordu, 💰 hazine.",
      "Halk her yıl yiyecek ve odun tüketir. Yetmezse kıtlık olur, moral düşer, insanlar hastalanabilir. Kırmızı kaynak azalıyor demektir.",
      "Mevsimler değişir: ilkbaharda şifalı otlar, sonbaharda hasat ve av bol; kışın her şey zordur. Sert kış, kuraklık ve salgın gibi olaylar da çıkabilir."] },
  { simge: "🏗", baslik: "6. Binalar ve seviyeleri",
    satirlar: ["Binalar panelinden köyün binalarını görürsün. Her binanın 3 seviyesi var: seviye arttıkça bina büyür ve güzelleşir (⭐ yıldız, bayrak, meşale, taş kenar, altın tepelik).",
      "Hangi binanın yükseltileceğine halk ya da şef verir: şef \"Bina anketi\" açar, halk oy verir; inşaatçılar yükseltme görevini yapar.",
      "Surlar köyü korur. Köy büyüdükçe meydan, evler ve surlar da genişler."] },
  { simge: "⭐", baslik: "7. Şefsen",
    satirlar: ["Şefin kendi görev çubuğu yoktur; kabileyi yönetir. Şef panelinde:",
      "🗳 Bina anketi ve ✨ Keşif oylaması.  🕊 Müzakere toplantısı (diplomasi puanı, 7 saatte bir).  📣 Ekibe görev: her meslek için bir görev seçip \"Seçilen görevleri ver\" dersin.",
      "👥 Meslek ver ve çıkar/sustur. 🌍 Diplomasi: komşu kabileyle takas, ittifak ve savaş. 🧭 Harita: dünyadaki kabileleri görürsün; birine dokunup durumunu incelersin.",
      "Şef üretim mesleği edinmez. Şef seçimi ve güvensizlik oylaması ile şef değişebilir."] },
  { simge: "📅", baslik: "8. Yıllar ve çağlar",
    satirlar: ["Gerçek hayatta 1 hafta, oyunda 1 yıldır. Yıl bitince tüketim yapılır ve \"yıl raporu\" çıkar.",
      "Çağ atlamak için gelişim çubuğundaki koşulların hepsi sağlanmalı: gelişim puanı, keşifler, üretim, görev katılımı, bina yükseltme, moral (ve sonraki çağlarda ticaret, ittifak, ordu). \"Görev defteri → Çağ hedefi\" neyin eksik olduğunu gösterir.",
      "Koşullar tamam olunca çağ kendiliğinden atlar; köy herkesin ekranında dönüşür, yeni meslekler ve binalar açılır."] },
  { simge: "💬", baslik: "9. Sohbet, ses ve paneller",
    satirlar: ["Sağdaki düğmelerden 💬 Kabile sohbeti, 🌍 Genel sohbet (tüm kabileler) ve 🎙 sesli sohbet açılır. Başkasını rahatsız eden olursa mesajın yanından engelle ya da şikâyet et.",
      "Paneller ✕ ile ya da aynı düğmeye yeniden basınca kapanır, bilgisayarda Esc de kapatır. \"Görevim\" kartındaki ▾ kartı küçültür, ▴ yeniden açar; üst çubukta da aynı düğme var.",
      "🔔 zilde görev, yardım ve önemli olay bildirimleri toplanır."] },
  { simge: "📱", baslik: "10. Telefonda oynarken",
    satirlar: ["Telefonu dikey ya da yatay tutabilirsin; yatay modda ekran daha geniş görünür ve paneller yana sıkışır.",
      "Parmağınla sürükleyerek köyü gezer, iki parmakla yakınlaşırsın; yaklaştıkça insanlar ayrıntılı görünür. Görev sırasında köy gezilemez, karakterini yönetirsin.",
      "Oyun yavaşsa kendiliğinden gölge ve çözünürlüğü düşürür. Takıldığın ya da yanlış çalışan bir şey görürsen ekran görüntüsüyle bize ilet. Teşekkürler, iyi oyunlar!"] },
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
