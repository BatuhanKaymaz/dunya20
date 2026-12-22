/** Güvenli DOM üretimi: kullanıcı metni her zaman textContent olarak girer, HTML olarak asla. */
export type Cocuk = Node | string | number | null | false | undefined;
type Ozellik = Record<string, string | boolean | number | ((e: Event) => void) | undefined> | null;

export function h<K extends keyof HTMLElementTagNameMap>(etiket: K, ozellik: Ozellik = null, ...cocuklar: Cocuk[]): HTMLElementTagNameMap[K] {
  const el = document.createElement(etiket);
  for (const [ad, deger] of Object.entries(ozellik ?? {})) {
    if (deger === undefined || deger === false) continue;
    if (typeof deger === "function") el.addEventListener(ad.replace(/^on/, ""), deger);
    else if (ad === "sinif") el.className = String(deger);
    else if (deger === true) el.setAttribute(ad, "");
    else el.setAttribute(ad, String(deger));
  }
  for (const c of cocuklar) {
    if (c === null || c === false || c === undefined) continue;
    el.append(c instanceof Node ? c : document.createTextNode(String(c)));
  }
  return el;
}

/** Yalnızca bu dosyada sabit yazılmış SVG metinleri için. */
export function svg(metin: string): SVGSVGElement {
  const t = document.createElement("template");
  t.innerHTML = metin.trim();
  return t.content.firstElementChild as SVGSVGElement;
}
