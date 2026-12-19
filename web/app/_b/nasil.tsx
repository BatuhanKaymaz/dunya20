const ADIMLAR = [["🏕", "Odanı kur", "Kurduğun odanın şefi sen olursun; arkadaşlarını davet et."],
  ["🏹", "Birlikte çalışın", "Avlan, topla, odun getir. Çubuk dolunca yıl kendiliğinden biter."],
  ["✨", "Keşfedin", "Alet yapın, mızrağı ve çömleği bulun, tarımla Cilalı Taş Çağı'na geçin."]] as const;

export function NasilOynanir() {
  return (
    <section className="adimlar">
      {ADIMLAR.map(([simge, ad, metin]) => (
        <article key={ad} className="odakart"><span className="simge">{simge}</span><h3>{ad}</h3><p className="not">{metin}</p></article>
      ))}
    </section>
  );
}
