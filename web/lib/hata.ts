export type Sonuc = { hata?: string; bilgi?: string };
/** Veritabanının kendi Türkçe mesajları (P0001) gösterilir, diğer ayrıntılar gizlenir. */
export function sonuc(error: { code?: string; message: string } | null): Sonuc {
  if (!error) return {};
  if (error.code === "P0001") return { hata: error.message };
  console.error(error);
  return { hata: "Bir şeyler ters gitti." };
}
