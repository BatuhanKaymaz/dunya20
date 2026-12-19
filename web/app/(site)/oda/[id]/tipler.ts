export type Grup = { id: number; ad: string; anket_ac: boolean; anket_kapat: boolean; uye_kabul: boolean; mesaj_sil: boolean; sustur: boolean; cikar: boolean };
export type Uye = { id: string; ad: string; sef: boolean; susturuldu: boolean; gruplar: number[] };
export type Anket = { id: number; soru: string; secenekler: string[]; acik: boolean; benim_secim: number | null; sonuclar: number[] | null };
export type Oda = {
  id: number; ad: string; davetli: boolean; onayli_giris: boolean; basladi: boolean; durum: string | null; sef: string; uye_sayisi: number;
  sef_mi?: boolean; yetkiler?: string[]; davet_kodu?: string | null; uyeler?: Uye[]; bekleyenler?: { id: string; ad: string }[] | null;
  gruplar?: Grup[] | null; anketler?: Anket[]; mesajlar?: { id: number; ad: string; metin: string | null; zaman: string }[];
};
